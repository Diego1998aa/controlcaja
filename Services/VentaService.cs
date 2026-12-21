using System;
using System.Data;
using System.Data.SQLite;
using System.Collections.Generic;
using SistemaPOS.Data;
using SistemaPOS.Models;

namespace SistemaPOS.Services
{
    public class VentaService
    {
        // Registrar venta completa con soporte para Boleta/Factura y Pagos Mixtos
        public static int RegistrarVenta(List<ItemVenta> items, string metodoPago, decimal montoRecibido, 
                                         int idUsuarioCajero, decimal descuento = 0, decimal tasaIVA = 0, 
                                         string numeroVoucher = null, int? idPedido = null, int? idTurno = null,
                                         string tipoDocumento = "Boleta", Cliente cliente = null,
                                         DetallePagoMixto pagoMixto = null, string comprobanteTransferencia = null)
        {
            // Si no se especificó turno, asociar automáticamente al turno activo (si hay uno)
            int? idTurnoFinal = idTurno;
            if (!idTurnoFinal.HasValue)
            {
                var turnoActivo = CajaService.ObtenerTurnoActivo();
                if (turnoActivo != null)
                {
                    idTurnoFinal = turnoActivo.IdTurno;
                }
            }

            // Si hay cliente con RUT y Razón Social, asegurar guardado en el catálogo
            int? idClienteAsociado = null;
            if (cliente != null && !string.IsNullOrWhiteSpace(cliente.RUT) && !string.IsNullOrWhiteSpace(cliente.RazonSocial))
            {
                try
                {
                    idClienteAsociado = ClienteService.GuardarOActualizar(cliente);
                }
                catch { }
            }

            lock (DatabaseHelper.WriteLock)
            {
            using (var conn = DatabaseHelper.GetOpenConnection())
            {
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // Calcular totales (Precios son Brutos / IVA incluido)
                        decimal totalBruto = 0;
                        foreach (var item in items)
                        {
                            totalBruto += item.Subtotal;
                        }

                        if (descuento < 0) descuento = 0;
                        if (descuento > totalBruto) descuento = totalBruto;

                        decimal total = totalBruto - descuento;
                        decimal subtotalNeto = total / (1 + tasaIVA);
                        decimal iva = total - subtotalNeto;

                        // Determinar desgloses por método de pago
                        decimal montoEfectivo = 0;
                        decimal montoTarjeta = 0;
                        decimal montoTransferencia = 0;
                        decimal cambio = 0;

                        if (metodoPago == "Efectivo")
                        {
                            montoEfectivo = total;
                            cambio = Math.Max(0, montoRecibido - total);
                        }
                        else if (metodoPago == "Tarjeta")
                        {
                            montoTarjeta = total;
                            montoRecibido = total;
                            cambio = 0;
                        }
                        else if (metodoPago == "Transferencia")
                        {
                            montoTransferencia = total;
                            montoRecibido = total;
                            cambio = 0;
                        }
                        else if (metodoPago != null && metodoPago.StartsWith("Pago Mixto") && pagoMixto != null)
                        {
                            montoEfectivo = pagoMixto.MontoEfectivo;
                            montoTarjeta = pagoMixto.MontoTarjeta;
                            montoTransferencia = pagoMixto.MontoTransferencia;
                            montoRecibido = pagoMixto.TotalCubierto + pagoMixto.CambioEfectivo;
                            cambio = pagoMixto.CambioEfectivo;

                            if (!string.IsNullOrWhiteSpace(pagoMixto.VoucherTarjeta))
                                numeroVoucher = pagoMixto.VoucherTarjeta;
                            if (!string.IsNullOrWhiteSpace(pagoMixto.ComprobanteTransferencia))
                                comprobanteTransferencia = pagoMixto.ComprobanteTransferencia;
                        }

                        // Insertar venta
                        string sqlVenta = @"
                            INSERT INTO Ventas 
                            (IdUsuarioCajero, FechaHora, Subtotal, IVA, Descuento, Total, MetodoPago, MontoRecibido, MontoCambio, 
                             NumeroVoucher, IdPedido, IdTurno, TipoDocumento, IdCliente, RUTCliente, RazonSocialCliente, 
                             GiroCliente, DireccionCliente, ComunaCliente, MontoEfectivo, MontoTarjeta, MontoTransferencia, ComprobanteTransferencia)
                            VALUES 
                            (@cajero, datetime('now', 'localtime'), @subtotal, @iva, @descuento, @total, @metodo, @recibido, @cambio, 
                             @voucher, @idPedido, @idTurno, @tipoDoc, @idCliente, @rutCli, @razonCli, 
                             @giroCli, @dirCli, @comunaCli, @montoEf, @montoTar, @montoTrans, @compTrans);
                            SELECT last_insert_rowid();
                        ";

                        int idVenta;
                        using (var cmd = new SQLiteCommand(sqlVenta, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@cajero", idUsuarioCajero);
                            cmd.Parameters.AddWithValue("@subtotal", subtotalNeto); // Guardamos el Neto
                            cmd.Parameters.AddWithValue("@iva", iva);
                            cmd.Parameters.AddWithValue("@descuento", descuento);
                            cmd.Parameters.AddWithValue("@total", total);
                            cmd.Parameters.AddWithValue("@metodo", metodoPago);
                            cmd.Parameters.AddWithValue("@recibido", montoRecibido);
                            cmd.Parameters.AddWithValue("@cambio", cambio);
                            cmd.Parameters.AddWithValue("@voucher", (object)numeroVoucher ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@idPedido", (object)idPedido ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@idTurno", (object)idTurnoFinal ?? DBNull.Value);

                            // Parámetros DTE y Facturación
                            cmd.Parameters.AddWithValue("@tipoDoc", string.IsNullOrWhiteSpace(tipoDocumento) ? "Boleta" : tipoDocumento);
                            cmd.Parameters.AddWithValue("@idCliente", idClienteAsociado.HasValue ? (object)idClienteAsociado.Value : DBNull.Value);
                            cmd.Parameters.AddWithValue("@rutCli", cliente != null && !string.IsNullOrWhiteSpace(cliente.RUT) ? (object)cliente.RUT : DBNull.Value);
                            cmd.Parameters.AddWithValue("@razonCli", cliente != null && !string.IsNullOrWhiteSpace(cliente.RazonSocial) ? (object)cliente.RazonSocial : DBNull.Value);
                            cmd.Parameters.AddWithValue("@giroCli", cliente != null && !string.IsNullOrWhiteSpace(cliente.Giro) ? (object)cliente.Giro : DBNull.Value);
                            cmd.Parameters.AddWithValue("@dirCli", cliente != null && !string.IsNullOrWhiteSpace(cliente.Direccion) ? (object)cliente.Direccion : DBNull.Value);
                            cmd.Parameters.AddWithValue("@comunaCli", cliente != null && !string.IsNullOrWhiteSpace(cliente.Comuna) ? (object)cliente.Comuna : DBNull.Value);

                            // Desgloses de pagos
                            cmd.Parameters.AddWithValue("@montoEf", montoEfectivo);
                            cmd.Parameters.AddWithValue("@montoTar", montoTarjeta);
                            cmd.Parameters.AddWithValue("@montoTrans", montoTransferencia);
                            cmd.Parameters.AddWithValue("@compTrans", (object)comprobanteTransferencia ?? DBNull.Value);

                            idVenta = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Insertar detalles y actualizar stock
                        string sqlDetalle = @"
                            INSERT INTO Detalle_Venta 
                            (IdVenta, IdProducto, Cantidad, PrecioUnitario, Subtotal)
                            VALUES (@venta, @producto, @cantidad, @precio, @subtotal)
                        ";

                        bool permitirStockNegativo = DatabaseHelper.GetConfigBool("Stock_PermitirNegativo", false);
                        string sqlSelectStock = @"SELECT StockActual, Nombre FROM Productos WHERE IdProducto = @id";

                        string sqlUpdateStock = permitirStockNegativo
                            ? @"UPDATE Productos SET StockActual = StockActual - @cantidad WHERE IdProducto = @id"
                            : @"UPDATE Productos SET StockActual = StockActual - @cantidad WHERE IdProducto = @id AND StockActual >= @cantidad";

                        string sqlMovimiento = @"
                            INSERT INTO Movimientos_Inventario 
                            (IdProducto, TipoMovimiento, Cantidad, StockAnterior, StockNuevo, Motivo, IdUsuario, FechaHora)
                            VALUES (@producto, 'Venta', @cantidad, @stockAnt, @stockNuevo, @motivo, @usuario, datetime('now', 'localtime'))
                        ";

                        foreach (var item in items)
                        {
                            // Verificar stock real dentro de la transacción
                            int stockAnterior = 0;
                            string nombreProd = item.Producto.Nombre;
                            using (var cmd = new SQLiteCommand(sqlSelectStock, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@id", item.Producto.IdProducto);
                                using (var reader = cmd.ExecuteReader())
                                {
                                    if (!reader.Read())
                                        throw new InvalidOperationException(string.Format("El producto '{0}' ya no existe.", nombreProd));
                                    stockAnterior = Convert.ToInt32(reader["StockActual"]);
                                    if (reader["Nombre"] != DBNull.Value)
                                        nombreProd = reader["Nombre"].ToString();
                                }
                            }

                            if (!permitirStockNegativo && stockAnterior < item.Cantidad)
                            {
                                throw new InvalidOperationException(string.Format(
                                    "Stock insuficiente para '{0}'. Disponible: {1}, requerido: {2}.",
                                    nombreProd, stockAnterior, item.Cantidad));
                            }

                            // Insertar detalle
                            using (var cmd = new SQLiteCommand(sqlDetalle, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@venta", idVenta);
                                cmd.Parameters.AddWithValue("@producto", item.Producto.IdProducto);
                                cmd.Parameters.AddWithValue("@cantidad", item.Cantidad);
                                cmd.Parameters.AddWithValue("@precio", item.Producto.PrecioVenta);
                                cmd.Parameters.AddWithValue("@subtotal", item.Subtotal);
                                cmd.ExecuteNonQuery();
                            }

                            // Actualizar stock atómicamente
                            using (var cmd = new SQLiteCommand(sqlUpdateStock, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@cantidad", item.Cantidad);
                                cmd.Parameters.AddWithValue("@id", item.Producto.IdProducto);
                                int affected = cmd.ExecuteNonQuery();
                                if (affected == 0)
                                    throw new InvalidOperationException(string.Format("No hay stock suficiente para '{0}'.", nombreProd));
                            }

                            // Registrar movimiento de inventario con stock real exacto
                            using (var cmd = new SQLiteCommand(sqlMovimiento, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@producto", item.Producto.IdProducto);
                                cmd.Parameters.AddWithValue("@cantidad", item.Cantidad);
                                cmd.Parameters.AddWithValue("@stockAnt", stockAnterior);
                                cmd.Parameters.AddWithValue("@stockNuevo", stockAnterior - item.Cantidad);
                                cmd.Parameters.AddWithValue("@motivo", "Venta #" + idVenta);
                                cmd.Parameters.AddWithValue("@usuario", idUsuarioCajero);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        // Si viene de un Pedido, actualizar estado a PAGADO (solo si sigue PENDIENTE o EN_COBRO)
                        if (idPedido.HasValue)
                        {
                            string sqlUpdatePedido = "UPDATE Pedidos SET Estado = 'PAGADO' WHERE IdPedido = @idPedido AND Estado IN ('PENDIENTE', 'EN_COBRO')";
                            using (var cmd = new SQLiteCommand(sqlUpdatePedido, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@idPedido", idPedido.Value);
                                int pedAffected = cmd.ExecuteNonQuery();
                                if (pedAffected == 0)
                                    throw new InvalidOperationException(string.Format("El Pedido #{0} ya fue cobrado o cancelado previamente.", idPedido.Value));
                            }
                        }

                        transaction.Commit();

                        if (idTurnoFinal.HasValue)
                        {
                            CajaService.ActualizarTotalesTurno(idTurnoFinal.Value);
                        }

                        return idVenta;
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            }
        }

        // Anular venta y reponer stock al inventario
        public static void AnularVenta(int idVenta, int idUsuarioSupervisor, string motivo = "Anulación por supervisor")
        {
            lock (DatabaseHelper.WriteLock)
            {
            using (var conn = DatabaseHelper.GetOpenConnection())
            {
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // Obtener datos de la venta
                        string sqlCheck = "SELECT Estado, IdTurno FROM Ventas WHERE IdVenta = @id";
                        string estadoActual = null;
                        int? idTurno = null;
                        using (var cmd = new SQLiteCommand(sqlCheck, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@id", idVenta);
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (!reader.Read())
                                    throw new InvalidOperationException("La venta no existe.");

                                estadoActual = reader["Estado"] != DBNull.Value ? reader["Estado"].ToString() : "";
                                if (reader["IdTurno"] != DBNull.Value)
                                    idTurno = Convert.ToInt32(reader["IdTurno"]);
                            }
                        }

                        if (estadoActual == "Anulada")
                            throw new InvalidOperationException("Esta venta ya fue anulada previamente.");

                        // Obtener items para devolver stock
                        string sqlItems = "SELECT IdProducto, Cantidad FROM Detalle_Venta WHERE IdVenta = @id";
                        var items = new List<Tuple<int, int>>();
                        using (var cmd = new SQLiteCommand(sqlItems, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@id", idVenta);
                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    items.Add(new Tuple<int, int>(Convert.ToInt32(reader["IdProducto"]), Convert.ToInt32(reader["Cantidad"])));
                                }
                            }
                        }

                        // Marcar venta como Anulada
                        string sqlUpdateVenta = "UPDATE Ventas SET Estado = 'Anulada' WHERE IdVenta = @id";
                        using (var cmd = new SQLiteCommand(sqlUpdateVenta, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@id", idVenta);
                            cmd.ExecuteNonQuery();
                        }

                        // Devolver stock y registrar movimiento
                        string sqlDevolverStock = "UPDATE Productos SET StockActual = StockActual + @cantidad WHERE IdProducto = @id";
                        string sqlStockActual = "SELECT StockActual FROM Productos WHERE IdProducto = @id";
                        string sqlMov = @"
                            INSERT INTO Movimientos_Inventario 
                            (IdProducto, TipoMovimiento, Cantidad, StockAnterior, StockNuevo, Motivo, IdUsuario)
                            VALUES (@producto, 'Entrada', @cantidad, @stockAnt, @stockNuevo, @motivo, @usuario)
                        ";

                        foreach (var item in items)
                        {
                            int idProd = item.Item1;
                            int cant = item.Item2;

                            int stockAnt = 0;
                            using (var cmd = new SQLiteCommand(sqlStockActual, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@id", idProd);
                                object res = cmd.ExecuteScalar();
                                if (res != null) stockAnt = Convert.ToInt32(res);
                            }

                            using (var cmd = new SQLiteCommand(sqlDevolverStock, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@cantidad", cant);
                                cmd.Parameters.AddWithValue("@id", idProd);
                                cmd.ExecuteNonQuery();
                            }

                            using (var cmd = new SQLiteCommand(sqlMov, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@producto", idProd);
                                cmd.Parameters.AddWithValue("@cantidad", cant);
                                cmd.Parameters.AddWithValue("@stockAnt", stockAnt);
                                cmd.Parameters.AddWithValue("@stockNuevo", stockAnt + cant);
                                cmd.Parameters.AddWithValue("@motivo", string.Format("Anulación Venta #{0}: {1}", idVenta, motivo));
                                cmd.Parameters.AddWithValue("@usuario", idUsuarioSupervisor);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();

                        AuditoriaService.Registrar("Anulación de Venta", "Ventas",
                            string.Format("Venta #{0} anulada por usuario #{1}. Motivo: {2}", idVenta, idUsuarioSupervisor, motivo));

                        if (idTurno.HasValue)
                        {
                            CajaService.ActualizarTotalesTurno(idTurno.Value);
                        }
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            }
        }

        // Obtener resumen de ventas
        public static DataTable ObtenerResumenVentas(DateTime fechaInicio, DateTime fechaFin)
        {
            // Asegurar rango completo de fechas
            string inicioStr = fechaInicio.Date.ToString("yyyy-MM-dd 00:00:00");
            string finStr = fechaFin.Date.ToString("yyyy-MM-dd 23:59:59");

            string sql = @"
                SELECT 
                    STRFTIME('%Y-%m-%d', FechaHora) as Fecha,
                    COUNT(*) as NumeroVentas,
                    SUM(Total) as TotalVentas,
                    SUM(CASE WHEN MontoEfectivo > 0 THEN MontoEfectivo WHEN MetodoPago = 'Efectivo' THEN Total ELSE 0 END) as TotalEfectivo,
                    SUM(CASE WHEN MontoTarjeta > 0 THEN MontoTarjeta WHEN MetodoPago = 'Tarjeta' THEN Total ELSE 0 END) as TotalTarjeta,
                    SUM(CASE WHEN MontoTransferencia > 0 THEN MontoTransferencia WHEN MetodoPago = 'Transferencia' THEN Total ELSE 0 END) as TotalTransferencia
                FROM Ventas
                WHERE (Estado IS NULL OR Estado != 'Anulada') AND FechaHora BETWEEN @inicio AND @fin
                GROUP BY STRFTIME('%Y-%m-%d', FechaHora)
                ORDER BY Fecha DESC
            ";

            var parameters = new SQLiteParameter[]
            {
                new SQLiteParameter("@inicio", inicioStr),
                new SQLiteParameter("@fin", finStr)
            };

            return DatabaseHelper.ExecuteQuery(sql, parameters);
        }

        // Obtener detalle de todas las ventas
        public static DataTable ObtenerVentasDetalladas(DateTime? fechaInicio, DateTime? fechaFin)
        {
            string sql = @"
                SELECT 
                    v.IdVenta as 'Folio',
                    COALESCE(v.TipoDocumento, 'Boleta') as 'Documento',
                    STRFTIME('%Y-%m-%d %H:%M', v.FechaHora) as 'Fecha',
                    u.NombreUsuario as 'Cajero',
                    v.MetodoPago as 'Método Pago',
                    v.Total,
                    COALESCE(v.RUTCliente, '-') as 'RUT Cliente',
                    COALESCE(v.RazonSocialCliente, '-') as 'Razón Social',
                    v.NumeroVoucher as 'Voucher',
                    v.IdTurno as 'Turno #',
                    COALESCE(v.Estado, 'Completada') as 'Estado'
                FROM Ventas v
                LEFT JOIN Usuarios u ON v.IdUsuarioCajero = u.IdUsuario
            ";

            List<SQLiteParameter> parameters = new List<SQLiteParameter>();

            if (fechaInicio.HasValue && fechaFin.HasValue)
            {
                sql += " WHERE v.FechaHora BETWEEN @inicio AND @fin";
                parameters.Add(new SQLiteParameter("@inicio", fechaInicio.Value.Date.ToString("yyyy-MM-dd 00:00:00")));
                parameters.Add(new SQLiteParameter("@fin", fechaFin.Value.Date.ToString("yyyy-MM-dd 23:59:59")));
            }

            sql += " ORDER BY v.FechaHora DESC";

            return DatabaseHelper.ExecuteQuery(sql, parameters.ToArray());
        }

        public static DataRow ObtenerVentaPorId(int idVenta)
        {
            string sql = @"
                SELECT 
                    v.*,
                    u.NombreUsuario as NombreCajero
                FROM Ventas v
                LEFT JOIN Usuarios u ON v.IdUsuarioCajero = u.IdUsuario
                WHERE v.IdVenta = @id
            ";
            var dt = DatabaseHelper.ExecuteQuery(sql, new SQLiteParameter[] { new SQLiteParameter("@id", idVenta) });
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataTable ObtenerDetalleProductosVenta(int idVenta)
        {
            string sql = @"
                SELECT 
                    dv.IdDetalle,
                    dv.IdProducto,
                    COALESCE(p.Nombre, 'Producto Eliminado') as Producto,
                    COALESCE(p.CodigoBarras, '') as CodigoBarras,
                    dv.Cantidad,
                    dv.PrecioUnitario,
                    dv.Subtotal
                FROM Detalle_Venta dv
                LEFT JOIN Productos p ON dv.IdProducto = p.IdProducto
                WHERE dv.IdVenta = @id
                ORDER BY dv.IdDetalle ASC
            ";
            return DatabaseHelper.ExecuteQuery(sql, new SQLiteParameter[] { new SQLiteParameter("@id", idVenta) });
        }

        public static MetricasVentas ObtenerMetricasVentas(DateTime? fechaInicio, DateTime? fechaFin)
        {
            var m = new MetricasVentas();

            List<SQLiteParameter> pars = new List<SQLiteParameter>();
            string whereFechaVentas = "";
            string whereFechaDetalle = "";

            if (fechaInicio.HasValue && fechaFin.HasValue)
            {
                whereFechaVentas = " AND FechaHora BETWEEN @inicio AND @fin";
                whereFechaDetalle = " AND v.FechaHora BETWEEN @inicio AND @fin";
                pars.Add(new SQLiteParameter("@inicio", fechaInicio.Value.Date.ToString("yyyy-MM-dd 00:00:00")));
                pars.Add(new SQLiteParameter("@fin", fechaFin.Value.Date.ToString("yyyy-MM-dd 23:59:59")));
            }

            // 1. Resumen de Ventas Activas
            string sqlActivas = string.Format(@"
                SELECT 
                    COUNT(*) as CantidadVentas,
                    COALESCE(SUM(Total), 0) as TotalVentas,
                    COALESCE(SUM(CASE WHEN MontoEfectivo > 0 THEN MontoEfectivo WHEN MetodoPago = 'Efectivo' THEN Total ELSE 0 END), 0) as TotalEfectivo,
                    COALESCE(SUM(CASE WHEN MontoTarjeta > 0 THEN MontoTarjeta WHEN MetodoPago = 'Tarjeta' THEN Total ELSE 0 END), 0) as TotalTarjeta,
                    COALESCE(SUM(CASE WHEN MontoTransferencia > 0 THEN MontoTransferencia WHEN MetodoPago = 'Transferencia' THEN Total ELSE 0 END), 0) as TotalTransferencia
                FROM Ventas
                WHERE (Estado IS NULL OR Estado != 'Anulada') {0}
            ", whereFechaVentas);

            DataTable dtAct = DatabaseHelper.ExecuteQuery(sqlActivas, pars.ToArray());
            if (dtAct.Rows.Count > 0)
            {
                DataRow r = dtAct.Rows[0];
                m.CantidadVentas = Convert.ToInt32(r["CantidadVentas"]);
                m.TotalVentas = Convert.ToDecimal(r["TotalVentas"]);
                m.TotalEfectivo = Convert.ToDecimal(r["TotalEfectivo"]);
                m.TotalTarjeta = Convert.ToDecimal(r["TotalTarjeta"]);
                m.TotalTransferencia = Convert.ToDecimal(r["TotalTransferencia"]);
            }

            // 2. Costo Total de Ventas Activas
            string sqlCosto = string.Format(@"
                SELECT 
                    COALESCE(SUM(dv.Cantidad * COALESCE(p.PrecioCompra, 0)), 0) as TotalCosto
                FROM Detalle_Venta dv
                INNER JOIN Ventas v ON dv.IdVenta = v.IdVenta
                LEFT JOIN Productos p ON dv.IdProducto = p.IdProducto
                WHERE (v.Estado IS NULL OR v.Estado != 'Anulada') {0}
            ", whereFechaDetalle);

            DataTable dtCosto = DatabaseHelper.ExecuteQuery(sqlCosto, pars.ToArray());
            if (dtCosto.Rows.Count > 0)
            {
                m.TotalCosto = Convert.ToDecimal(dtCosto.Rows[0]["TotalCosto"]);
            }

            // 3. Ventas Anuladas
            string sqlAnuladas = string.Format(@"
                SELECT 
                    COUNT(*) as CantidadAnuladas,
                    COALESCE(SUM(Total), 0) as TotalAnulado
                FROM Ventas
                WHERE Estado = 'Anulada' {0}
            ", whereFechaVentas);

            DataTable dtAnul = DatabaseHelper.ExecuteQuery(sqlAnuladas, pars.ToArray());
            if (dtAnul.Rows.Count > 0)
            {
                m.CantidadAnuladas = Convert.ToInt32(dtAnul.Rows[0]["CantidadAnuladas"]);
                m.TotalAnulado = Convert.ToDecimal(dtAnul.Rows[0]["TotalAnulado"]);
            }

            // Cálculos derivados
            m.GananciaEstimada = m.TotalVentas - m.TotalCosto;
            if (m.TotalVentas > 0)
            {
                m.MargenPorcentaje = Math.Round((m.GananciaEstimada / m.TotalVentas) * 100, 1);
            }
            if (m.CantidadVentas > 0)
            {
                m.TicketPromedio = Math.Round(m.TotalVentas / m.CantidadVentas, 0);
            }

            return m;
        }
    }

    public class MetricasVentas
    {
        public decimal TotalVentas { get; set; }
        public decimal TotalCosto { get; set; }
        public decimal GananciaEstimada { get; set; }
        public decimal MargenPorcentaje { get; set; }
        public int CantidadVentas { get; set; }
        public decimal TicketPromedio { get; set; }
        public decimal TotalEfectivo { get; set; }
        public decimal TotalTarjeta { get; set; }
        public decimal TotalTransferencia { get; set; }
        public int CantidadAnuladas { get; set; }
        public decimal TotalAnulado { get; set; }
    }
}
