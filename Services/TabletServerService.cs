using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using ZXing;
using ZXing.QrCode;

namespace SistemaPOS.Services
{
    public class PedidoTabletLog
    {
        public int IdPedido { get; set; }
        public DateTime Hora { get; set; }
        public string Vendedor { get; set; }
        public string Puesto { get; set; }
        public decimal Total { get; set; }
        public string Nota { get; set; }
        public int CantidadItems { get; set; }
    }

    public class DispositivoTabletConectado
    {
        public string IdCliente { get; set; }
        public string Ip { get; set; }
        public string Dispositivo { get; set; }
        public string Puesto { get; set; }
        public string UsuarioActivo { get; set; }
        public bool Autenticado { get; set; }
        public DateTime UltimoPing { get; set; }
    }

    public static class TabletServerService
    {
        private static TcpListener _listener;
        private static bool _isRunning = false;
        private static int _port = 5000;
        private static readonly JavaScriptSerializer _serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private static readonly List<PedidoTabletLog> _pedidosRecibidos = new List<PedidoTabletLog>();
        private static readonly object _lockLogs = new object();
        private static readonly Dictionary<string, DateTime> _duenoTokens = new Dictionary<string, DateTime>();
        private static readonly object _lockTokens = new object();
        private static readonly Dictionary<string, DispositivoTabletConectado> _dispositivosConectados = new Dictionary<string, DispositivoTabletConectado>();
        private static readonly object _lockDispositivos = new object();

        public static bool IsRunning => _isRunning;
        public static int Puerto => _port;
        public static event Action<int, string, decimal, string> OnNuevoPedidoRecibido;

        public static List<PedidoTabletLog> ObtenerHistorialPedidos()
        {
            lock (_lockLogs)
            {
                return new List<PedidoTabletLog>(_pedidosRecibidos);
            }
        }

        public static void Iniciar(int port = 5000)
        {
            if (_isRunning) return;

            _port = port;
            try
            {
                _listener = new TcpListener(IPAddress.Any, _port);
                _listener.Start();
                _isRunning = true;

                Task.Run(() => ListenLoop());
            }
            catch (Exception ex)
            {
                _isRunning = false;
                System.Diagnostics.Debug.WriteLine("Error iniciando servidor tablet: " + ex.Message);
            }
        }

        public static void Detener()
        {
            _isRunning = false;
            try
            {
                _listener?.Stop();
                _listener = null;
            }
            catch { }
        }

        private static async Task ListenLoop()
        {
            while (_isRunning && _listener != null)
            {
                try
                {
                    TcpClient client = await _listener.AcceptTcpClientAsync();
                    _ = Task.Run(() => ProcesarClienteAsync(client));
                }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex)
                {
                    if (!_isRunning) break;
                    System.Diagnostics.Debug.WriteLine("Error en listener: " + ex.Message);
                }
            }
        }

