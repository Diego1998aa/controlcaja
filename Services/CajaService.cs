using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Models;

namespace SistemaPOS.Services
{
    public static class CajaService
    {
        /// <summary>
        /// Obtiene el turno de caja actualmente abierto en el sistema (si existe).
        /// </summary>
        public static TurnoCaja ObtenerTurnoActivo()
        {
            string sql = @"
                SELECT t.*, u.NombreUsuario, u.NombreCompleto
                FROM Turnos_Caja t
                JOIN Usuarios u ON t.IdUsuario = u.IdUsuario
                WHERE t.Estado = 'ABIERTO'
                ORDER BY t.IdTurno DESC
                LIMIT 1
            ";

            DataTable dt = DatabaseHelper.ExecuteQuery(sql);
            if (dt.Rows.Count == 0) return null;

            DataRow r = dt.Rows[0];
            return MapearTurno(r);
        }

        /// <summary>
        /// Abre un nuevo turno de caja con el fondo inicial.
        /// </summary>
        public static int AbrirTurno(int idUsuario, decimal montoInicial, string observaciones = null)
        {
            TurnoCaja activo = ObtenerTurnoActivo();
            if (activo != null)
            {
                throw new InvalidOperationException(string.Format(
                    "Ya existe un turno abierto (Turno #{0} iniciado por {1} el {2:dd/MM/yyyy HH:mm}). Debe cerrarlo antes de abrir uno nuevo.",
                    activo.IdTurno, activo.NombreUsuario, activo.FechaApertura));
            }

            string sql = @"
                INSERT INTO Turnos_Caja 
                (IdUsuario, FechaApertura, MontoInicial, EfectivoEsperado, Estado, Observaciones)
                VALUES (@usuario, datetime('now', 'localtime'), @inicial, @inicial, 'ABIERTO', @obs);
                SELECT last_insert_rowid();
            ";

            SQLiteParameter[] prms = new SQLiteParameter[]
            {
                new SQLiteParameter("@usuario", idUsuario),
                new SQLiteParameter("@inicial", montoInicial),
                new SQLiteParameter("@obs", (object)observaciones ?? DBNull.Value)
            };

            object result = DatabaseHelper.ExecuteScalar(sql, prms);
            int idNuevo = Convert.ToInt32(result);

            AuditoriaService.Registrar("Apertura de Caja", "Caja", 
                string.Format("Turno #{0} abierto con fondo inicial {1:C}", idNuevo, montoInicial));

            return idNuevo;
        }

        /// <summary>
        /// Registra un movimiento de caja chica (Ingreso o Egreso de efectivo).
        /// </summary>
        public static int RegistrarMovimiento(int idTurno, int idUsuario, string tipo, decimal monto, string motivo)
        {
            if (monto <= 0)
                throw new ArgumentException("El monto debe ser mayor a cero.");

            if (string.IsNullOrWhiteSpace(motivo))
                throw new ArgumentException("Debe ingresar un motivo para el movimiento.");

            string tipoNormalizado = tipo.ToUpper().Trim();
            if (tipoNormalizado != "INGRESO" && tipoNormalizado != "EGRESO")
                throw new ArgumentException("El tipo de movimiento debe ser 'INGRESO' o 'EGRESO'.");

            string sql = @"
                INSERT INTO Movimientos_Caja (IdTurno, IdUsuario, Tipo, Monto, Motivo, FechaHora)
                VALUES (@turno, @usuario, @tipo, @monto, @motivo, datetime('now', 'localtime'));
                SELECT last_insert_rowid();
            ";

            SQLiteParameter[] prms = new SQLiteParameter[]
            {
                new SQLiteParameter("@turno", idTurno),
                new SQLiteParameter("@usuario", idUsuario),
                new SQLiteParameter("@tipo", tipoNormalizado),
                new SQLiteParameter("@monto", monto),
                new SQLiteParameter("@motivo", motivo.Trim())
            };

            object id = DatabaseHelper.ExecuteScalar(sql, prms);
            ActualizarTotalesTurno(idTurno);
            return Convert.ToInt32(id);
        }

