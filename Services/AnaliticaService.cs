using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;
using SistemaPOS.Data;

namespace SistemaPOS.Services
{
    public class PuntoSerieVenta
    {
        public string Etiqueta { get; set; }
        public DateTime Fecha { get; set; }
        public decimal Actual { get; set; }
        public decimal Anterior { get; set; }
        public int Transacciones { get; set; }
    }

    public class CeldaHeatmap
    {
        public int DiaSemana { get; set; } // 0=Lun .. 6=Dom
        public int Hora { get; set; }      // 0..23
        public decimal Total { get; set; }
        public int Cantidad { get; set; }
    }

    public class OportunidadVenta
    {
        public string Categoria { get; set; }   // "ESTRELLA", "SIN_ROTACION", "QUIEBRE", "VENCIMIENTO", "COMBO", "HORA_FLOJA", "META"
        public string Titulo { get; set; }
        public string Descripcion { get; set; }
        public string AccionTexto { get; set; } // Texto corto para botón si aplica
        public string AccionClave { get; set; } // "INVENTARIO", "TERMINAL", "CONFIG_META", ""
        public int Severidad { get; set; }      // 1=Info/Oportunidad, 2=Atencion, 3=Urgente
    }

    public static class AnaliticaService
    {
        public static decimal ObtenerMetaDiaria()
        {
            string val = DatabaseHelper.GetConfiguracion("MetaVentasDiaria");
            decimal m;
            return decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out m) && m > 0 ? m : 150000m;
        }