        private static async Task ProcesarClienteAsync(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 15000;
                    client.SendTimeout = 15000;
                    string remoteIp = "Desconocida";
                    try
                    {
                        var ep = client.Client.RemoteEndPoint as IPEndPoint;
                        if (ep != null) remoteIp = ep.Address.ToString();
                    }
                    catch { }

                    using (NetworkStream stream = client.GetStream())
                    {
                        // 1. Leer bytes crudos hasta el fin de headers (\r\n\r\n)
                        var headerBuf = new List<byte>(2048);
                        byte[] oneByte = new byte[1];
                        int headerEndIdx = -1;
                        while (headerBuf.Count < 65536)
                        {
                            int n = await stream.ReadAsync(oneByte, 0, 1);
                            if (n <= 0) break;
                            headerBuf.Add(oneByte[0]);
                            int len = headerBuf.Count;
                            if (len >= 4 &&
                                headerBuf[len - 4] == 13 && headerBuf[len - 3] == 10 &&
                                headerBuf[len - 2] == 13 && headerBuf[len - 1] == 10)
                            {
                                headerEndIdx = len - 4;
                                break;
                            }
                        }

                        if (headerEndIdx <= 0) return;

                        string headerText = Encoding.UTF8.GetString(headerBuf.ToArray(), 0, headerEndIdx);
                        string[] headerLines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
                        if (headerLines.Length == 0 || string.IsNullOrWhiteSpace(headerLines[0])) return;

                        string[] parts = headerLines[0].Split(' ');
                        if (parts.Length < 2) return;

                        string method = parts[0].ToUpper();
                        string urlPath = parts[1];

                        // Separar path y query string
                        string path = urlPath;
                        string query = "";
                        int qIdx = urlPath.IndexOf('?');
                        if (qIdx != -1)
                        {
                            path = urlPath.Substring(0, qIdx);
                            query = urlPath.Substring(qIdx + 1);
                        }

                        // 2. Parsear Headers
                        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        int contentLength = 0;
                        for (int i = 1; i < headerLines.Length; i++)
                        {
                            string hLine = headerLines[i];
                            int colon = hLine.IndexOf(':');
                            if (colon > 0)
                            {
                                string headerName = hLine.Substring(0, colon).Trim();
                                string headerVal = hLine.Substring(colon + 1).Trim();
                                headers[headerName] = headerVal;
                                if (headerName.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                                {
                                    int.TryParse(headerVal, out contentLength);
                                }
                            }
                        }

                        // 3. Leer Body exacto en BYTES (UTF-8 seguro)
                        string body = "";
                        if (contentLength > 0 && contentLength <= 10 * 1024 * 1024)
                        {
                            byte[] bodyBytes = new byte[contentLength];
                            int totalRead = 0;
                            while (totalRead < contentLength)
                            {
                                int read = await stream.ReadAsync(bodyBytes, totalRead, contentLength - totalRead);
                                if (read <= 0) break;
                                totalRead += read;
                            }
                            body = Encoding.UTF8.GetString(bodyBytes, 0, totalRead);
                        }

                        // 4. Manejar CORS OPTIONS
                        if (method == "OPTIONS")
                        {
                            await ResponderVacioAsync(stream, 204, "No Content");
                            return;
                        }

                        // 5. Enrutamiento
                        if (method == "GET" && (path == "/" || path == "/index.html" || path == "/tablet"))
                        {
                            await ServirArchivoWebAsync(stream, "tablet.html", "text/html; charset=utf-8");
                        }
                        else if (method == "GET" && path == "/dueno")
                        {
                            await ServirArchivoWebAsync(stream, "dueno.html", "text/html; charset=utf-8");
                        }
                        else if (method == "POST" && path == "/api/dueno/login")
                        {
                            await ProcesarDuenoLoginAsync(stream, body);
                        }
                        else if (method == "POST" && path == "/api/dueno/logout")
                        {
                            string tok = headers.ContainsKey("X-Dueno-Token") ? headers["X-Dueno-Token"] : "";
                            lock (_lockTokens) { if (!string.IsNullOrEmpty(tok)) _duenoTokens.Remove(tok); }
                            await ResponderJsonAsync(stream, 200, new { success = true });
                        }
                        else if (method == "GET" && path == "/api/dueno/resumen")
                        {
                            string tok = headers.ContainsKey("X-Dueno-Token") ? headers["X-Dueno-Token"] : "";
                            if (!ValidarTokenDueno(tok))
                            {
                                await ResponderJsonAsync(stream, 401, new { success = false, mensaje = "No autorizado" });
                                return;
                            }
                            await ResponderJsonAsync(stream, 200, KpiService.ObtenerResumenDueno());
                        }
                        else if (method == "GET" && path == "/manifest.json")
                        {
                            await ServirArchivoWebAsync(stream, "manifest.json", "application/manifest+json; charset=utf-8");
                        }
                        else if (method == "GET" && (path == "/icon-192.png" || path == "/icon-512.png" || path == "/logo.png"))
                        {
                            await ServirIconoPngAsync(stream);
                        }
                        else if (method == "GET" && path == "/api/status")
                        {
                            string ua = headers.ContainsKey("User-Agent") ? headers["User-Agent"] : "";
                            string puesto = ExtraerParametroQuery(query, "puesto");
                            string vendedor = ExtraerParametroQuery(query, "vendedor");
                            string authStr = ExtraerParametroQuery(query, "auth");
                            string deviceId = ExtraerParametroQuery(query, "deviceId");
                            if (!string.IsNullOrEmpty(puesto) || !string.IsNullOrEmpty(deviceId))
                            {
                                RegistrarPingDispositivo(remoteIp, deviceId, ua, puesto, vendedor, authStr == "1");
                            }

                            var turno = CajaService.ObtenerTurnoActivo();
                            var pendientes = PedidoService.ObtenerPendientes();
                            string empresa = DatabaseHelper.GetConfiguracion("NombreEmpresa");
                            string sucursal = DatabaseHelper.GetConfiguracion("Sucursal_Nombre");
                            string pinReq = DatabaseHelper.GetConfiguracion("Tablets_Pin");
                            int inactSeg = DatabaseHelper.GetConfigInt("Tablets_InactividadSegundos", 120);
                            var data = new Dictionary<string, object>
                            {
                                { "status", "online" },
                                { "cajaAbierta", turno != null },
                                { "pedidosPendientes", pendientes.Count },
                                { "horaServidor", DateTime.Now.ToString("HH:mm:ss") },
                                { "empresa", string.IsNullOrEmpty(empresa) ? "ZyncPOS" : empresa },
                                { "sucursal", string.IsNullOrEmpty(sucursal) ? "Casa Matriz" : sucursal },
                                { "pinRequerido", !string.IsNullOrEmpty(pinReq) },
                                { "inactividadSegundos", inactSeg }
                            };
                            await ResponderJsonAsync(stream, 200, data);
                        }
                        else if (method == "POST" && path == "/api/login-rapido")
                        {
                            await ProcesarLoginRapidoAsync(stream, body);
                        }
                        else if (method == "GET" && path == "/api/vendedores")
                        {
                            var usuarios = UsuarioService.ObtenerTodosLosUsuarios();
                            var lista = new List<object>();
                            foreach (var u in usuarios)
                            {
                                if (u.Activo)
                                {
                                    lista.Add(new
                                    {
                                        id = u.IdUsuario,
                                        usuario = u.NombreUsuario,
                                        nombre = string.IsNullOrWhiteSpace(u.NombreCompleto) ? u.NombreUsuario : u.NombreCompleto,
                                        rol = u.Rol
                                    });
                                }
                            }
                            await ResponderJsonAsync(stream, 200, lista);
                        }
                        else if (method == "GET" && path == "/api/productos")
                        {
                            var prods = ProductoService.ObtenerTodos(true);
                            var lista = new List<object>();
                            foreach (var p in prods)
                            {
                                lista.Add(new
                                {
                                    id = p.IdProducto,
                                    codigo = p.CodigoBarras,
                                    sku = p.SKU,
                                    nombre = p.Nombre,
                                    precio = (int)Math.Round(p.PrecioVenta),
                                    stock = p.StockActual,
                                    categoria = p.NombreCategoria
                                });
                            }
                            await ResponderJsonAsync(stream, 200, lista);
                        }
                        else if (method == "GET" && path == "/api/buscar-codigo")
                        {
                            string codigo = "";
                            if (!string.IsNullOrEmpty(query))
                            {
                                foreach (var kv in query.Split('&'))
                                {
                                    var p = kv.Split('=');
                                    if (p.Length == 2 && p[0] == "codigo")
                                        codigo = Uri.UnescapeDataString(p[1]);
                                }
                            }
                            var prod = ProductoService.ResolverProductoPorCodigo(codigo);
                            if (prod != null && (prod.Estado == null || prod.Estado == "Activo"))
                            {
                                await ResponderJsonAsync(stream, 200, new
                                {
                                    success = true,
                                    producto = new
                                    {
                                        id = prod.IdProducto,
                                        codigo = prod.CodigoBarras,
                                        sku = prod.SKU,
                                        nombre = prod.Nombre,
                                        precio = (int)Math.Round(prod.PrecioVenta),
                                        stock = prod.StockActual,
                                        categoria = prod.NombreCategoria
                                    }
                                });
                            }
                            else
                            {
                                await ResponderJsonAsync(stream, 200, new { success = false, mensaje = "Producto no encontrado" });
                            }
                        }
                        else if (method == "GET" && path == "/api/mis-pedidos")
                        {
                            int idVendedor = 1;
                            if (!string.IsNullOrEmpty(query))
                            {
                                foreach (var kv in query.Split('&'))
                                {
                                    var p = kv.Split('=');
                                    if (p.Length == 2 && p[0] == "idVendedor")
                                    {
                                        int.TryParse(p[1], out idVendedor);
                                    }
                                }
                            }
                            var pedidos = PedidoService.ObtenerPedidosPorVendedor(idVendedor);
                            var lista = new List<object>();
                            foreach (var ped in pedidos)
                            {
                                lista.Add(new
                                {
                                    idPedido = ped.IdPedido,
                                    hora = ped.Fecha.ToString("HH:mm"),
                                    total = (int)Math.Round(ped.Total),
                                    estado = ped.Estado,
                                    nota = ped.Nota ?? ""
                                });
                            }
                            await ResponderJsonAsync(stream, 200, lista);
                        }
                        else if (method == "POST" && path == "/api/pedidos")
                        {
                            await ProcesarNuevoPedidoAsync(stream, body);
                        }
                        else if (method == "POST" && path == "/api/pedidos/cancelar")
                        {
                            await ProcesarCancelarPedidoAsync(stream, body);
                        }
                        else if (method == "POST" && path == "/api/escanear-foto")
                        {
                            await ProcesarEscaneoFotoAsync(stream, body);
                        }
                        else
                        {
                            await ResponderTextoAsync(stream, 404, "Not Found", "Ruta no encontrada");
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Error en cliente HTTP: " + ex.Message);
                }
            }
        }

        private static async Task ServirArchivoWebAsync(NetworkStream stream, string fileName, string contentType)
        {
            string localFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Web", fileName);
            string content = File.Exists(localFilePath)
                ? File.ReadAllText(localFilePath, Encoding.UTF8)
                : (fileName == "manifest.json" ? "{}" : "<html><body><h2>ZyncPOS</h2><p>Archivo Web/" + fileName + " no encontrado.</p></body></html>");

            byte[] bytes = Encoding.UTF8.GetBytes(content);
            string header = string.Format(
                "HTTP/1.1 200 OK\r\n" +
                "Content-Type: {0}\r\n" +
                "Content-Length: {1}\r\n" +
                "Connection: close\r\n" +
                "Cache-Control: no-cache\r\n" +
                "Access-Control-Allow-Origin: *\r\n\r\n",
                contentType, bytes.Length);

            byte[] headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
            await stream.WriteAsync(bytes, 0, bytes.Length);
            await stream.FlushAsync();
        }

        private static async Task ServirIconoPngAsync(NetworkStream stream)
        {
            string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "logo.png");
            if (!File.Exists(logoPath))
            {
                await ResponderVacioAsync(stream, 404, "Not Found");
                return;
            }
            byte[] bytes = File.ReadAllBytes(logoPath);
            string header = string.Format(
                "HTTP/1.1 200 OK\r\n" +
                "Content-Type: image/png\r\n" +
                "Content-Length: {0}\r\n" +
                "Connection: close\r\n" +
                "Cache-Control: public, max-age=86400\r\n" +
                "Access-Control-Allow-Origin: *\r\n\r\n",
                bytes.Length);
            byte[] headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
            await stream.WriteAsync(bytes, 0, bytes.Length);
            await stream.FlushAsync();
        }