        /// <summary>
        /// Obtiene un resumen completo y actualizado de un turno (ventas, ingresos, egresos y cuadratura).
        /// </summary>
        public static ResumenTurnoCaja ObtenerResumenTurno(int idTurno)
        {
            string sqlTurno = @"
                SELECT t.*, u.NombreUsuario, u.NombreCompleto
                FROM Turnos_Caja t
                JOIN Usuarios u ON t.IdUsuario = u.IdUsuario
                WHERE t.IdTurno = @id
            ";

            DataTable dt = DatabaseHelper.ExecuteQuery(sqlTurno, new SQLiteParameter[] { new SQLiteParameter("@id", idTurno) });
            if (dt.Rows.Count == 0) return null;

            DataRow r = dt.Rows[0];

            // Ventas asociadas a este turno (soportando Efectivo, Tarjeta, Transferencia y Pagos Mixtos)
            string sqlVentas = @"
                SELECT 
                    COUNT(*) as CantidadVentas,
                    COALESCE(SUM(CASE 
                        WHEN MontoEfectivo > 0 THEN MontoEfectivo 
                        WHEN MetodoPago = 'Efectivo' THEN Total 
                        ELSE 0 END), 0) as VentasEfectivo,
                    COALESCE(SUM(CASE 
                        WHEN MontoTarjeta > 0 THEN MontoTarjeta 
                        WHEN MetodoPago = 'Tarjeta' THEN Total 
                        ELSE 0 END), 0) as VentasTarjeta,
                    COALESCE(SUM(CASE 
                        WHEN MontoTransferencia > 0 THEN MontoTransferencia 
                        WHEN MetodoPago = 'Transferencia' THEN Total 
                        ELSE 0 END), 0) as VentasTransferencia,
                    COALESCE(SUM(Total), 0) as TotalVendido
                FROM Ventas
                WHERE IdTurno = @id AND (Estado IS NULL OR Estado != 'Anulada')
            ";

            DataTable dtVentas = DatabaseHelper.ExecuteQuery(sqlVentas, new SQLiteParameter[] { new SQLiteParameter("@id", idTurno) });
            DataRow rv = dtVentas.Rows[0];

            // Movimientos de caja
            string sqlMovs = @"
                SELECT 
                    COALESCE(SUM(CASE WHEN Tipo = 'INGRESO' THEN Monto ELSE 0 END), 0) as TotalIngresos,
                    COALESCE(SUM(CASE WHEN Tipo = 'EGRESO' THEN Monto ELSE 0 END), 0) as TotalEgresos
                FROM Movimientos_Caja
                WHERE IdTurno = @id
            ";

            DataTable dtMovs = DatabaseHelper.ExecuteQuery(sqlMovs, new SQLiteParameter[] { new SQLiteParameter("@id", idTurno) });
            DataRow rm = dtMovs.Rows[0];

            decimal inicial = Convert.ToDecimal(r["MontoInicial"]);
            decimal ventasEfectivo = Convert.ToDecimal(rv["VentasEfectivo"]);
            decimal ventasTarjeta = Convert.ToDecimal(rv["VentasTarjeta"]);
            decimal ventasTransferencia = Convert.ToDecimal(rv["VentasTransferencia"]);
            decimal totalVendido = Convert.ToDecimal(rv["TotalVendido"]);
            int cantVentas = Convert.ToInt32(rv["CantidadVentas"]);

            decimal totalIngresos = Convert.ToDecimal(rm["TotalIngresos"]);
            decimal totalEgresos = Convert.ToDecimal(rm["TotalEgresos"]);

            decimal efectivoEsperado = inicial + ventasEfectivo + totalIngresos - totalEgresos;
            bool tieneEfectivoReal = r["EfectivoReal"] != DBNull.Value;
            decimal efectivoReal = tieneEfectivoReal ? Convert.ToDecimal(r["EfectivoReal"]) : 0;
            decimal diferencia = tieneEfectivoReal ? (efectivoReal - efectivoEsperado) : 0;

            string nombreCajero = r["NombreCompleto"] != DBNull.Value && !string.IsNullOrWhiteSpace(r["NombreCompleto"].ToString())
                ? r["NombreCompleto"].ToString()
                : r["NombreUsuario"].ToString();

            return new ResumenTurnoCaja
            {
                IdTurno = idTurno,
                Cajero = nombreCajero,
                FechaApertura = Convert.ToDateTime(r["FechaApertura"]),
                FechaCierre = r["FechaCierre"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r["FechaCierre"]) : null,
                Estado = r["Estado"].ToString(),
                MontoInicial = inicial,
                CantidadVentas = cantVentas,
                TotalVentasEfectivo = ventasEfectivo,
                TotalVentasTarjeta = ventasTarjeta,
                TotalVentasTransferencia = ventasTransferencia,
                TotalVendido = totalVendido,
                TotalIngresos = totalIngresos,
                TotalEgresos = totalEgresos,
                EfectivoEsperado = efectivoEsperado,
                EfectivoReal = efectivoReal,
                Diferencia = diferencia,
                Observaciones = r["Observaciones"] != DBNull.Value ? r["Observaciones"].ToString() : ""
            };
        }

