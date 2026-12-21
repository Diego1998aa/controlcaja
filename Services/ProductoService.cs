using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using System.Data.SQLite;
using SistemaPOS.Data;
using SistemaPOS.Models;

namespace SistemaPOS.Services
{
    public static class ProductoService
    {
        public static Producto BuscarPorCodigo(string codigo)
        {
            string query = @"SELECT p.*, c.NombreCategoria FROM Productos p
                             LEFT JOIN Categorias c ON p.IdCategoria = c.IdCategoria
                             WHERE p.CodigoBarras = @codigo OR (p.SKU != '' AND p.SKU = @codigo)";
            DataTable dt = DatabaseHelper.ExecuteQuery(query, new[] { new SQLiteParameter("@codigo", codigo) });

            if (dt.Rows.Count > 0)
            {
                return DataRowAProducto(dt.Rows[0], dt);
            }
            return null;
        }

        /// <summary>
        /// Resuelve un código escaneado (normal o etiqueta EAN-13 pesable de balanza Impotec 4613).
        /// Si es pesable, retorna una copia del producto con el precio calculado y el peso/etiqueta en el nombre.
        /// </summary>
        public static Producto ResolverProductoPorCodigo(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return null;
            string cod = codigo.Trim();

            var pesable = Helpers.BarcodeHelper.ParsearEan13Pesable(cod);
            if (pesable != null && pesable.EsPesable)
            {
                string pluSinCeros = pesable.Plu.TrimStart('0');
                Producto baseProd = BuscarPorCodigo(pesable.Plu)
                    ?? (!string.IsNullOrEmpty(pluSinCeros) ? BuscarPorCodigo(pluSinCeros) : null)
                    ?? BuscarPorCodigo(cod);

                if (baseProd != null)
                {
                    decimal precioFinal = string.Equals(pesable.Modo, "Precio", StringComparison.OrdinalIgnoreCase)
                        ? pesable.PrecioClp
                        : Math.Round(baseProd.PrecioVenta * pesable.PesoKg, 0, MidpointRounding.AwayFromZero);

                    string etiqueta = string.Equals(pesable.Modo, "Precio", StringComparison.OrdinalIgnoreCase)
                        ? string.Format("{0} (${1:N0})", baseProd.Nombre, precioFinal)
                        : string.Format("{0} ({1:0.000} kg)", baseProd.Nombre, pesable.PesoKg);

                    return new Producto
                    {
                        IdProducto = baseProd.IdProducto,
                        CodigoBarras = baseProd.CodigoBarras,
                        SKU = baseProd.SKU,
                        Nombre = etiqueta,
                        Descripcion = baseProd.Descripcion,
                        PrecioCompra = baseProd.PrecioCompra,
                        PrecioVenta = precioFinal,
                        StockActual = baseProd.StockActual,
                        StockMinimo = baseProd.StockMinimo,
                        IdCategoria = baseProd.IdCategoria,
                        NombreCategoria = baseProd.NombreCategoria,
                        Estado = baseProd.Estado,
                        FechaVencimiento = baseProd.FechaVencimiento,
                        Lote = baseProd.Lote,
                        DiasAvisoVencimiento = baseProd.DiasAvisoVencimiento
                    };
                }
            }

            return BuscarPorCodigo(cod);
        }

        public static Producto BuscarPorId(int id)
        {
            string query = @"SELECT p.*, c.NombreCategoria FROM Productos p
                             LEFT JOIN Categorias c ON p.IdCategoria = c.IdCategoria
                             WHERE p.IdProducto = @id";
            DataTable dt = DatabaseHelper.ExecuteQuery(query, new[] { new SQLiteParameter("@id", id) });

            if (dt.Rows.Count > 0)
            {
                return DataRowAProducto(dt.Rows[0], dt);
            }
            return null;
        }