        private static async Task ProcesarLoginRapidoAsync(NetworkStream stream, string jsonBody)
        {
            try
            {
                var data = _serializer.Deserialize<Dictionary<string, object>>(jsonBody);
                string codigo = data != null && data.ContainsKey("codigo") && data["codigo"] != null
                    ? data["codigo"].ToString().Trim()
                    : "";

                var usuario = UsuarioService.AutenticarPorPinOCredencial(codigo);
                if (usuario == null)
                {
                    await ResponderJsonAsync(stream, 200, new { success = false, mensaje = "PIN o credencial no reconocida" });
                    return;
                }

                await ResponderJsonAsync(stream, 200, new
                {
                    success = true,
                    usuario = new
                    {
                        id = usuario.IdUsuario,
                        usuario = usuario.NombreUsuario,
                        nombre = string.IsNullOrWhiteSpace(usuario.NombreCompleto) ? usuario.NombreUsuario : usuario.NombreCompleto,
                        rol = usuario.Rol
                    }
                });
            }
            catch (Exception ex)
            {
                await ResponderJsonAsync(stream, 500, new { success = false, mensaje = ex.Message });
            }
        }

        private static bool ValidarTokenDueno(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            lock (_lockTokens)
            {
                DateTime exp;
                if (_duenoTokens.TryGetValue(token, out exp))
                {
                    if (exp > DateTime.Now) return true;
                    _duenoTokens.Remove(token);
                }
            }
            return false;
        }