        /// <summary>
        /// Cierra formalmente el turno de caja, registrando el efectivo contado físicamente y la diferencia.
        /// </summary>
        public static void CerrarTurno(int idTurno, decimal efectivoReal, string observaciones = null)
        {
            ResumenTurnoCaja resumen = ObtenerResumenTurno(idTurno);
            if (resumen == null)
                throw new InvalidOperationException("No se encontró el turno especificado.");
            if (resumen.Estado == "CERRADO")
                throw new InvalidOperationException("Este turno de caja ya se encuentra cerrado.");

            decimal diferencia = efectivoReal - resumen.EfectivoEsperado;

            string sql = @"
                UPDATE Turnos_Caja SET
                    FechaCierre = datetime('now', 'localtime'),
                    TotalVentasEfectivo = @efectivo,
                    TotalVentasTarjeta = @tarjeta,
                    TotalVentasTransferencia = @transferencia,
                    TotalIngresos = @ingresos,
                    TotalEgresos = @egresos,
                    EfectivoEsperado = @esperado,
                    EfectivoReal = @real,
                    Diferencia = @diferencia,
                    Estado = 'CERRADO',
                    Observaciones = @obs
                WHERE IdTurno = @id
            ";

            SQLiteParameter[] prms = new SQLiteParameter[]
            {
                new SQLiteParameter("@efectivo", resumen.TotalVentasEfectivo),
                new SQLiteParameter("@tarjeta", resumen.TotalVentasTarjeta),
                new SQLiteParameter("@transferencia", resumen.TotalVentasTransferencia),
                new SQLiteParameter("@ingresos", resumen.TotalIngresos),
                new SQLiteParameter("@egresos", resumen.TotalEgresos),
                new SQLiteParameter("@esperado", resumen.EfectivoEsperado),
                new SQLiteParameter("@real", efectivoReal),
                new SQLiteParameter("@diferencia", diferencia),
                new SQLiteParameter("@obs", (object)observaciones ?? DBNull.Value),
                new SQLiteParameter("@id", idTurno)
            };

            DatabaseHelper.ExecuteNonQuery(sql, prms);

            // Registro en Auditoría
            AuditoriaService.Registrar("Cierre de Caja (Corte Z)", "Caja",
                string.Format("Turno #{0} cerrado por {1}. Efectivo contado: {2:C}, Esperado: {3:C}, Diferencia: {4:C}",
                    idTurno, resumen.Cajero, efectivoReal, resumen.EfectivoEsperado, diferencia));

            // Respaldo de seguridad automático del cierre
            try
            {
                BackupService.CrearRespaldo("CierreCaja_Turno" + idTurno);
            }
            catch { }
        }

