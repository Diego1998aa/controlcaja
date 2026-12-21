using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using SistemaPOS.Data;

namespace SistemaPOS.Services
{
    public static class KpiService
    {
        public static void ObtenerDescuadreCaja(DateTime inicio, DateTime fin, out int turnosCerrados, out decimal descuadreAcumulado, out decimal ultimoDescuadre)
        {
            string sql = @"
                SELECT
                    COUNT(*) AS Turnos,
                    COALESCE(SUM(Diferencia), 0) AS Acumulado
                FROM Turnos_Caja
                WHERE Estado = 'CERRADO'
                  AND FechaCierre BETWEEN @inicio AND @fin
            ";
            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.Date.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.Date.ToString("yyyy-MM-dd 23:59:59"))
            });

            turnosCerrados = dt.Rows.Count > 0 && dt.Rows[0]["Turnos"] != DBNull.Value ? Convert.ToInt32(dt.Rows[0]["Turnos"]) : 0;
            descuadreAcumulado = dt.Rows.Count > 0 && dt.Rows[0]["Acumulado"] != DBNull.Value ? Convert.ToDecimal(dt.Rows[0]["Acumulado"]) : 0m;

            object ult = DatabaseHelper.ExecuteScalar("SELECT Diferencia FROM Turnos_Caja WHERE Estado = 'CERRADO' ORDER BY IdTurno DESC LIMIT 1");
            ultimoDescuadre = ult != null && ult != DBNull.Value ? Convert.ToDecimal(ult) : 0m;
        }

        public static DataTable ObtenerTopMasVendidos(DateTime inicio, DateTime fin, int top = 10)
        {
            string sql = @"
                SELECT
                    p.Nombre AS 'Producto',
                    SUM(dv.Cantidad) AS 'Unidades',
                    SUM(dv.Subtotal) AS 'Total Vendido'
                FROM Detalle_Venta dv
                JOIN Ventas v ON dv.IdVenta = v.IdVenta
                JOIN Productos p ON dv.IdProducto = p.IdProducto
                WHERE (v.Estado IS NULL OR v.Estado != 'Anulada')
                  AND v.FechaHora BETWEEN @inicio AND @fin
                GROUP BY p.IdProducto, p.Nombre
                ORDER BY SUM(dv.Subtotal) DESC
                LIMIT @top
            ";
            return DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.Date.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.Date.ToString("yyyy-MM-dd 23:59:59")),
                new SQLiteParameter("@top", top)
            });
        }

        public static DataTable ObtenerTopProductosMerma(DateTime inicio, DateTime fin, int top = 10)
        {
            string sql = @"
                SELECT
                    p.Nombre AS 'Producto',
                    SUM(m.Cantidad) AS 'Unidades',
                    SUM(m.CostoTotalPerdido) AS 'Costo Perdido'
                FROM Mermas m
                JOIN Productos p ON m.ProductoId = p.IdProducto
                WHERE m.Fecha BETWEEN @inicio AND @fin
                GROUP BY p.IdProducto, p.Nombre
                ORDER BY SUM(m.CostoTotalPerdido) DESC
                LIMIT @top
            ";
            return DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.Date.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.Date.ToString("yyyy-MM-dd 23:59:59")),
                new SQLiteParameter("@top", top)
            });
        }

        public static DataTable ObtenerRendimientoVendedores(DateTime inicio, DateTime fin)
        {
            string sql = @"
                SELECT
                    COALESCE(NULLIF(u.NombreCompleto, ''), u.NombreUsuario, 'Caja') AS 'Vendedor',
                    COALESCE(NULLIF(ped.Puesto, ''), 'Caja') AS 'Puesto',
                    COUNT(v.IdVenta) AS 'Ventas',
                    COALESCE(SUM(v.Total), 0) AS 'Total Vendido'
                FROM Ventas v
                LEFT JOIN Pedidos ped ON v.IdPedido = ped.IdPedido
                LEFT JOIN Usuarios u ON COALESCE(ped.IdUsuarioVendedor, v.IdUsuarioCajero) = u.IdUsuario
                WHERE (v.Estado IS NULL OR v.Estado != 'Anulada')
                  AND v.FechaHora BETWEEN @inicio AND @fin
                GROUP BY COALESCE(NULLIF(u.NombreCompleto, ''), u.NombreUsuario, 'Caja'), COALESCE(NULLIF(ped.Puesto, ''), 'Caja')
                ORDER BY SUM(v.Total) DESC
            ";
            return DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.Date.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.Date.ToString("yyyy-MM-dd 23:59:59"))
            });
        }

        public static DataTable ObtenerUltimosCierres(int limit = 10)
        {
            string sql = @"
                SELECT
                    t.IdTurno AS 'Turno #',
                    COALESCE(NULLIF(u.NombreCompleto, ''), u.NombreUsuario) AS 'Cajero',
                    STRFTIME('%d/%m %H:%M', t.FechaCierre) AS 'Cierre',
                    t.EfectivoEsperado AS 'Esperado',
                    t.EfectivoReal AS 'Contado',
                    t.Diferencia AS 'Descuadre'
                FROM Turnos_Caja t
                JOIN Usuarios u ON t.IdUsuario = u.IdUsuario
                WHERE t.Estado = 'CERRADO'
                ORDER BY t.IdTurno DESC
                LIMIT @limit
            ";
            return DatabaseHelper.ExecuteQuery(sql, new[] { new SQLiteParameter("@limit", limit) });
        }

        public static Dictionary<string, object> ObtenerResumenDueno()
        {
            DateTime hoy = DateTime.Today;
            DateTime inicioMes = new DateTime(hoy.Year, hoy.Month, 1);

            var metHoy = VentaService.ObtenerMetricasVentas(hoy, hoy);
            var metMes = VentaService.ObtenerMetricasVentas(inicioMes, hoy);

            int regMermasHoy, unidMermasHoy;
            decimal costoMermasHoy;
            MermaService.ObtenerResumenMermas(hoy, hoy, out regMermasHoy, out unidMermasHoy, out costoMermasHoy);

            int regMermasMes, unidMermasMes;
            decimal costoMermasMes;
            MermaService.ObtenerResumenMermas(inicioMes, hoy, out regMermasMes, out unidMermasMes, out costoMermasMes);

            int turnosMes;
            decimal descAcumMes, ultDesc;
            ObtenerDescuadreCaja(inicioMes, hoy, out turnosMes, out descAcumMes, out ultDesc);

            int diasUrgente = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaUrgente", 7);
            int diasPreventivo = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaPreventiva", 15);
            int vencidos, urgentes, preventivos;
            ProductoService.ContarAlertasVencimiento(out vencidos, out urgentes, out preventivos, diasUrgente, diasPreventivo);
            var bajoStock = ProductoService.ObtenerConBajoStock();

            var turnoActivo = CajaService.ObtenerTurnoActivo();

            // Último cierre
            object ultimoCierreObj = null;
            DataTable dtUlt = ObtenerUltimosCierres(1);
            if (dtUlt.Rows.Count > 0)
            {
                DataRow r = dtUlt.Rows[0];
                ultimoCierreObj = new
                {
                    idTurno = Convert.ToInt32(r["Turno #"]),
                    cajero = r["Cajero"].ToString(),
                    fechaCierre = r["Cierre"] != DBNull.Value ? r["Cierre"].ToString() : "",
                    esperado = r["Esperado"] != DBNull.Value ? Convert.ToDecimal(r["Esperado"]) : 0m,
                    real = r["Contado"] != DBNull.Value ? Convert.ToDecimal(r["Contado"]) : 0m,
                    diferencia = r["Descuadre"] != DBNull.Value ? Convert.ToDecimal(r["Descuadre"]) : 0m
                };
            }

            // Top 5 hoy
            var topLista = new List<object>();
            DataTable dtTop = ObtenerTopMasVendidos(hoy, hoy, 5);
            foreach (DataRow r in dtTop.Rows)
            {
                topLista.Add(new
                {
                    nombre = r["Producto"].ToString(),
                    unidades = Convert.ToInt32(r["Unidades"]),
                    total = Convert.ToDecimal(r["Total Vendido"])
                });
            }

            string empresa = DatabaseHelper.GetConfiguracion("NombreEmpresa");
            string sucursal = DatabaseHelper.GetConfiguracion("Sucursal_Nombre");

            return new Dictionary<string, object>
            {
                { "empresa", string.IsNullOrEmpty(empresa) ? "ZyncPOS" : empresa },
                { "sucursal", string.IsNullOrEmpty(sucursal) ? "Casa Matriz" : sucursal },
                { "horaServidor", DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") },
                { "cajaAbierta", turnoActivo != null },
                { "hoy", new {
                    ventasTotal = metHoy.TotalVentas,
                    cantidadVentas = metHoy.CantidadVentas,
                    ticketPromedio = metHoy.TicketPromedio,
                    utilidadEstimada = metHoy.GananciaEstimada,
                    margenPorc = metHoy.MargenPorcentaje,
                    efectivo = metHoy.TotalEfectivo,
                    tarjeta = metHoy.TotalTarjeta,
                    transferencia = metHoy.TotalTransferencia,
                    mermasCosto = costoMermasHoy,
                    mermasPorc = metHoy.TotalVentas > 0 ? Math.Round((costoMermasHoy / metHoy.TotalVentas) * 100m, 1) : 0m
                }},
                { "mes", new {
                    ventasTotal = metMes.TotalVentas,
                    cantidadVentas = metMes.CantidadVentas,
                    utilidadEstimada = metMes.GananciaEstimada,
                    margenPorc = metMes.MargenPorcentaje,
                    mermasCosto = costoMermasMes,
                    mermasPorc = metMes.TotalVentas > 0 ? Math.Round((costoMermasMes / metMes.TotalVentas) * 100m, 1) : 0m,
                    descuadreAcumulado = descAcumMes
                }},
                { "alertas", new {
                    vencidos = vencidos,
                    criticos = urgentes,
                    preventivos = preventivos,
                    stockCritico = bajoStock.Count,
                    diasUrgente = diasUrgente,
                    diasPreventivo = diasPreventivo
                }},
                { "ultimoCierre", ultimoCierreObj },
                { "topVendidosHoy", topLista }
            };
        }
    }
}