        private static async Task ProcesarDuenoLoginAsync(NetworkStream stream, string jsonBody)
        {
            try
            {
                var data = _serializer.Deserialize<Dictionary<string, object>>(jsonBody);
                string usuario = data != null && data.ContainsKey("usuario") && data["usuario"] != null ? data["usuario"].ToString().Trim() : "";
                string password = data != null && data.ContainsKey("password") && data["password"] != null ? data["password"].ToString() : "";

                var u = UsuarioService.Autenticar(usuario, password);
                if (u == null || u.Rol != RolesPermisos.Supervisor)
                {
                    await ResponderJsonAsync(stream, 200, new { success = false, mensaje = "Usuario o contraseña incorrectos (requiere rol Supervisor)." });
                    return;
                }

                string token = Guid.NewGuid().ToString("N");
                lock (_lockTokens)
                {
                    _duenoTokens[token] = DateTime.Now.AddHours(12);
                }
                await ResponderJsonAsync(stream, 200, new { success = true, token = token });
            }
            catch (Exception ex)
            {
                await ResponderJsonAsync(stream, 500, new { success = false, mensaje = ex.Message });
            }
        }

        private static async Task ProcesarNuevoPedidoAsync(NetworkStream stream, string jsonBody)
        {
            try
            {
                var data = _serializer.Deserialize<Dictionary<string, object>>(jsonBody);
                if (data == null || !data.ContainsKey("items"))
                {
                    await ResponderJsonAsync(stream, 400, new { success = false, mensaje = "Datos de pedido inválidos" });
                    return;
                }

                int idVendedor = 1;
                if (data.ContainsKey("idVendedor") && data["idVendedor"] != null)
                {
                    int.TryParse(data["idVendedor"].ToString(), out idVendedor);
                }

                string nota = "";
                if (data.ContainsKey("nota") && data["nota"] != null)
                {
                    nota = data["nota"].ToString();
                }

                string puesto = "Tablet";
                if (data.ContainsKey("puesto") && data["puesto"] != null && !string.IsNullOrWhiteSpace(data["puesto"].ToString()))
                {
                    puesto = data["puesto"].ToString().Trim();
                }

                var rawItems = data["items"] as ArrayList;
                if (rawItems == null || rawItems.Count == 0)
                {
                    await ResponderJsonAsync(stream, 400, new { success = false, mensaje = "El carrito no tiene productos" });
                    return;
                }

                string pinConfigurado = DatabaseHelper.GetConfiguracion("Tablets_Pin");
                if (!string.IsNullOrEmpty(pinConfigurado))
                {
                    string pinRecibido = data.ContainsKey("pin") && data["pin"] != null ? data["pin"].ToString().Trim() : "";
                    if (pinRecibido != pinConfigurado)
                    {
                        await ResponderJsonAsync(stream, 400, new { success = false, pinInvalido = true, mensaje = "PIN de seguridad incorrecto para enviar pedidos." });
                        return;
                    }
                }

                bool permitirStockNegativo = DatabaseHelper.GetConfigBool("Stock_PermitirNegativo", false);
                var itemsVenta = new List<ItemVenta>();
                int idPedido = 0;

                // Serializar lectura de stock + creación de pedido en SQLite para evitar race conditions / database is locked
                string errorValidacion = null;
                lock (DatabaseHelper.WriteLock)
                {
                    foreach (Dictionary<string, object> itemObj in rawItems)
                    {
                        int idProd = Convert.ToInt32(itemObj["idProducto"]);
                        int cantidad = Convert.ToInt32(itemObj["cantidad"]);
                        if (cantidad <= 0) continue;

                        var prod = ProductoService.BuscarPorId(idProd);
                        if (prod == null || (prod.Estado != null && prod.Estado != "Activo"))
                        {
                            errorValidacion = "Uno de los productos ya no está disponible.";
                            break;
                        }
                        if (!permitirStockNegativo && prod.StockActual < cantidad)
                        {
                            errorValidacion = string.Format("Stock insuficiente para '{0}'. Disponible: {1}, solicitado: {2}.", prod.Nombre, prod.StockActual, cantidad);
                            break;
                        }
                        if (itemObj.ContainsKey("codigoEscaneado") && itemObj["codigoEscaneado"] != null)
                        {
                            string codEsc = itemObj["codigoEscaneado"].ToString();
                            var prodPesable = ProductoService.ResolverProductoPorCodigo(codEsc);
                            if (prodPesable != null && prodPesable.IdProducto == prod.IdProducto)
                            {
                                prod = prodPesable;
                            }
                        }
                        itemsVenta.Add(new ItemVenta(prod, cantidad));
                    }

                    if (errorValidacion == null && itemsVenta.Count > 0)
                    {
                        idPedido = PedidoService.CrearPedido(idVendedor, itemsVenta, null, nota, puesto);
                    }
                }

                if (errorValidacion != null)
                {
                    await ResponderJsonAsync(stream, 400, new { success = false, mensaje = errorValidacion });
                    return;
                }

                if (itemsVenta.Count == 0)
                {
                    await ResponderJsonAsync(stream, 400, new { success = false, mensaje = "No se encontraron los productos especificados" });
                    return;
                }

                decimal total = 0;
                foreach (var it in itemsVenta) total += it.Subtotal;

                // Obtener nombre del vendedor
                string nombreVendedor = "Vendedor";
                var usuarios = UsuarioService.ObtenerTodosLosUsuarios();
                var vend = usuarios.Find(u => u.IdUsuario == idVendedor);
                if (vend != null)
                {
                    nombreVendedor = !string.IsNullOrWhiteSpace(vend.NombreCompleto) ? vend.NombreCompleto : vend.NombreUsuario;
                }

                // Guardar en log en memoria
                lock (_lockLogs)
                {
                    _pedidosRecibidos.Insert(0, new PedidoTabletLog
                    {
                        IdPedido = idPedido,
                        Hora = DateTime.Now,
                        Vendedor = nombreVendedor,
                        Puesto = puesto,
                        Total = total,
                        Nota = nota,
                        CantidadItems = itemsVenta.Count
                    });
                    if (_pedidosRecibidos.Count > 100) _pedidosRecibidos.RemoveAt(_pedidosRecibidos.Count - 1);
                }

                // Disparar evento a la PC de Caja
                try
                {
                    OnNuevoPedidoRecibido?.Invoke(idPedido, nombreVendedor, total, nota);
                }
                catch { }

                await ResponderJsonAsync(stream, 200, new
                {
                    success = true,
                    idPedido = idPedido,
                    total = (int)Math.Round(total),
                    mensaje = "Pedido enviado a caja correctamente"
                });
            }
            catch (Exception ex)
            {
                await ResponderJsonAsync(stream, 500, new { success = false, mensaje = "Error interno: " + ex.Message });
            }
        }