        /// <summary>
        /// Recalcula y actualiza los totales dinámicos en la fila del turno.
        /// </summary>
        public static void ActualizarTotalesTurno(int idTurno)
        {
            try
            {
                ResumenTurnoCaja res = ObtenerResumenTurno(idTurno);
                if (res != null)
                {
                    string sql = @"
                        UPDATE Turnos_Caja SET
                            TotalVentasEfectivo = @efectivo,
                            TotalVentasTarjeta = @tarjeta,
                            TotalVentasTransferencia = @transferencia,
                            TotalIngresos = @ingresos,
                            TotalEgresos = @egresos,
                            EfectivoEsperado = @esperado,
                            Diferencia = CASE WHEN EfectivoReal IS NOT NULL THEN EfectivoReal - @esperado ELSE Diferencia END
                        WHERE IdTurno = @id
                    ";

                    SQLiteParameter[] prms = new SQLiteParameter[]
                    {
                        new SQLiteParameter("@efectivo", res.TotalVentasEfectivo),
                        new SQLiteParameter("@tarjeta", res.TotalVentasTarjeta),
                        new SQLiteParameter("@transferencia", res.TotalVentasTransferencia),
                        new SQLiteParameter("@ingresos", res.TotalIngresos),
                        new SQLiteParameter("@egresos", res.TotalEgresos),
                        new SQLiteParameter("@esperado", res.EfectivoEsperado),
                        new SQLiteParameter("@id", idTurno)
                    };

                    DatabaseHelper.ExecuteNonQuery(sql, prms);
                }
            }
            catch { }
        }

        /// <summary>
        /// Obtiene los movimientos de caja chica de un turno específico.
        /// </summary>
        public static DataTable ObtenerMovimientosTurno(int idTurno)
        {
            string sql = @"
                SELECT 
                    m.IdMovimientoCaja as 'ID',
                    m.Tipo,
                    m.Monto,
                    m.Motivo,
                    STRFTIME('%d/%m/%Y %H:%M', m.FechaHora) as 'Fecha/Hora',
                    u.NombreUsuario as 'Usuario'
                FROM Movimientos_Caja m
                JOIN Usuarios u ON m.IdUsuario = u.IdUsuario
                WHERE m.IdTurno = @id
                ORDER BY m.IdMovimientoCaja DESC
            ";

            return DatabaseHelper.ExecuteQuery(sql, new SQLiteParameter[] { new SQLiteParameter("@id", idTurno) });
        }

        /// <summary>
        /// Obtiene el historial de turnos de caja para reportes y supervisión.
        /// </summary>
        public static DataTable ObtenerHistorialTurnos(DateTime? inicio = null, DateTime? fin = null)
        {
            string sql = @"
                SELECT 
                    t.IdTurno as 'Turno #',
                    u.NombreUsuario as 'Cajero',
                    STRFTIME('%d/%m/%Y %H:%M', t.FechaApertura) as 'Apertura',
                    STRFTIME('%d/%m/%Y %H:%M', t.FechaCierre) as 'Cierre',
                    t.MontoInicial as 'Fondo Inicial',
                    t.TotalVentasEfectivo as 'Ventas Efectivo',
                    t.TotalVentasTarjeta as 'Ventas Tarjeta',
                    t.TotalVentasTransferencia as 'Ventas Transf.',
                    t.TotalIngresos as 'Ingresos',
                    t.TotalEgresos as 'Egresos',
                    t.EfectivoEsperado as 'Esperado',
                    t.EfectivoReal as 'Real Contado',
                    t.Diferencia,
                    t.Estado
                FROM Turnos_Caja t
                JOIN Usuarios u ON t.IdUsuario = u.IdUsuario
            ";

            if (inicio.HasValue && fin.HasValue)
            {
                sql += " WHERE t.FechaApertura BETWEEN @inicio AND @fin";
            }

            sql += " ORDER BY t.IdTurno DESC";

            SQLiteParameter[] prms = null;
            if (inicio.HasValue && fin.HasValue)
            {
                prms = new SQLiteParameter[]
                {
                    new SQLiteParameter("@inicio", inicio.Value.Date.ToString("yyyy-MM-dd 00:00:00")),
                    new SQLiteParameter("@fin", fin.Value.Date.ToString("yyyy-MM-dd 23:59:59"))
                };
            }

            return DatabaseHelper.ExecuteQuery(sql, prms);
        }