        public static List<Producto> Buscar(string criterio, bool soloActivos = true)
        {
            if (string.IsNullOrWhiteSpace(criterio))
                return ObtenerTodos(soloActivos);

            criterio = criterio.Trim();
            List<Producto> lista = new List<Producto>();
            string sql = @"SELECT p.*, c.NombreCategoria FROM Productos p 
                           LEFT JOIN Categorias c ON p.IdCategoria = c.IdCategoria
                           WHERE (p.CodigoBarras = @criterio 
                                  OR p.SKU = @criterio 
                                  OR p.Nombre LIKE @like 
                                  OR p.Descripcion LIKE @like 
                                  OR c.NombreCategoria LIKE @like)";

            if (soloActivos)
                sql += " AND (p.Estado = 'Activo' OR p.Estado IS NULL)";

            sql += " ORDER BY CASE WHEN p.CodigoBarras = @criterio OR p.SKU = @criterio THEN 0 WHEN p.Nombre LIKE @criterio THEN 1 ELSE 2 END, p.Nombre ASC";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[] {
                new SQLiteParameter("@criterio", criterio),
                new SQLiteParameter("@like", "%" + criterio + "%")
            });

            foreach (DataRow row in dt.Rows)
            {
                lista.Add(DataRowAProducto(row, dt));
            }
            return lista;
        }

