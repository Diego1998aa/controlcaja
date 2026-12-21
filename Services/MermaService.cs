using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using SistemaPOS.Data;
using SistemaPOS.Models;

namespace SistemaPOS.Services
{
    public static class MermaService
    {
        public static readonly string[] MotivosDisponibles = new[]
        {
            "Vencimiento",
            "Daño/Rotura",
            "Robo/Faltante",
            "Consumo interno",
            "Error de pesaje",
            "Otro"
        };

        public static void RegistrarMerma(int productoId, int cantidad, string motivo, string observacion, int usuarioId)
        {
            if (cantidad <= 0)
                throw new ArgumentException("La cantidad de merma debe ser mayor a cero.");

            if (string.IsNullOrWhiteSpace(motivo))
                motivo = "Otro";

            decimal costoUnitario = 0;
            decimal costoTotal = 0;
            string nombreProd = "";
            int stockAnterior = 0;
            int stockNuevo = 0;

            lock (DatabaseHelper.WriteLock)
            {
                using (var conn = DatabaseHelper.GetOpenConnection())
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        using (var cmdGet = new SQLiteCommand("SELECT Nombre, PrecioCompra, StockActual FROM Productos WHERE IdProducto = @id", conn, trans))
                        {
                            cmdGet.Parameters.AddWithValue("@id", productoId);
                            using (var reader = cmdGet.ExecuteReader())
                            {
                                if (!reader.Read())
                                    throw new InvalidOperationException("El producto no existe.");

                                nombreProd = reader["Nombre"] != DBNull.Value ? reader["Nombre"].ToString() : "";
                                costoUnitario = reader["PrecioCompra"] != DBNull.Value ? Convert.ToDecimal(reader["PrecioCompra"]) : 0m;
                                stockAnterior = reader["StockActual"] != DBNull.Value ? Convert.ToInt32(reader["StockActual"]) : 0;
                            }
                        }

                        if (stockAnterior < cantidad)
                            throw new InvalidOperationException(string.Format("Stock insuficiente para registrar merma (Disponible: {0}).", stockAnterior));

                        stockNuevo = stockAnterior - cantidad;
                        costoTotal = Math.Round(costoUnitario * cantidad, 2);

                        using (var cmdUpd = new SQLiteCommand("UPDATE Productos SET StockActual = @stock WHERE IdProducto = @id", conn, trans))
                        {
                            cmdUpd.Parameters.AddWithValue("@stock", stockNuevo);
                            cmdUpd.Parameters.AddWithValue("@id", productoId);
                            cmdUpd.ExecuteNonQuery();
                        }

                        using (var cmdMerma = new SQLiteCommand(@"
                            INSERT INTO Mermas (ProductoId, Cantidad, CostoUnitario, CostoTotalPerdido, Motivo, Observacion, UsuarioId, Fecha)
                            VALUES (@prodId, @cant, @costoUnit, @costoTot, @motivo, @obs, @userId, datetime('now', 'localtime'))", conn, trans))
                        {
                            cmdMerma.Parameters.AddWithValue("@prodId", productoId);
                            cmdMerma.Parameters.AddWithValue("@cant", cantidad);
                            cmdMerma.Parameters.AddWithValue("@costoUnit", costoUnitario);
                            cmdMerma.Parameters.AddWithValue("@costoTot", costoTotal);
                            cmdMerma.Parameters.AddWithValue("@motivo", motivo.Trim());
                            cmdMerma.Parameters.AddWithValue("@obs", string.IsNullOrWhiteSpace(observacion) ? (object)DBNull.Value : observacion.Trim());
                            cmdMerma.Parameters.AddWithValue("@userId", usuarioId > 0 ? usuarioId : 1);
                            cmdMerma.ExecuteNonQuery();
                        }

                        using (var cmdMov = new SQLiteCommand(@"
                            INSERT INTO Movimientos_Inventario (IdProducto, TipoMovimiento, Cantidad, StockAnterior, StockNuevo, Motivo, IdUsuario, FechaHora)
                            VALUES (@id, 'Merma', @cant, @ant, @nue, @mot, @user, datetime('now', 'localtime'))", conn, trans))
                        {
                            cmdMov.Parameters.AddWithValue("@id", productoId);
                            cmdMov.Parameters.AddWithValue("@cant", cantidad);
                            cmdMov.Parameters.AddWithValue("@ant", stockAnterior);
                            cmdMov.Parameters.AddWithValue("@nue", stockNuevo);
                            cmdMov.Parameters.AddWithValue("@mot", string.Format("Merma ({0}): {1}", motivo, observacion ?? "").Trim());
                            cmdMov.Parameters.AddWithValue("@user", usuarioId > 0 ? usuarioId : 1);
                            cmdMov.ExecuteNonQuery();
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

            AuditoriaService.Registrar("Registro de Merma", "Inventario",
                string.Format("Producto #{0} ({1}) | Cant: {2} | Motivo: {3} | Pérdida: {4:C0} | Stock: {5} -> {6}",
                    productoId, nombreProd, cantidad, motivo, costoTotal, stockAnterior, stockNuevo));
        }

        public static DataTable ObtenerMermas(DateTime? inicio = null, DateTime? fin = null, string motivo = null, string filtroProducto = null)
        {
            string sql = @"
                SELECT
                    m.IdMerma AS 'ID',
                    STRFTIME('%d/%m/%Y %H:%M', m.Fecha) AS 'Fecha',
                    p.Nombre AS 'Producto',
                    p.CodigoBarras AS 'Código',
                    m.Cantidad AS 'Cantidad',
                    m.CostoUnitario AS 'Costo Unit.',
                    m.CostoTotalPerdido AS 'Pérdida Total',
                    m.Motivo AS 'Motivo',
                    COALESCE(m.Observacion, '') AS 'Observación',
                    COALESCE(NULLIF(u.NombreCompleto, ''), u.NombreUsuario, 'Sistema') AS 'Usuario'
                FROM Mermas m
                JOIN Productos p ON m.ProductoId = p.IdProducto
                LEFT JOIN Usuarios u ON m.UsuarioId = u.IdUsuario
            ";

            var conds = new List<string>();
            var prms = new List<SQLiteParameter>();

            if (inicio.HasValue && fin.HasValue)
            {
                conds.Add("m.Fecha BETWEEN @inicio AND @fin");
                prms.Add(new SQLiteParameter("@inicio", inicio.Value.Date.ToString("yyyy-MM-dd 00:00:00")));
                prms.Add(new SQLiteParameter("@fin", fin.Value.Date.ToString("yyyy-MM-dd 23:59:59")));
            }

            if (!string.IsNullOrWhiteSpace(motivo) && motivo != "Todos")
            {
                conds.Add("m.Motivo = @motivo");
                prms.Add(new SQLiteParameter("@motivo", motivo));
            }

            if (!string.IsNullOrWhiteSpace(filtroProducto))
            {
                conds.Add("(p.Nombre LIKE @f OR p.CodigoBarras LIKE @f OR m.Observacion LIKE @f)");
                prms.Add(new SQLiteParameter("@f", "%" + filtroProducto.Trim() + "%"));
            }

            if (conds.Count > 0)
                sql += " WHERE " + string.Join(" AND ", conds);

            sql += " ORDER BY m.IdMerma DESC";

            return DatabaseHelper.ExecuteQuery(sql, prms.ToArray());
        }

        public static void ObtenerResumenMermas(DateTime inicio, DateTime fin, out int cantidadRegistros, out int unidadesPerdidas, out decimal costoTotalPerdido)
        {
            string sql = @"
                SELECT
                    COUNT(*) AS Registros,
                    COALESCE(SUM(Cantidad), 0) AS Unidades,
                    COALESCE(SUM(CostoTotalPerdido), 0) AS CostoTotal
                FROM Mermas
                WHERE Fecha BETWEEN @inicio AND @fin
            ";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.Date.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.Date.ToString("yyyy-MM-dd 23:59:59"))
            });

            if (dt.Rows.Count > 0)
            {
                DataRow r = dt.Rows[0];
                cantidadRegistros = r["Registros"] != DBNull.Value ? Convert.ToInt32(r["Registros"]) : 0;
                unidadesPerdidas = r["Unidades"] != DBNull.Value ? Convert.ToInt32(r["Unidades"]) : 0;
                costoTotalPerdido = r["CostoTotal"] != DBNull.Value ? Convert.ToDecimal(r["CostoTotal"]) : 0m;
            }
            else
            {
                cantidadRegistros = 0;
                unidadesPerdidas = 0;
                costoTotalPerdido = 0m;
            }
        }
    }
}