        /// <summary>
        /// Genera e imprime el comprobante térmico de Arqueo / Cierre de Caja (Corte X o Corte Z).
        /// </summary>
        public static void ImprimirTicketArqueo(ResumenTurnoCaja resumen, bool esCierreFinal, decimal? efectivoRealIngresado = null, string observacionesIngresadas = null)
        {
            decimal real = efectivoRealIngresado ?? resumen.EfectivoReal;
            decimal dif = real - resumen.EfectivoEsperado;
            string obs = observacionesIngresadas ?? resumen.Observaciones;

            PrintDocument pd = new PrintDocument();
            pd.PrintPage += (sender, e) =>
            {
                Graphics g = e.Graphics;
                Font fontRegular = new Font("Arial", 8);
                Font fontBold = new Font("Arial", 8, FontStyle.Bold);
                Font fontHeader = new Font("Arial", 11, FontStyle.Bold);
                Font fontSub = new Font("Arial", 9, FontStyle.Bold);

                int y = 15;
                int ancho = 280;
                int x = 5;

                StringFormat centro = new StringFormat { Alignment = StringAlignment.Center };
                StringFormat izquierda = new StringFormat { Alignment = StringAlignment.Near };
                StringFormat derecha = new StringFormat { Alignment = StringAlignment.Far };

                string nombreEmpresa = DatabaseHelper.GetConfiguracion("NombreEmpresa");
                string rutEmpresa = DatabaseHelper.GetConfiguracion("RUT");

                // Encabezado
                g.DrawString(nombreEmpresa, fontHeader, Brushes.Black, new RectangleF(x, y, ancho, 20), centro);
                y += 20;
                if (!string.IsNullOrEmpty(rutEmpresa))
                {
                    g.DrawString("RUT: " + rutEmpresa, fontRegular, Brushes.Black, new RectangleF(x, y, ancho, 15), centro);
                    y += 15;
                }

                g.DrawLine(Pens.Black, x, y, ancho, y); y += 6;

                string tituloDoc = esCierreFinal ? "CIERRE DE CAJA (CORTE Z)" : "ARQUEO PARCIAL (CORTE X)";
                g.DrawString(tituloDoc, fontSub, Brushes.Black, new RectangleF(x, y, ancho, 18), centro);
                y += 20;

                g.DrawLine(Pens.Black, x, y, ancho, y); y += 8;

                // Datos de la sesión
                g.DrawString("Turno Nº: " + resumen.IdTurno, fontBold, Brushes.Black, x, y); y += 14;
                g.DrawString("Cajero: " + resumen.Cajero, fontRegular, Brushes.Black, x, y); y += 14;
                g.DrawString("Apertura: " + resumen.FechaApertura.ToString("dd/MM/yyyy HH:mm"), fontRegular, Brushes.Black, x, y); y += 14;
                
                DateTime fechaCierre = esCierreFinal ? (resumen.FechaCierre ?? DateTime.Now) : DateTime.Now;
                g.DrawString("Impresión: " + fechaCierre.ToString("dd/MM/yyyy HH:mm"), fontRegular, Brushes.Black, x, y); y += 18;

                g.DrawLine(Pens.Black, x, y, ancho, y); y += 8;

                // Desglose de Efectivo
                g.DrawString("DETALLE EFECTIVO", fontSub, Brushes.Black, x, y); y += 16;

                Action<string, decimal, bool> dibujarFila = (lbl, val, bold) =>
                {
                    Font f = bold ? fontBold : fontRegular;
                    g.DrawString(lbl, f, Brushes.Black, x, y);
                    g.DrawString(val.ToString("C0"), f, Brushes.Black, ancho, y, derecha);
                    y += 15;
                };

                dibujarFila("Fondo Inicial:", resumen.MontoInicial, false);
                dibujarFila("(+) Ventas Efectivo:", resumen.TotalVentasEfectivo, false);
                dibujarFila("(+) Ingresos Caja Chica:", resumen.TotalIngresos, false);
                dibujarFila("(-) Egresos / Gastos:", resumen.TotalEgresos, false);

                y += 3;
                g.DrawLine(Pens.Black, x, y, ancho, y); y += 6;

                dibujarFila("EFECTIVO ESPERADO:", resumen.EfectivoEsperado, true);

                if (esCierreFinal || real > 0)
                {
                    dibujarFila("EFECTIVO REAL CONTADO:", real, true);
                    
                    string textoDif = dif == 0 ? "DIFERENCIA (CUADRADA):" : (dif > 0 ? "SOBRANTE (+):" : "FALTANTE (-):");
                    dibujarFila(textoDif, dif, true);
                }

                y += 6;
                g.DrawLine(Pens.Black, x, y, ancho, y); y += 8;

                // Otros Métodos de Pago
                g.DrawString("OTROS MEDIOS DE PAGO", fontSub, Brushes.Black, x, y); y += 16;
                dibujarFila("Ventas Tarjeta / POS:", resumen.TotalVentasTarjeta, false);
                dibujarFila("Ventas Transferencia:", resumen.TotalVentasTransferencia, false);

                y += 3;
                g.DrawLine(Pens.Black, x, y, ancho, y); y += 6;

                // Resumen Global de Ventas
                g.DrawString("TOTAL VENTAS TURNO", fontSub, Brushes.Black, x, y); y += 16;
                g.DrawString("Nº de Transacciones:", fontRegular, Brushes.Black, x, y);
                g.DrawString(resumen.CantidadVentas.ToString(), fontBold, Brushes.Black, ancho, y, derecha);
                y += 15;
                dibujarFila("TOTAL VENDIDO:", resumen.TotalVendido, true);

                if (!string.IsNullOrWhiteSpace(obs))
                {
                    y += 6;
                    g.DrawString("Observaciones:", fontBold, Brushes.Black, x, y); y += 14;
                    g.DrawString(obs, fontRegular, Brushes.Black, new RectangleF(x, y, ancho, 40));
                    y += 35;
                }

                // Firmas
                y += 35;
                g.DrawLine(Pens.Black, x + 20, y, ancho - 20, y); y += 4;
                g.DrawString("Firma Cajero(a)", fontRegular, Brushes.Black, new RectangleF(x, y, ancho, 15), centro);
                y += 35;
                g.DrawLine(Pens.Black, x + 20, y, ancho - 20, y); y += 4;
                g.DrawString("Firma Supervisor / Administrador", fontRegular, Brushes.Black, new RectangleF(x, y, ancho, 15), centro);
                y += 25;
            };

            string printerName = DatabaseHelper.GetConfiguracion("Impresora_Nombre");
            string directa = DatabaseHelper.GetConfiguracion("Impresora_Directa");

            if (!string.IsNullOrEmpty(printerName))
            {
                pd.PrinterSettings.PrinterName = printerName;
            }

            if (directa == "1" && pd.PrinterSettings.IsValid)
            {
                try
                {
                    pd.Print();
                    return;
                }
                catch { }
            }

            PrintPreviewDialog previewDialog = new PrintPreviewDialog
            {
                Document = pd,
                Width = 420,
                Height = 650,
                StartPosition = FormStartPosition.CenterScreen
            };
            previewDialog.ShowDialog();
        }

