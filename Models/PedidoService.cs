using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using SistemaPOS.Data;
using SistemaPOS.Models;

namespace SistemaPOS.Services
{
    public static class PedidoService
    {
        /// <summary>
        /// Crea un nuevo pedido en estado PENDIENTE.
        /// </summary>
        public static int CrearPedido(int idVendedor, List<ItemVenta> items, int? idCliente = null, string nota = null, string puesto = null)
        {
            int idPedido = 0;
            decimal total = 0;
            int cantItems = 0;
            foreach (var item in items)
            {
                total += item.Subtotal;
                cantItems += item.Cantidad;
            }

            lock (DatabaseHelper.WriteLock)
            {
                using (var conn = DatabaseHelper.GetOpenConnection())
                {
                    using (var trans = conn.BeginTransaction())
                    {
                    try
                    {
                        // 1. Insertar Cabecera del Pedido
                        string sqlPedido = @"INSERT INTO Pedidos (IdUsuarioVendedor, IdCliente, Total, Estado, Fecha, Nota, Puesto, CantidadItems) 
                                           VALUES (@vendedor, @cliente, @total, 'PENDIENTE', datetime('now', 'localtime'), @nota, @puesto, @cantItems);
                                           SELECT last_insert_rowid();";
                        
                        using (var cmd = new SQLiteCommand(sqlPedido, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@vendedor", idVendedor);
                            cmd.Parameters.AddWithValue("@cliente", idCliente ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("@total", total);
                            cmd.Parameters.AddWithValue("@nota", string.IsNullOrWhiteSpace(nota) ? (object)DBNull.Value : nota.Trim());
                            cmd.Parameters.AddWithValue("@puesto", string.IsNullOrWhiteSpace(puesto) ? (object)DBNull.Value : puesto.Trim());
                            cmd.Parameters.AddWithValue("@cantItems", cantItems);
                            idPedido = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // 2. Insertar Detalles
                        string sqlDetalle = @"INSERT INTO Detalle_Pedido (IdPedido, IdProducto, Cantidad, PrecioUnitario, Subtotal) 
                                            VALUES (@idPedido, @idProd, @cant, @precio, @subtotal)";

                        foreach (var item in items)
                        {
                            using (var cmd = new SQLiteCommand(sqlDetalle, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@idPedido", idPedido);
                                cmd.Parameters.AddWithValue("@idProd", item.Producto.IdProducto);
                                cmd.Parameters.AddWithValue("@cant", item.Cantidad);
                                cmd.Parameters.AddWithValue("@precio", item.Producto.PrecioVenta);
                                cmd.Parameters.AddWithValue("@subtotal", item.Subtotal);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        trans.Commit();
                    }
                    catch
                    {
                        trans.Rollback();
                        throw;
                    }
                }
            }
            }
            return idPedido;
        }

        /// <summary>
        /// Obtiene todos los pedidos en cola (PENDIENTE o EN_COBRO) con vista previa de productos.
        /// </summary>
        public static List<Pedido> ObtenerPendientes()
        {
            var lista = new List<Pedido>();
            string sql = @"SELECT p.*,
                                  COALESCE(NULLIF(u.NombreCompleto, ''), u.NombreUsuario) as NombreVendedorFinal,
                                  COALESCE(NULLIF(p.CantidadItems, 0), (SELECT COALESCE(SUM(dp2.Cantidad), 0) FROM Detalle_Pedido dp2 WHERE dp2.IdPedido = p.IdPedido)) as CantItemsCalc,
                                  (SELECT GROUP_CONCAT(pr.Nombre || ' x' || dp.Cantidad, ', ')
                                   FROM Detalle_Pedido dp
                                   JOIN Productos pr ON dp.IdProducto = pr.IdProducto
                                   WHERE dp.IdPedido = p.IdPedido) as ResumenProds
                           FROM Pedidos p
                           LEFT JOIN Usuarios u ON p.IdUsuarioVendedor = u.IdUsuario
                           WHERE p.Estado IN ('PENDIENTE', 'EN_COBRO')
                           ORDER BY p.Fecha ASC";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql);
            foreach (DataRow row in dt.Rows)
            {
                lista.Add(new Pedido
                {
                    IdPedido = Convert.ToInt32(row["IdPedido"]),
                    IdUsuarioVendedor = Convert.ToInt32(row["IdUsuarioVendedor"]),
                    IdCliente = row["IdCliente"] != DBNull.Value ? Convert.ToInt32(row["IdCliente"]) : (int?)null,
                    Fecha = Convert.ToDateTime(row["Fecha"]),
                    Total = Convert.ToDecimal(row["Total"]),
                    Estado = row["Estado"].ToString(),
                    NombreVendedor = row["NombreVendedorFinal"] != DBNull.Value ? row["NombreVendedorFinal"].ToString() : "Vendedor",
                    Nota = row.Table.Columns.Contains("Nota") && row["Nota"] != DBNull.Value ? row["Nota"].ToString() : "",
                    Puesto = row.Table.Columns.Contains("Puesto") && row["Puesto"] != DBNull.Value ? row["Puesto"].ToString() : "Caja",
                    CantidadItems = row["CantItemsCalc"] != DBNull.Value ? Convert.ToInt32(row["CantItemsCalc"]) : 0,
                    ResumenProductos = row["ResumenProds"] != DBNull.Value ? row["ResumenProds"].ToString() : ""
                });
            }
            return lista;
        }

        /// <summary>
        /// Toma un pedido PENDIENTE y lo marca EN_COBRO atómicamente para evitar cobros duplicados.
        /// </summary>
        public static bool TomarPedidoParaCobro(int idPedido)
        {
            string sql = "UPDATE Pedidos SET Estado = 'EN_COBRO' WHERE IdPedido = @id AND Estado = 'PENDIENTE'";
            return DatabaseHelper.ExecuteNonQuery(sql, new[] { new SQLiteParameter("@id", idPedido) }) > 0;
        }

        /// <summary>
        /// Libera un pedido EN_COBRO devolviéndolo a PENDIENTE si la cajera cancela el cobro.
        /// </summary>
        public static bool LiberarPedidoEnCobro(int idPedido)
        {
            string sql = "UPDATE Pedidos SET Estado = 'PENDIENTE' WHERE IdPedido = @id AND Estado = 'EN_COBRO'";
            return DatabaseHelper.ExecuteNonQuery(sql, new[] { new SQLiteParameter("@id", idPedido) }) > 0;
        }

        /// <summary>
        /// Obtiene un pedido específico con sus detalles.
        /// </summary>
        public static Pedido ObtenerPedidoPorId(int idPedido)
        {
            Pedido pedido = null;
            string sql = "SELECT * FROM Pedidos WHERE IdPedido = @id";
            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[] { new SQLiteParameter("@id", idPedido) });

            if (dt.Rows.Count > 0)
            {
                DataRow row = dt.Rows[0];
                pedido = new Pedido
                {
                    IdPedido = Convert.ToInt32(row["IdPedido"]),
                    IdUsuarioVendedor = Convert.ToInt32(row["IdUsuarioVendedor"]),
                    IdCliente = row["IdCliente"] != DBNull.Value ? Convert.ToInt32(row["IdCliente"]) : (int?)null,
                    Fecha = Convert.ToDateTime(row["Fecha"]),
                    Total = Convert.ToDecimal(row["Total"]),
                    Estado = row["Estado"].ToString(),
                    Nota = row.Table.Columns.Contains("Nota") && row["Nota"] != DBNull.Value ? row["Nota"].ToString() : ""
                };

                // Cargar detalles
                string sqlDet = @"SELECT dp.*, p.Nombre, p.CodigoBarras, p.SKU, p.StockActual 
                                  FROM Detalle_Pedido dp 
                                  JOIN Productos p ON dp.IdProducto = p.IdProducto 
                                  WHERE dp.IdPedido = @id";
                
                DataTable dtDet = DatabaseHelper.ExecuteQuery(sqlDet, new[] { new SQLiteParameter("@id", idPedido) });
                foreach (DataRow r in dtDet.Rows)
                {
                    pedido.Detalles.Add(new DetallePedido
                    {
                        IdDetallePedido = Convert.ToInt32(r["IdDetallePedido"]),
                        IdPedido = Convert.ToInt32(r["IdPedido"]),
                        IdProducto = Convert.ToInt32(r["IdProducto"]),
                        Cantidad = Convert.ToInt32(r["Cantidad"]),
                        PrecioUnitario = Convert.ToDecimal(r["PrecioUnitario"]),
                        Subtotal = Convert.ToDecimal(r["Subtotal"]),
                        Producto = new Producto 
                        { 
                            IdProducto = Convert.ToInt32(r["IdProducto"]),
                            Nombre = r["Nombre"].ToString(),
                            CodigoBarras = r["CodigoBarras"] != DBNull.Value ? r["CodigoBarras"].ToString() : "",
                            SKU = r["SKU"] != DBNull.Value ? r["SKU"].ToString() : "",
                            StockActual = r["StockActual"] != DBNull.Value ? Convert.ToInt32(r["StockActual"]) : 0,
                            PrecioVenta = Convert.ToDecimal(r["PrecioUnitario"]) // Precio al momento del pedido
                        }
                    });
                }
            }
            return pedido;
        }

        /// <summary>
        /// Cambia el estado de un pedido a CANCELADO (solo si está PENDIENTE).
        /// </summary>
        public static bool CancelarPedido(int idPedido)
        {
            string sql = "UPDATE Pedidos SET Estado = 'CANCELADO' WHERE IdPedido = @id AND Estado IN ('PENDIENTE', 'EN_COBRO')";
            return DatabaseHelper.ExecuteNonQuery(sql, new[] { new SQLiteParameter("@id", idPedido) }) > 0;
        }

        /// <summary>
        /// Actualiza el estado de un pedido (ej. a PAGADO).
        /// </summary>
        public static bool ActualizarEstado(int idPedido, string nuevoEstado)
        {
            string sql = "UPDATE Pedidos SET Estado = @estado WHERE IdPedido = @id";
            return DatabaseHelper.ExecuteNonQuery(sql, new[] {
                new SQLiteParameter("@estado", nuevoEstado),
                new SQLiteParameter("@id", idPedido)
            }) > 0;
        }

        /// <summary>
        /// Obtiene todos los pedidos de un vendedor específico (hoy).
        /// </summary>
        public static List<Pedido> ObtenerPedidosPorVendedor(int idVendedor)
        {
            var lista = new List<Pedido>();
            string sql = @"SELECT p.*, u.NombreUsuario
                           FROM Pedidos p
                           LEFT JOIN Usuarios u ON p.IdUsuarioVendedor = u.IdUsuario
                           WHERE p.IdUsuarioVendedor = @idVendedor
                             AND DATE(p.Fecha) = DATE('now', 'localtime')
                           ORDER BY p.Fecha DESC";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[] { new SQLiteParameter("@idVendedor", idVendedor) });
            foreach (DataRow row in dt.Rows)
            {
                lista.Add(new Pedido
                {
                    IdPedido = Convert.ToInt32(row["IdPedido"]),
                    IdUsuarioVendedor = Convert.ToInt32(row["IdUsuarioVendedor"]),
                    IdCliente = row["IdCliente"] != DBNull.Value ? Convert.ToInt32(row["IdCliente"]) : (int?)null,
                    Fecha = Convert.ToDateTime(row["Fecha"]),
                    Total = Convert.ToDecimal(row["Total"]),
                    Estado = row["Estado"].ToString(),
                    NombreVendedor = row["NombreUsuario"].ToString()
                });
            }
            return lista;
        }

        /// <summary>
        /// Obtiene estadísticas del vendedor para el día actual.
        /// </summary>
        public static void ObtenerEstadisticasVendedor(int idVendedor, out int totalPedidos, out int pendientes, out decimal totalVendido)
        {
            string sql = @"SELECT
                             COALESCE(COUNT(*), 0) as Total,
                             COALESCE(SUM(CASE WHEN Estado = 'PENDIENTE' THEN 1 ELSE 0 END), 0) as Pendientes,
                             COALESCE(SUM(CASE WHEN Estado = 'PAGADO' THEN Total ELSE 0 END), 0) as TotalVendido
                           FROM Pedidos
                           WHERE IdUsuarioVendedor = @idVendedor
                             AND DATE(Fecha) = DATE('now', 'localtime')";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[] { new SQLiteParameter("@idVendedor", idVendedor) });
            if (dt.Rows.Count > 0)
            {
                DataRow row = dt.Rows[0];
                totalPedidos = row["Total"] != DBNull.Value ? Convert.ToInt32(row["Total"]) : 0;
                pendientes = row["Pendientes"] != DBNull.Value ? Convert.ToInt32(row["Pendientes"]) : 0;
                totalVendido = row["TotalVendido"] != DBNull.Value ? Convert.ToDecimal(row["TotalVendido"]) : 0;
            }
            else
            {
                totalPedidos = 0;
                pendientes = 0;
                totalVendido = 0;
            }
        }
    }
}