        public static void GuardarMetaDiaria(decimal meta)
        {
            if (meta < 0) meta = 0;
            DatabaseHelper.SetConfiguracion("MetaVentasDiaria", meta.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Serie diaria (o por hora si es un solo día) comparada con el período anterior equivalente.
        /// </summary>
        public static List<PuntoSerieVenta> ObtenerTendenciaVentas(DateTime inicio, DateTime fin)
        {
            var resultado = new List<PuntoSerieVenta>();
            int dias = Math.Max(1, (fin.Date - inicio.Date).Days + 1);
            DateTime prevInicio = inicio.Date.AddDays(-dias);
            DateTime prevFin = inicio.Date.AddDays(-1);

            if (dias == 1)
            {
                // Comparación por hora (08:00 a 23:00 o rango completo con ventas)
                var actualPorHora = ConsultarPorHora(inicio.Date, inicio.Date);
                var prevPorHora = ConsultarPorHora(prevInicio, prevInicio);
                for (int h = 7; h <= 23; h++)
                {
                    decimal a = actualPorHora.ContainsKey(h) ? actualPorHora[h].Item1 : 0m;
                    int tx = actualPorHora.ContainsKey(h) ? actualPorHora[h].Item2 : 0;
                    decimal p = prevPorHora.ContainsKey(h) ? prevPorHora[h].Item1 : 0m;
                    resultado.Add(new PuntoSerieVenta
                    {
                        Etiqueta = h.ToString("00") + ":00",
                        Fecha = inicio.Date.AddHours(h),
                        Actual = a,
                        Anterior = p,
                        Transacciones = tx
                    });
                }
                return resultado;
            }

            var actualPorDia = ConsultarPorDia(inicio.Date, fin.Date);
            var prevPorDia = ConsultarPorDia(prevInicio, prevFin);

            for (int i = 0; i < dias; i++)
            {
                DateTime dAct = inicio.Date.AddDays(i);
                DateTime dPrev = prevInicio.AddDays(i);
                string kAct = dAct.ToString("yyyy-MM-dd");
                string kPrev = dPrev.ToString("yyyy-MM-dd");

                decimal vAct = actualPorDia.ContainsKey(kAct) ? actualPorDia[kAct].Item1 : 0m;
                int txAct = actualPorDia.ContainsKey(kAct) ? actualPorDia[kAct].Item2 : 0;
                decimal vPrev = prevPorDia.ContainsKey(kPrev) ? prevPorDia[kPrev].Item1 : 0m;

                resultado.Add(new PuntoSerieVenta
                {
                    Etiqueta = dias <= 10 ? dAct.ToString("ddd dd", new CultureInfo("es-CL")) : dAct.ToString("dd/MM"),
                    Fecha = dAct,
                    Actual = vAct,
                    Anterior = vPrev,
                    Transacciones = txAct
                });
            }

            return resultado;
        }

        private static Dictionary<string, Tuple<decimal, int>> ConsultarPorDia(DateTime inicio, DateTime fin)
        {
            var dict = new Dictionary<string, Tuple<decimal, int>>();
            string sql = @"
                SELECT DATE(FechaHora) AS Dia, COALESCE(SUM(Total), 0) AS Total, COUNT(*) AS Tx
                FROM Ventas
                WHERE (Estado IS NULL OR Estado != 'Anulada')
                  AND FechaHora BETWEEN @inicio AND @fin
                GROUP BY DATE(FechaHora)";
            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.ToString("yyyy-MM-dd 23:59:59"))
            });
            foreach (DataRow r in dt.Rows)
            {
                string d = r["Dia"].ToString();
                decimal tot = r["Total"] != DBNull.Value ? Convert.ToDecimal(r["Total"]) : 0m;
                int tx = r["Tx"] != DBNull.Value ? Convert.ToInt32(r["Tx"]) : 0;
                dict[d] = Tuple.Create(tot, tx);
            }
            return dict;
        }

        private static Dictionary<int, Tuple<decimal, int>> ConsultarPorHora(DateTime inicio, DateTime fin)
        {
            var dict = new Dictionary<int, Tuple<decimal, int>>();
            string sql = @"
                SELECT CAST(STRFTIME('%H', FechaHora) AS INTEGER) AS Hora, COALESCE(SUM(Total), 0) AS Total, COUNT(*) AS Tx
                FROM Ventas
                WHERE (Estado IS NULL OR Estado != 'Anulada')
                  AND FechaHora BETWEEN @inicio AND @fin
                GROUP BY CAST(STRFTIME('%H', FechaHora) AS INTEGER)";
            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.ToString("yyyy-MM-dd 23:59:59"))
            });
            foreach (DataRow r in dt.Rows)
            {
                int h = Convert.ToInt32(r["Hora"]);
                decimal tot = r["Total"] != DBNull.Value ? Convert.ToDecimal(r["Total"]) : 0m;
                int tx = r["Tx"] != DBNull.Value ? Convert.ToInt32(r["Tx"]) : 0;
                dict[h] = Tuple.Create(tot, tx);
            }
            return dict;
        }

        /// <summary>
        /// Mapa de calor Día de semana (0=Lunes..6=Domingo) x Hora.
        /// </summary>
        public static List<CeldaHeatmap> ObtenerHeatmapDiaHora(DateTime inicio, DateTime fin)
        {
            var lista = new List<CeldaHeatmap>();
            string sql = @"
                SELECT
                    ((CAST(STRFTIME('%w', FechaHora) AS INTEGER) + 6) % 7) AS DiaLun,
                    CAST(STRFTIME('%H', FechaHora) AS INTEGER) AS Hora,
                    COALESCE(SUM(Total), 0) AS Total,
                    COUNT(*) AS Cant
                FROM Ventas
                WHERE (Estado IS NULL OR Estado != 'Anulada')
                  AND FechaHora BETWEEN @inicio AND @fin
                GROUP BY DiaLun, Hora";
            DataTable dt = DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.Date.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.Date.ToString("yyyy-MM-dd 23:59:59"))
            });
            foreach (DataRow r in dt.Rows)
            {
                lista.Add(new CeldaHeatmap
                {
                    DiaSemana = Convert.ToInt32(r["DiaLun"]),
                    Hora = Convert.ToInt32(r["Hora"]),
                    Total = Convert.ToDecimal(r["Total"]),
                    Cantidad = Convert.ToInt32(r["Cant"])
                });
            }
            return lista;
        }

        public static DataTable ObtenerVentasPorCategoria(DateTime inicio, DateTime fin)
        {
            string sql = @"
                SELECT
                    COALESCE(c.NombreCategoria, 'Sin Categoría') AS Categoria,
                    SUM(dv.Cantidad) AS Unidades,
                    COALESCE(SUM(dv.Subtotal), 0) AS Total,
                    COALESCE(SUM(dv.Subtotal - (dv.Cantidad * COALESCE(p.PrecioCompra, 0))), 0) AS Utilidad
                FROM Detalle_Venta dv
                JOIN Ventas v ON dv.IdVenta = v.IdVenta
                JOIN Productos p ON dv.IdProducto = p.IdProducto
                LEFT JOIN Categorias c ON p.IdCategoria = c.IdCategoria
                WHERE (v.Estado IS NULL OR v.Estado != 'Anulada')
                  AND v.FechaHora BETWEEN @inicio AND @fin
                GROUP BY COALESCE(c.NombreCategoria, 'Sin Categoría')
                ORDER BY Total DESC";
            return DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.Date.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.Date.ToString("yyyy-MM-dd 23:59:59"))
            });
        }

        public static DataTable ObtenerTopRentabilidad(DateTime inicio, DateTime fin, int top = 12)
        {
            string sql = @"
                SELECT
                    p.Nombre AS 'Producto',
                    SUM(dv.Cantidad) AS 'Unidades',
                    COALESCE(SUM(dv.Subtotal), 0) AS 'Ingresos',
                    COALESCE(SUM(dv.Subtotal - (dv.Cantidad * COALESCE(p.PrecioCompra, 0))), 0) AS 'Utilidad',
                    CASE WHEN SUM(dv.Subtotal) > 0
                         THEN ROUND((SUM(dv.Subtotal - (dv.Cantidad * COALESCE(p.PrecioCompra, 0))) * 100.0) / SUM(dv.Subtotal), 1)
                         ELSE 0 END AS 'Margen %'
                FROM Detalle_Venta dv
                JOIN Ventas v ON dv.IdVenta = v.IdVenta
                JOIN Productos p ON dv.IdProducto = p.IdProducto
                WHERE (v.Estado IS NULL OR v.Estado != 'Anulada')
                  AND v.FechaHora BETWEEN @inicio AND @fin
                GROUP BY p.IdProducto, p.Nombre
                ORDER BY Utilidad DESC
                LIMIT @top";
            return DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.Date.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.Date.ToString("yyyy-MM-dd 23:59:59")),
                new SQLiteParameter("@top", top)
            });
        }

        /// <summary>
        /// Productos activos con stock que no tuvieron ninguna venta en los últimos N días.
        /// </summary>
        public static DataTable ObtenerProductosSinRotacion(int dias = 30, int top = 15)
        {
            string desde = DateTime.Today.AddDays(-dias).ToString("yyyy-MM-dd 00:00:00");
            string sql = @"
                SELECT
                    p.Nombre AS 'Producto',
                    p.StockActual AS 'Stock',
                    p.PrecioVenta AS 'Precio',
                    ROUND(p.StockActual * COALESCE(p.PrecioCompra, 0), 0) AS 'Capital Inmovilizado'
                FROM Productos p
                WHERE (p.Estado = 'Activo' OR p.Estado IS NULL)
                  AND p.StockActual > 0
                  AND p.IdProducto NOT IN (
                      SELECT DISTINCT dv.IdProducto
                      FROM Detalle_Venta dv
                      JOIN Ventas v ON dv.IdVenta = v.IdVenta
                      WHERE (v.Estado IS NULL OR v.Estado != 'Anulada')
                        AND v.FechaHora >= @desde
                  )
                ORDER BY (p.StockActual * COALESCE(p.PrecioCompra, p.PrecioVenta)) DESC
                LIMIT @top";
            return DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@desde", desde),
                new SQLiteParameter("@top", top)
            });
        }

        /// <summary>
        /// Proyección de días de stock restante según velocidad de venta de los últimos 14 días.
        /// </summary>
        public static DataTable ObtenerRiesgoQuiebreStock(int diasAnalisis = 14, int top = 12)
        {
            string desde = DateTime.Today.AddDays(-diasAnalisis).ToString("yyyy-MM-dd 00:00:00");
            string sql = @"
                SELECT
                    p.Nombre AS 'Producto',
                    p.StockActual AS 'Stock',
                    ROUND(SUM(dv.Cantidad) * 1.0 / @dias, 2) AS 'Venta/Día',
                    CASE WHEN SUM(dv.Cantidad) > 0
                         THEN ROUND(p.StockActual / (SUM(dv.Cantidad) * 1.0 / @dias), 1)
                         ELSE 999 END AS 'Días Restantes'
                FROM Detalle_Venta dv
                JOIN Ventas v ON dv.IdVenta = v.IdVenta
                JOIN Productos p ON dv.IdProducto = p.IdProducto
                WHERE (v.Estado IS NULL OR v.Estado != 'Anulada')
                  AND (p.Estado = 'Activo' OR p.Estado IS NULL)
                  AND v.FechaHora >= @desde
                  AND p.StockActual > 0
                GROUP BY p.IdProducto, p.Nombre, p.StockActual
                HAVING (p.StockActual / (SUM(dv.Cantidad) * 1.0 / @dias)) <= 10
                ORDER BY 'Días Restantes' ASC
                LIMIT @top";
            return DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@desde", desde),
                new SQLiteParameter("@dias", diasAnalisis),
                new SQLiteParameter("@top", top)
            });
        }

        /// <summary>
        /// Pares de productos comprados juntos con mayor frecuencia (análisis de canasta para combos).
        /// </summary>
        public static DataTable ObtenerCombosSugeridos(DateTime inicio, DateTime fin, int top = 8)
        {
            string sql = @"
                SELECT
                    p1.Nombre AS 'Producto A',
                    p2.Nombre AS 'Producto B',
                    COUNT(*) AS 'Veces Juntos',
                    ROUND((p1.PrecioVenta + p2.PrecioVenta) * 0.90, 0) AS 'Precio Combo (-10%)'
                FROM Detalle_Venta d1
                JOIN Detalle_Venta d2 ON d1.IdVenta = d2.IdVenta AND d1.IdProducto < d2.IdProducto
                JOIN Ventas v ON d1.IdVenta = v.IdVenta
                JOIN Productos p1 ON d1.IdProducto = p1.IdProducto
                JOIN Productos p2 ON d2.IdProducto = p2.IdProducto
                WHERE (v.Estado IS NULL OR v.Estado != 'Anulada')
                  AND v.FechaHora BETWEEN @inicio AND @fin
                GROUP BY d1.IdProducto, d2.IdProducto, p1.Nombre, p2.Nombre, p1.PrecioVenta, p2.PrecioVenta
                HAVING COUNT(*) >= 2
                ORDER BY COUNT(*) DESC
                LIMIT @top";
            return DatabaseHelper.ExecuteQuery(sql, new[]
            {
                new SQLiteParameter("@inicio", inicio.Date.ToString("yyyy-MM-dd 00:00:00")),
                new SQLiteParameter("@fin", fin.Date.ToString("yyyy-MM-dd 23:59:59")),
                new SQLiteParameter("@top", top)
            });
        }

        /// <summary>
        /// Genera tarjetas de estrategia y oportunidades de mejora en lenguaje simple para el dueño.
        /// </summary>
        public static List<OportunidadVenta> GenerarOportunidades(DateTime inicio, DateTime fin)
        {
            var ops = new List<OportunidadVenta>();

            // 1. Meta de hoy
            var metHoy = VentaService.ObtenerMetricasVentas(DateTime.Today, DateTime.Today);
            decimal metaDia = ObtenerMetaDiaria();
            if (metaDia > 0)
            {
                decimal pct = Math.Round((metHoy.TotalVentas / metaDia) * 100m, 0);
                if (metHoy.TotalVentas >= metaDia)
                {
                    ops.Add(new OportunidadVenta
                    {
                        Categoria = "META",
                        Titulo = "Meta diaria superada (" + pct + "%)",
                        Descripcion = "Hoy ya superaste tu meta de $" + metaDia.ToString("N0") + ". Puedes subir la meta para exigir más al equipo.",
                        AccionTexto = "Ajustar meta",
                        AccionClave = "CONFIG_META",
                        Severidad = 1
                    });
                }
                else
                {
                    decimal falta = metaDia - metHoy.TotalVentas;
                    int prom = metHoy.TicketPromedio > 0 ? (int)Math.Ceiling(falta / metHoy.TicketPromedio) : 0;
                    ops.Add(new OportunidadVenta
                    {
                        Categoria = "META",
                        Titulo = "Faltan $" + falta.ToString("N0") + " para la meta de hoy",
                        Descripcion = prom > 0
                            ? "Con aprox. " + prom + " ventas más al ticket promedio actual alcanzas la meta diaria."
                            : "Aún estás a tiempo de impulsar combos en caja para alcanzar la meta del día.",
                        AccionTexto = "Ajustar meta",
                        AccionClave = "CONFIG_META",
                        Severidad = 1
                    });
                }
            }

            // 2. Quiebre de stock inminente
            DataTable dtQuiebre = ObtenerRiesgoQuiebreStock(14, 5);
            if (dtQuiebre.Rows.Count > 0)
            {
                DataRow topQ = dtQuiebre.Rows[0];
                string nom = topQ["Producto"].ToString();
                double diasR = Convert.ToDouble(topQ["Días Restantes"]);
                ops.Add(new OportunidadVenta
                {
                    Categoria = "QUIEBRE",
                    Titulo = "Repón pronto: " + nom,
                    Descripcion = string.Format("Se vende rápido y le quedan ~{0:0.#} días de stock. Tienes {1} producto(s) en riesgo de agotarse.", diasR, dtQuiebre.Rows.Count),
                    AccionTexto = "Ir a Inventario",
                    AccionClave = "INVENTARIO",
                    Severidad = 3
                });
            }

            // 3. Productos estrella (mayor utilidad)
            DataTable dtRent = ObtenerTopRentabilidad(inicio, fin, 3);
            if (dtRent.Rows.Count > 0)
            {
                DataRow r = dtRent.Rows[0];
                ops.Add(new OportunidadVenta
                {
                    Categoria = "ESTRELLA",
                    Titulo = "Producto estrella: " + r["Producto"],
                    Descripcion = string.Format("Dejó ${0:N0} de utilidad ({1}% margen). Mantén stock visible y úsalo como gancho en vitrina.",
                        Convert.ToDecimal(r["Utilidad"]), r["Margen %"]),
                    AccionTexto = "Ver Productos",
                    AccionClave = "PRODUCTOS_TAB",
                    Severidad = 1
                });
            }

            // 4. Productos sin rotación
            DataTable dtSinRot = ObtenerProductosSinRotacion(30, 10);
            if (dtSinRot.Rows.Count > 0)
            {
                decimal capital = 0m;
                foreach (DataRow r in dtSinRot.Rows)
                    capital += r["Capital Inmovilizado"] != DBNull.Value ? Convert.ToDecimal(r["Capital Inmovilizado"]) : 0m;

                ops.Add(new OportunidadVenta
                {
                    Categoria = "SIN_ROTACION",
                    Titulo = dtSinRot.Rows.Count + " productos sin ventas en 30 días",
                    Descripcion = "Tienes $" + capital.ToString("N0") + " detenido en estantería. Arma ofertas 2x1 o descuentos para liberar caja.",
                    AccionTexto = "Ver cuáles son",
                    AccionClave = "PRODUCTOS_TAB",
                    Severidad = 2
                });
            }

            // 5. Combos sugeridos (venta cruzada)
            DataTable dtCombos = ObtenerCombosSugeridos(inicio, fin, 3);
            if (dtCombos.Rows.Count > 0)
            {
                DataRow c = dtCombos.Rows[0];
                ops.Add(new OportunidadVenta
                {
                    Categoria = "COMBO",
                    Titulo = "Idea de combo: " + c["Producto A"] + " + " + c["Producto B"],
                    Descripcion = string.Format("Se compraron juntos {0} veces. Ofrécelos en paquete a ${1:N0} para subir el ticket promedio.",
                        c["Veces Juntos"], Convert.ToDecimal(c["Precio Combo (-10%)"])),
                    AccionTexto = "Ver combos",
                    AccionClave = "PRODUCTOS_TAB",
                    Severidad = 1
                });
            }

            // 6. Vencimientos próximos
            int diasUrg = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaUrgente", 7);
            int diasPrev = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaPreventiva", 15);
            int venc, urg, prev;
            ProductoService.ContarAlertasVencimiento(out venc, out urg, out prev, diasUrg, diasPrev);
            if (venc > 0 || urg > 0)
            {
                ops.Add(new OportunidadVenta
                {
                    Categoria = "VENCIMIENTO",
                    Titulo = string.Format("Alerta vencimiento: {0} vencidos, {1} urgentes", venc, urg),
                    Descripcion = "Promociona hoy con descuento los próximos a vencer para evitar pérdida total por merma.",
                    AccionTexto = "Ir a Inventario",
                    AccionClave = "INVENTARIO",
                    Severidad = 3
                });
            }

            // 7. Hora floja / hora pico
            var heat = ObtenerHeatmapDiaHora(inicio, fin);
            if (heat.Count >= 4)
            {
                var porHora = heat.GroupBy(x => x.Hora)
                                  .Select(g => new { Hora = g.Key, Total = g.Sum(x => x.Total) })
                                  .OrderByDescending(x => x.Total)
                                  .ToList();
                var pico = porHora.First();
                var floja = porHora.LastOrDefault(x => x.Hora >= 9 && x.Hora <= 20 && x.Total < pico.Total * 0.45m);
                if (floja != null && pico.Hora != floja.Hora)
                {
                    ops.Add(new OportunidadVenta
                    {
                        Categoria = "HORA_FLOJA",
                        Titulo = string.Format("Horario flojo detectado: {0:00}:00 hrs", floja.Hora),
                        Descripcion = string.Format("Tu hora fuerte es {0:00}:00 (${1:N0}), pero a las {2:00}:00 baja fuerte. Lanza una promo flash en ese bloque.",
                            pico.Hora, pico.Total, floja.Hora),
                        AccionTexto = "",
                        AccionClave = "",
                        Severidad = 1
                    });
                }
            }

            return ops;
        }

        /// <summary>
        /// Resumen ejecutivo en lenguaje natural para mostrar en la parte superior del dashboard.
        /// </summary>
        public static string GenerarResumenEjecutivo(DateTime inicio, DateTime fin, MetricasVentas actual, MetricasVentas anterior)
        {
            if (actual.CantidadVentas == 0)
                return "No hay ventas registradas en el período seleccionado. Prueba ampliando las fechas o registra una venta en el Terminal.";

            string comp = "";
            if (anterior != null && anterior.TotalVentas > 0)
            {
                decimal delta = ((actual.TotalVentas - anterior.TotalVentas) / anterior.TotalVentas) * 100m;
                comp = delta >= 0
                    ? string.Format(" ({0:+0.0;-0.0}% respecto al período anterior)", delta)
                    : string.Format(" ({0:0.0}% respecto al período anterior)", delta);
            }

            var heat = ObtenerHeatmapDiaHora(inicio, fin);
            string horaTxt = "";
            if (heat.Count > 0)
            {
                var mejorHora = heat.GroupBy(x => x.Hora)
                                    .OrderByDescending(g => g.Sum(x => x.Total))
                                    .First();
                horaTxt = string.Format(" Tu mejor hora fue a las {0:00}:00.", mejorHora.Key);
            }

            return string.Format("Vendiste ${0:N0} en {1} transacciones{2} con un margen bruto de {3:0.0}%.{4}",
                actual.TotalVentas, actual.CantidadVentas, comp, actual.MargenPorcentaje, horaTxt);
        }
    }
}