        private static async Task ProcesarCancelarPedidoAsync(NetworkStream stream, string jsonBody)
        {
            try
            {
                var data = _serializer.Deserialize<Dictionary<string, object>>(jsonBody);
                if (data == null || !data.ContainsKey("idPedido"))
                {
                    await ResponderJsonAsync(stream, 400, new { success = false, mensaje = "ID de pedido requerido" });
                    return;
                }

                int idPedido = Convert.ToInt32(data["idPedido"]);
                bool ok = PedidoService.CancelarPedido(idPedido);
                if (ok)
                {
                    await ResponderJsonAsync(stream, 200, new { success = true, mensaje = "Pedido #" + idPedido + " cancelado." });
                }
                else
                {
                    await ResponderJsonAsync(stream, 400, new { success = false, mensaje = "El pedido ya fue cobrado o cancelado previamente." });
                }
            }
            catch (Exception ex)
            {
                await ResponderJsonAsync(stream, 500, new { success = false, mensaje = "Error interno: " + ex.Message });
            }
        }

        private static async Task ProcesarEscaneoFotoAsync(NetworkStream stream, string jsonBody)
        {
            try
            {
                var data = _serializer.Deserialize<Dictionary<string, object>>(jsonBody);
                if (data == null || !data.ContainsKey("imagen"))
                {
                    await ResponderJsonAsync(stream, 400, new { success = false, mensaje = "No se recibió ninguna imagen" });
                    return;
                }

                string base64 = data["imagen"] != null ? data["imagen"].ToString() : "";
                int commaIdx = base64.IndexOf(',');
                if (commaIdx >= 0) base64 = base64.Substring(commaIdx + 1);

                if (string.IsNullOrWhiteSpace(base64))
                {
                    await ResponderJsonAsync(stream, 400, new { success = false, mensaje = "Imagen vacía" });
                    return;
                }

                byte[] bytes = Convert.FromBase64String(base64);
                using (var ms = new MemoryStream(bytes))
                using (var bmp = new Bitmap(ms))
                {
                    var res = BarcodeHelper.Decodificar(bmp);
                    if (res != null && !string.IsNullOrWhiteSpace(res.Text))
                    {
                        var prod = ProductoService.ResolverProductoPorCodigo(res.Text);

                        await ResponderJsonAsync(stream, 200, new
                        {
                            success = true,
                            codigo = res.Text,
                            formato = res.Format.ToString(),
                            producto = prod != null ? new
                            {
                                id = prod.IdProducto,
                                codigo = prod.CodigoBarras,
                                sku = prod.SKU,
                                nombre = prod.Nombre,
                                precio = (int)Math.Round(prod.PrecioVenta),
                                stock = prod.StockActual
                            } : null
                        });
                    }
                    else
                    {
                        await ResponderJsonAsync(stream, 200, new
                        {
                            success = false,
                            mensaje = "No se detectó código de barra en la foto. Acérquese más al código con buena luz."
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                await ResponderJsonAsync(stream, 500, new { success = false, mensaje = "Error al procesar foto: " + ex.Message });
            }
        }

        private static async Task ResponderJsonAsync(NetworkStream stream, int statusCode, object data)
        {
            string json = _serializer.Serialize(data);
            byte[] bytes = Encoding.UTF8.GetBytes(json);

            string statusMsg = statusCode == 200 ? "OK" :
                               statusCode == 400 ? "Bad Request" :
                               statusCode == 404 ? "Not Found" :
                               statusCode == 409 ? "Conflict" : "Internal Server Error";
            string header = string.Format(
                "HTTP/1.1 {0} {1}\r\n" +
                "Content-Type: application/json; charset=utf-8\r\n" +
                "Content-Length: {2}\r\n" +
                "Connection: close\r\n" +
                "Access-Control-Allow-Origin: *\r\n" +
                "Access-Control-Allow-Methods: GET, POST, OPTIONS\r\n" +
                "Access-Control-Allow-Headers: Content-Type, X-Dueno-Token\r\n\r\n",
                statusCode, statusMsg, bytes.Length);

            byte[] headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
            await stream.WriteAsync(bytes, 0, bytes.Length);
            await stream.FlushAsync();
        }

        private static async Task ResponderTextoAsync(NetworkStream stream, int statusCode, string statusMsg, string texto)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(texto);
            string header = string.Format(
                "HTTP/1.1 {0} {1}\r\n" +
                "Content-Type: text/plain; charset=utf-8\r\n" +
                "Content-Length: {2}\r\n" +
                "Connection: close\r\n" +
                "Access-Control-Allow-Origin: *\r\n\r\n",
                statusCode, statusMsg, bytes.Length);

            byte[] headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
            await stream.WriteAsync(bytes, 0, bytes.Length);
            await stream.FlushAsync();
        }

        private static async Task ResponderVacioAsync(NetworkStream stream, int statusCode, string statusMsg)
        {
            string header = string.Format(
                "HTTP/1.1 {0} {1}\r\n" +
                "Content-Length: 0\r\n" +
                "Connection: close\r\n" +
                "Access-Control-Allow-Origin: *\r\n" +
                "Access-Control-Allow-Methods: GET, POST, OPTIONS\r\n" +
                "Access-Control-Allow-Headers: Content-Type, X-Dueno-Token\r\n\r\n",
                statusCode, statusMsg);

            byte[] headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
            await stream.FlushAsync();
        }

        public static List<string> ObtenerDireccionesIPLocales()
        {
            var ips = new List<string>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    var ipProps = ni.GetIPProperties();
                    foreach (UnicastIPAddressInformation ip in ipProps.UnicastAddresses)
                    {
                        if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            string sIp = ip.Address.ToString();
                            if (!sIp.StartsWith("127.") && !sIp.StartsWith("169.254."))
                            {
                                ips.Add(sIp);
                            }
                        }
                    }
                }
            }
            catch { }

            if (ips.Count == 0) ips.Add("127.0.0.1");
            return ips;
        }