        public static List<Producto> ObtenerTodos(bool soloActivos = true)
        {
            List<Producto> lista = new List<Producto>();
            string sql = "SELECT p.*, c.NombreCategoria FROM Productos p LEFT JOIN Categorias c ON p.IdCategoria = c.IdCategoria";

            if (soloActivos)
                sql += " WHERE (p.Estado = 'Activo' OR p.Estado IS NULL)";

            sql += " ORDER BY p.Nombre ASC";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql);
            foreach (DataRow row in dt.Rows)
            {
                lista.Add(DataRowAProducto(row, dt));
            }
            return lista;
        }

        private static Producto DataRowAProducto(DataRow row, DataTable dt)
        {
            DateTime? fechaVenc = null;
            if (dt.Columns.Contains("FechaVencimiento") && row["FechaVencimiento"] != DBNull.Value)
            {
                string sFecha = row["FechaVencimiento"].ToString();
                DateTime dtParsed;
                if (!string.IsNullOrWhiteSpace(sFecha) && DateTime.TryParse(sFecha, out dtParsed))
                    fechaVenc = dtParsed;
            }

            string lote = dt.Columns.Contains("Lote") && row["Lote"] != DBNull.Value ? row["Lote"].ToString() : "";
            int diasAviso = 15;
            if (dt.Columns.Contains("DiasAvisoVencimiento") && row["DiasAvisoVencimiento"] != DBNull.Value)
            {
                int da;
                if (int.TryParse(row["DiasAvisoVencimiento"].ToString(), out da)) diasAviso = da;
            }

            return new Producto
            {
                IdProducto = Convert.ToInt32(row["IdProducto"]),
                CodigoBarras = row["CodigoBarras"] != DBNull.Value ? row["CodigoBarras"].ToString() : "",
                SKU = row["SKU"] != DBNull.Value ? row["SKU"].ToString() : "",
                Nombre = row["Nombre"].ToString(),
                Descripcion = row["Descripcion"] != DBNull.Value ? row["Descripcion"].ToString() : "",
                PrecioCompra = Convert.ToDecimal(row["PrecioCompra"]),
                PrecioVenta = Convert.ToDecimal(row["PrecioVenta"]),
                StockActual = Convert.ToInt32(row["StockActual"]),
                StockMinimo = Convert.ToInt32(row["StockMinimo"]),
                IdCategoria = row["IdCategoria"] != DBNull.Value ? Convert.ToInt32(row["IdCategoria"]) : 0,
                NombreCategoria = row["NombreCategoria"] != DBNull.Value ? row["NombreCategoria"].ToString() : "",
                Estado = dt.Columns.Contains("Estado") && row["Estado"] != DBNull.Value ? row["Estado"].ToString() : "Activo",
                FechaVencimiento = fechaVenc,
                Lote = lote,
                DiasAvisoVencimiento = diasAviso
            };
        }

        public static List<Producto> ObtenerConBajoStock()
        {
            var todos = ObtenerTodos(true);
            return todos.Where(p => p.TieneBajoStock() || p.SinStock()).ToList();
        }

        public static List<Categoria> ObtenerCategorias()
        {
            List<Categoria> lista = new List<Categoria>();
            DataTable dt = DatabaseHelper.ExecuteQuery("SELECT * FROM Categorias ORDER BY NombreCategoria");
            foreach (DataRow row in dt.Rows)
            {
                lista.Add(new Categoria
                {
                    IdCategoria = Convert.ToInt32(row["IdCategoria"]),
                    NombreCategoria = row["NombreCategoria"].ToString()
                });
            }
            return lista;
        }

        public static int CrearCategoria(string nombreCategoria)
        {
            if (!SesionActual.TienePermiso(Permiso.EditarProductos))
                throw new UnauthorizedAccessException("No tiene permisos para crear categorías");

            string nombre = (nombreCategoria ?? "").Trim();
            if (string.IsNullOrWhiteSpace(nombre))
                throw new InvalidOperationException("El nombre de la categoría no puede estar vacío.");

            DatabaseHelper.ExecuteNonQuery(
                "INSERT OR IGNORE INTO Categorias (NombreCategoria) VALUES (@nombre)",
                new SQLiteParameter[] { new SQLiteParameter("@nombre", nombre) }
            );

            object idObj = DatabaseHelper.ExecuteScalar(
                "SELECT IdCategoria FROM Categorias WHERE LOWER(NombreCategoria) = LOWER(@nombre) LIMIT 1",
                new SQLiteParameter[] { new SQLiteParameter("@nombre", nombre) }
            );
            return idObj != null ? Convert.ToInt32(idObj) : 0;
        }

        public static bool CrearProducto(Producto p)
        {
            if (!SesionActual.TienePermiso(Permiso.EditarProductos))
                throw new UnauthorizedAccessException("No tiene permisos para crear productos");

            if (ExisteCodigoBarras(p.CodigoBarras))
                throw new InvalidOperationException(string.Format("El código de barras '{0}' ya existe", p.CodigoBarras));

            if (!string.IsNullOrEmpty(p.SKU) && ExisteSKU(p.SKU))
                throw new InvalidOperationException(string.Format("El SKU '{0}' ya existe", p.SKU));

            try
            {
                string sql = @"INSERT INTO Productos (CodigoBarras, SKU, Nombre, Descripcion, PrecioCompra, PrecioVenta, StockActual, StockMinimo, IdCategoria, FechaVencimiento, Lote, DiasAvisoVencimiento)
                               VALUES (@cod, @sku, @nom, @desc, @pcompra, @pventa, @stock, @min, @cat, @venc, @lote, @aviso)";
                DatabaseHelper.ExecuteNonQuery(sql, new[] {
                    new SQLiteParameter("@cod", p.CodigoBarras),
                    new SQLiteParameter("@sku", p.SKU ?? ""),
                    new SQLiteParameter("@nom", p.Nombre),
                    new SQLiteParameter("@desc", p.Descripcion ?? ""),
                    new SQLiteParameter("@pcompra", p.PrecioCompra),
                    new SQLiteParameter("@pventa", p.PrecioVenta),
                    new SQLiteParameter("@stock", p.StockActual),
                    new SQLiteParameter("@min", p.StockMinimo),
                    new SQLiteParameter("@cat", p.IdCategoria),
                    new SQLiteParameter("@venc", p.FechaVencimiento.HasValue ? (object)p.FechaVencimiento.Value.ToString("yyyy-MM-dd") : DBNull.Value),
                    new SQLiteParameter("@lote", string.IsNullOrWhiteSpace(p.Lote) ? (object)DBNull.Value : p.Lote.Trim()),
                    new SQLiteParameter("@aviso", p.DiasAvisoVencimiento > 0 ? p.DiasAvisoVencimiento : 15)
                });
                return true;
            }
            catch { return false; }
        }

        public static bool ActualizarProducto(Producto p)
        {
            if (!SesionActual.TienePermiso(Permiso.EditarProductos))
                throw new UnauthorizedAccessException("No tiene permisos para editar productos");

            if (ExisteCodigoBarras(p.CodigoBarras, p.IdProducto))
                throw new InvalidOperationException(string.Format("El código de barras '{0}' ya existe en otro producto", p.CodigoBarras));

            if (!string.IsNullOrEmpty(p.SKU) && ExisteSKU(p.SKU, p.IdProducto))
                throw new InvalidOperationException(string.Format("El SKU '{0}' ya existe en otro producto", p.SKU));

            try
            {
                string sql = @"UPDATE Productos SET CodigoBarras=@cod, SKU=@sku, Nombre=@nom, Descripcion=@desc,
                               PrecioCompra=@pcompra, PrecioVenta=@pventa, StockActual=@stock, StockMinimo=@min, IdCategoria=@cat,
                               FechaVencimiento=@venc, Lote=@lote, DiasAvisoVencimiento=@aviso
                               WHERE IdProducto=@id";
                DatabaseHelper.ExecuteNonQuery(sql, new[] {
                    new SQLiteParameter("@cod", p.CodigoBarras),
                    new SQLiteParameter("@sku", p.SKU ?? ""),
                    new SQLiteParameter("@nom", p.Nombre),
                    new SQLiteParameter("@desc", p.Descripcion ?? ""),
                    new SQLiteParameter("@pcompra", p.PrecioCompra),
                    new SQLiteParameter("@pventa", p.PrecioVenta),
                    new SQLiteParameter("@stock", p.StockActual),
                    new SQLiteParameter("@min", p.StockMinimo),
                    new SQLiteParameter("@cat", p.IdCategoria),
                    new SQLiteParameter("@venc", p.FechaVencimiento.HasValue ? (object)p.FechaVencimiento.Value.ToString("yyyy-MM-dd") : DBNull.Value),
                    new SQLiteParameter("@lote", string.IsNullOrWhiteSpace(p.Lote) ? (object)DBNull.Value : p.Lote.Trim()),
                    new SQLiteParameter("@aviso", p.DiasAvisoVencimiento > 0 ? p.DiasAvisoVencimiento : 15),
                    new SQLiteParameter("@id", p.IdProducto)
                });
                return true;
            }
            catch { return false; }
        }

        public static List<Producto> ObtenerProductosVencidos()
        {
            var todos = ObtenerTodos(true);
            return todos.Where(p => p.EstaVencido()).OrderBy(p => p.FechaVencimiento).ToList();
        }

        public static List<Producto> ObtenerProductosProximosAVencer(int dias = 15)
        {
            var todos = ObtenerTodos(true);
            return todos.Where(p => p.ProximoAVencer(dias)).OrderBy(p => p.FechaVencimiento).ToList();
        }

        public static void ContarAlertasVencimiento(out int vencidos, out int porVencer, int dias = 15)
        {
            var todos = ObtenerTodos(true);
            vencidos = todos.Count(p => p.EstaVencido());
            porVencer = todos.Count(p => p.ProximoAVencer(dias));
        }

        public static void ContarAlertasVencimiento(out int vencidos, out int urgentes, out int preventivos, int diasUrgente, int diasPreventivo)
        {
            var todos = ObtenerTodos(true);
            vencidos = todos.Count(p => p.EstaVencido());
            urgentes = todos.Count(p => p.ProximoAVencer(diasUrgente));
            preventivos = todos.Count(p => p.ProximoAVencer(diasPreventivo) && !p.ProximoAVencer(diasUrgente));
        }

        public static bool DesactivarProducto(int id)
        {
            if (!SesionActual.TienePermiso(Permiso.EditarProductos))
                throw new UnauthorizedAccessException("No tiene permisos para eliminar productos");

            try
            {
                DatabaseHelper.ExecuteNonQuery("UPDATE Productos SET Estado = 'Inactivo' WHERE IdProducto = @id",
                    new[] { new SQLiteParameter("@id", id) });
                return true;
            }
            catch { return false; }
        }

        /// <summary>
        /// Registra un movimiento de inventario manualmente (útil al crear productos con stock inicial
        /// o cuando se detecta un cambio de stock al editar).
        /// </summary>
        public static void RegistrarMovimientoInventario(int idProducto, string tipo, int cantidad,
            int stockAnterior, int stockNuevo, string motivo)
        {
            try
            {
                string sql = @"INSERT INTO Movimientos_Inventario
                               (IdProducto, TipoMovimiento, Cantidad, StockAnterior, StockNuevo, Motivo, IdUsuario, FechaHora)
                               VALUES (@id, @tipo, @cant, @ant, @nue, @mot, @user, datetime('now', 'localtime'))";
                DatabaseHelper.ExecuteNonQuery(sql, new[] {
                    new SQLiteParameter("@id", idProducto),
                    new SQLiteParameter("@tipo", tipo),
                    new SQLiteParameter("@cant", cantidad),
                    new SQLiteParameter("@ant", stockAnterior),
                    new SQLiteParameter("@nue", stockNuevo),
                    new SQLiteParameter("@mot", motivo),
                    new SQLiteParameter("@user", SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.IdUsuario : 1)
                });
            }
            catch { /* no detener el flujo principal por un error de auditoría */ }
        }

        /// <summary>
        /// Obtiene el historial de movimientos de inventario de un producto, ordenado del más reciente al más antiguo.
        /// </summary>
        public static List<MovimientoInventario> ObtenerHistorialMovimientos(int idProducto)
        {
            string sql = @"SELECT m.*, u.NombreCompleto AS NombreUsuario, p.Nombre AS NombreProducto
                           FROM Movimientos_Inventario m
                           LEFT JOIN Usuarios u ON m.IdUsuario = u.IdUsuario
                           LEFT JOIN Productos p ON m.IdProducto = p.IdProducto
                           WHERE m.IdProducto = @id
                           ORDER BY m.FechaHora DESC";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[] { new SQLiteParameter("@id", idProducto) });
            var lista = new List<MovimientoInventario>();
            foreach (DataRow row in dt.Rows)
            {
                lista.Add(new MovimientoInventario
                {
                    IdMovimiento = Convert.ToInt32(row["IdMovimiento"]),
                    IdProducto = Convert.ToInt32(row["IdProducto"]),
                    NombreProducto = row["NombreProducto"] != DBNull.Value ? row["NombreProducto"].ToString() : "",
                    TipoMovimiento = row["TipoMovimiento"].ToString(),
                    Cantidad = Convert.ToInt32(row["Cantidad"]),
                    StockAnterior = Convert.ToInt32(row["StockAnterior"]),
                    StockNuevo = Convert.ToInt32(row["StockNuevo"]),
                    Motivo = row["Motivo"] != DBNull.Value ? row["Motivo"].ToString() : "",
                    NombreUsuario = row["NombreUsuario"] != DBNull.Value ? row["NombreUsuario"].ToString() : "—",
                    FechaHora = Convert.ToDateTime(row["FechaHora"])
                });
            }
            return lista;
        }

        private static bool ExisteCodigoBarras(string codigo, int? idProductoExcluir = null)
        {
            string sql = "SELECT COUNT(*) FROM Productos WHERE CodigoBarras = @codigo";
            var parameters = new List<SQLiteParameter> { new SQLiteParameter("@codigo", codigo) };

            if (idProductoExcluir.HasValue)
            {
                sql += " AND IdProducto != @id";
                parameters.Add(new SQLiteParameter("@id", idProductoExcluir.Value));
            }

            var result = DatabaseHelper.ExecuteScalar(sql, parameters.ToArray());
            return Convert.ToInt32(result) > 0;
        }

        private static bool ExisteSKU(string sku, int? idProductoExcluir = null)
        {
            string sql = "SELECT COUNT(*) FROM Productos WHERE SKU = @sku AND SKU != ''";
            var parameters = new List<SQLiteParameter> { new SQLiteParameter("@sku", sku) };

            if (idProductoExcluir.HasValue)
            {
                sql += " AND IdProducto != @id";
                parameters.Add(new SQLiteParameter("@id", idProductoExcluir.Value));
            }

            var result = DatabaseHelper.ExecuteScalar(sql, parameters.ToArray());
            return Convert.ToInt32(result) > 0;
        }
    }
}