        private static TurnoCaja MapearTurno(DataRow r)
        {
            return new TurnoCaja
            {
                IdTurno = Convert.ToInt32(r["IdTurno"]),
                IdUsuario = Convert.ToInt32(r["IdUsuario"]),
                NombreUsuario = r["NombreUsuario"].ToString(),
                FechaApertura = Convert.ToDateTime(r["FechaApertura"]),
                FechaCierre = r["FechaCierre"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r["FechaCierre"]) : null,
                MontoInicial = Convert.ToDecimal(r["MontoInicial"]),
                TotalVentasEfectivo = Convert.ToDecimal(r["TotalVentasEfectivo"]),
                TotalVentasTarjeta = Convert.ToDecimal(r["TotalVentasTarjeta"]),
                TotalVentasTransferencia = Convert.ToDecimal(r["TotalVentasTransferencia"]),
                TotalIngresos = Convert.ToDecimal(r["TotalIngresos"]),
                TotalEgresos = Convert.ToDecimal(r["TotalEgresos"]),
                EfectivoEsperado = Convert.ToDecimal(r["EfectivoEsperado"]),
                EfectivoReal = r["EfectivoReal"] != DBNull.Value ? (decimal?)Convert.ToDecimal(r["EfectivoReal"]) : null,
                Diferencia = Convert.ToDecimal(r["Diferencia"]),
                Estado = r["Estado"].ToString(),
                Observaciones = r["Observaciones"] != DBNull.Value ? r["Observaciones"].ToString() : ""
            };
        }
    }
}