        public static string ObtenerIPPrincipal()
        {
            var ips = ObtenerDireccionesIPLocales();
            // Preferir IPs de rango Wi-Fi típico (192.168.x.x o 10.x.x.x o 172.16-31.x.x)
            foreach (var ip in ips)
            {
                if (ip.StartsWith("192.168.")) return ip;
            }
            foreach (var ip in ips)
            {
                if (ip.StartsWith("10.")) return ip;
            }
            foreach (var ip in ips)
            {
                if (ip.StartsWith("172.")) return ip;
            }
            return ips[0];
        }

        public static string ObtenerUrlServidor(string ip = null)
        {
            string targetIp = string.IsNullOrEmpty(ip) ? ObtenerIPPrincipal() : ip;
            return string.Format("http://{0}:{1}", targetIp, _port);
        }

        public static Bitmap GenerarCodigoQR(string texto, int ancho = 260, int alto = 260)
        {
            try
            {
                var writer = new BarcodeWriter
                {
                    Format = BarcodeFormat.QR_CODE,
                    Options = new QrCodeEncodingOptions
                    {
                        Width = ancho,
                        Height = alto,
                        Margin = 1
                    }
                };
                return writer.Write(texto);
            }
            catch
            {
                // Fallback bitmap en caso de falla
                Bitmap bmp = new Bitmap(ancho, alto);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    using (Font f = new Font("Arial", 10))
                    using (SolidBrush b = new SolidBrush(Color.Black))
                    {
                        g.DrawString("QR no disponible", f, b, 10, 10);
                    }
                }
                return bmp;
            }
        }

        private static string ExtraerParametroQuery(string query, string key)
        {
            if (string.IsNullOrEmpty(query)) return "";
            string[] pares = query.Split('&');
            foreach (string par in pares)
            {
                int idx = par.IndexOf('=');
                if (idx > 0)
                {
                    string k = Uri.UnescapeDataString(par.Substring(0, idx));
                    if (k.Equals(key, StringComparison.OrdinalIgnoreCase))
                    {
                        return Uri.UnescapeDataString(par.Substring(idx + 1).Replace('+', ' '));
                    }
                }
            }
            return "";
        }

        private static string DetectarTipoDispositivo(string userAgent)
        {
            if (string.IsNullOrWhiteSpace(userAgent)) return "Dispositivo Web";
            string ua = userAgent.ToLowerInvariant();
            if (ua.Contains("android")) return ua.Contains("mobile") ? "📱 Android (Celular)" : "📲 Android (Tablet)";
            if (ua.Contains("iphone")) return "📱 iPhone";
            if (ua.Contains("ipad")) return "📲 iPad";
            if (ua.Contains("windows")) return "💻 PC Windows";
            if (ua.Contains("macintosh")) return "💻 Mac";
            return "🌐 Navegador Web";
        }

        private static void RegistrarPingDispositivo(string ip, string deviceId, string userAgent, string puesto, string vendedor, bool autenticado)
        {
            string key = !string.IsNullOrWhiteSpace(deviceId) ? deviceId : (ip + "|" + puesto);
            lock (_lockDispositivos)
            {
                _dispositivosConectados[key] = new DispositivoTabletConectado
                {
                    IdCliente = key,
                    Ip = ip,
                    Dispositivo = DetectarTipoDispositivo(userAgent),
                    Puesto = string.IsNullOrWhiteSpace(puesto) ? "Puesto 1" : puesto,
                    UsuarioActivo = string.IsNullOrWhiteSpace(vendedor) ? "Sin identificar" : vendedor,
                    Autenticado = autenticado,
                    UltimoPing = DateTime.Now
                };
            }
        }

        public static List<DispositivoTabletConectado> ObtenerDispositivosConectados()
        {
            var resultado = new List<DispositivoTabletConectado>();
            DateTime ahora = DateTime.Now;
            lock (_lockDispositivos)
            {
                var expirados = new List<string>();
                foreach (var kv in _dispositivosConectados)
                {
                    double seg = (ahora - kv.Value.UltimoPing).TotalSeconds;
                    if (seg > 180)
                    {
                        expirados.Add(kv.Key);
                    }
                    else if (seg <= 45)
                    {
                        resultado.Add(kv.Value);
                    }
                }
                foreach (var k in expirados) _dispositivosConectados.Remove(k);
            }
            resultado.Sort((a, b) => b.UltimoPing.CompareTo(a.UltimoPing));
            return resultado;
        }
    }
}
