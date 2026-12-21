using System;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Helpers;

namespace SistemaPOS.Services
{
    public static class TicketPrinterService
    {
        /// <summary>
        /// Imprime o previsualiza el ticket térmico oficial de una venta ya registrada.
        /// </summary>
        public static void ImprimirVenta(int idVenta, bool esReimpresion = true, bool mostrarVistaPrevia = false, IWin32Window parent = null)
        {
            DataRow venta = VentaService.ObtenerVentaPorId(idVenta);
            if (venta == null)
            {
                throw new InvalidOperationException(string.Format("No se encontró la venta con folio #{0}.", idVenta));
            }

            DataTable detalleItems = VentaService.ObtenerDetalleProductosVenta(idVenta);

            PrintDocument pd = new PrintDocument();
            string nombreImpresora = DatabaseHelper.GetConfiguracion("Impresora_Nombre");
            if (!string.IsNullOrWhiteSpace(nombreImpresora))
            {
                pd.PrinterSettings.PrinterName = nombreImpresora;
            }

            // Datos de la empresa
            string nombreEmpresa = DatabaseHelper.GetConfiguracion("NombreEmpresa");
            string rutEmpresa = DatabaseHelper.GetConfiguracion("RUT");
            string direccionEmpresa = DatabaseHelper.GetConfiguracion("Direccion");
            string telefonoEmpresa = DatabaseHelper.GetConfiguracion("Telefono");
            string giroEmpresa = DatabaseHelper.GetConfiguracion("Giro");
            string piePagina = DatabaseHelper.GetConfiguracion("Ticket_PieDePagina");

            if (string.IsNullOrWhiteSpace(nombreEmpresa)) nombreEmpresa = "ZYNCPOS - URBANZYNC SPA";
            if (string.IsNullOrWhiteSpace(rutEmpresa)) rutEmpresa = "76.123.456-7";

            // Datos de la venta
            DateTime fechaVenta = DateTime.Now;
            if (venta["FechaHora"] != DBNull.Value)
            {
                DateTime.TryParse(venta["FechaHora"].ToString(), out fechaVenta);
            }

            string tipoDocumento = venta["TipoDocumento"] != DBNull.Value ? venta["TipoDocumento"].ToString() : "Boleta";
            bool modoControlInterno = DatabaseHelper.EsModoControlInterno();
            string metodoPago = venta["MetodoPago"] != DBNull.Value ? venta["MetodoPago"].ToString() : "Efectivo";
            string cajero = venta["NombreCajero"] != DBNull.Value ? venta["NombreCajero"].ToString() : "Cajero";
            string puesto = (venta.Table.Columns.Contains("Puesto") && venta["Puesto"] != DBNull.Value) ? venta["Puesto"].ToString() : "";
            string estado = venta["Estado"] != DBNull.Value ? venta["Estado"].ToString() : "Completada";
            bool estaAnulada = estado == "Anulada";

            decimal subtotalNeto = venta["Subtotal"] != DBNull.Value ? Convert.ToDecimal(venta["Subtotal"]) : 0;
            decimal iva = venta["IVA"] != DBNull.Value ? Convert.ToDecimal(venta["IVA"]) : 0;
            decimal descuento = venta["Descuento"] != DBNull.Value ? Convert.ToDecimal(venta["Descuento"]) : 0;
            decimal total = venta["Total"] != DBNull.Value ? Convert.ToDecimal(venta["Total"]) : 0;
            decimal montoRecibido = venta["MontoRecibido"] != DBNull.Value ? Convert.ToDecimal(venta["MontoRecibido"]) : total;
            decimal cambio = venta["MontoCambio"] != DBNull.Value ? Convert.ToDecimal(venta["MontoCambio"]) : 0;

            string voucher = venta["NumeroVoucher"] != DBNull.Value ? venta["NumeroVoucher"].ToString() : "";
            string rutCliente = venta["RUTCliente"] != DBNull.Value ? venta["RUTCliente"].ToString() : "";
            string razonCliente = venta["RazonSocialCliente"] != DBNull.Value ? venta["RazonSocialCliente"].ToString() : "";
            string giroCliente = venta["GiroCliente"] != DBNull.Value ? venta["GiroCliente"].ToString() : "";
            string dirCliente = venta["DireccionCliente"] != DBNull.Value ? venta["DireccionCliente"].ToString() : "";
            string comunaCliente = venta["ComunaCliente"] != DBNull.Value ? venta["ComunaCliente"].ToString() : "";

            decimal montoEf = venta["MontoEfectivo"] != DBNull.Value ? Convert.ToDecimal(venta["MontoEfectivo"]) : 0;
            decimal montoTar = venta["MontoTarjeta"] != DBNull.Value ? Convert.ToDecimal(venta["MontoTarjeta"]) : 0;
            decimal montoTrans = venta["MontoTransferencia"] != DBNull.Value ? Convert.ToDecimal(venta["MontoTransferencia"]) : 0;
            string compTrans = venta["ComprobanteTransferencia"] != DBNull.Value ? venta["ComprobanteTransferencia"].ToString() : "";

            pd.PrintPage += (sender, e) =>
            {
                Graphics g = e.Graphics;
                Font fontSmall = new Font("Arial", 7);
                Font fontRegular = new Font("Arial", 8);
                Font fontBold = new Font("Arial", 8, FontStyle.Bold);
                Font fontHeader = new Font("Arial", 10, FontStyle.Bold);
                Font fontBox = new Font("Arial", 9.5f, FontStyle.Bold);
                Font fontBadge = new Font("Arial", 8.5f, FontStyle.Bold);

                int y = 8;
                int ancho = 280;
                int x = 5;

                StringFormat centro = new StringFormat { Alignment = StringAlignment.Center };
                StringFormat derecha = new StringFormat { Alignment = StringAlignment.Far };
                Pen pen = new Pen(Color.Black, 2);

                // ENCABEZADO DE REIMPRESIÓN O ANULACIÓN
                if (estaAnulada)
                {
                    Rectangle rectAnulada = new Rectangle(x + 5, y, ancho - 10, 22);
                    g.FillRectangle(Brushes.Black, rectAnulada);
                    g.DrawString("⚠️ VENTA ANULADA - SIN VALOR ⚠️", fontBadge, Brushes.White, new RectangleF(x + 5, y + 4, ancho - 10, 16), centro);
                    y += 28;
                }
                else if (esReimpresion)
                {
                    g.DrawString("*** REIMPRESIÓN DE COMPROBANTE ***", fontBold, Brushes.Black, new RectangleF(x, y, ancho, 14), centro);
                    y += 18;
                }

                if (modoControlInterno)
                {
                    // COMPROBANTE INTERNO (SIN SII)
                    g.DrawString("COMPROBANTE INTERNO", fontHeader, Brushes.Black, new RectangleF(x, y, ancho, 16), centro); y += 16;
                    g.DrawString(string.Format("N° {0:D6}", idVenta), fontBox, Brushes.Black, new RectangleF(x, y, ancho, 16), centro); y += 18;
                    g.DrawString("ESTE VOUCHER NO ES VÁLIDO COMO BOLETA", fontBold, Brushes.Black, new RectangleF(x, y, ancho, 24), centro); y += 26;

                    // DATOS DEL NEGOCIO
                    g.DrawString(nombreEmpresa, fontHeader, Brushes.Black, new RectangleF(x, y, ancho, 16), centro); y += 16;
                    if (!string.IsNullOrWhiteSpace(direccionEmpresa))
                    {
                        g.DrawString("Dirección: " + direccionEmpresa, fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 24)); y += 22;
                    }
                    if (!string.IsNullOrWhiteSpace(telefonoEmpresa))
                    {
                        g.DrawString("Tel: " + telefonoEmpresa, fontSmall, Brushes.Black, x, y); y += 13;
                    }

                    g.DrawLine(Pens.Gray, x, y, ancho, y); y += 6;

                    // DATOS DE LA VENTA
                    g.DrawString("Fecha/Hora: " + fechaVenta.ToString("dd/MM/yyyy HH:mm"), fontSmall, Brushes.Black, x, y); y += 12;
                    g.DrawString("Cajero(a): " + cajero, fontSmall, Brushes.Black, x, y); y += 12;
                    if (!string.IsNullOrWhiteSpace(puesto))
                    {
                        g.DrawString("Puesto: " + puesto, fontSmall, Brushes.Black, x, y); y += 12;
                    }
                }
                else
                {
                    // RECUADRO TRIBUTARIO SII
                    Rectangle rectBox = new Rectangle(x + 10, y, ancho - 20, 62);
                    g.DrawRectangle(pen, rectBox);

                    int yBox = y + 6;
                    g.DrawString(string.Format("R.U.T.: {0}", rutEmpresa), fontBox, Brushes.Black, new RectangleF(x, yBox, ancho, 16), centro); yBox += 16;
                    string tituloDoc = tipoDocumento == "Factura" ? "FACTURA ELECTRÓNICA" : "BOLETA ELECTRÓNICA";
                    g.DrawString(tituloDoc, fontBox, Brushes.Black, new RectangleF(x, yBox, ancho, 16), centro); yBox += 16;
                    g.DrawString(string.Format("Nº {0:D6}", idVenta), fontBox, Brushes.Black, new RectangleF(x, yBox, ancho, 16), centro);

                    y += 70;
                    g.DrawString("S.I.I. - SANTIAGO PONIENTE", fontBold, Brushes.Black, new RectangleF(x, y, ancho, 15), centro); y += 22;

                    // DATOS DEL EMISOR
                    g.DrawString(nombreEmpresa, fontHeader, Brushes.Black, x, y); y += 15;
                    if (!string.IsNullOrWhiteSpace(giroEmpresa))
                    {
                        g.DrawString(giroEmpresa, fontSmall, Brushes.Black, x, y); y += 13;
                    }
                    g.DrawString("Dirección: " + direccionEmpresa, fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 24)); y += 22;
                    if (!string.IsNullOrWhiteSpace(telefonoEmpresa))
                    {
                        g.DrawString("Tel: " + telefonoEmpresa, fontSmall, Brushes.Black, x, y); y += 13;
                    }

                    g.DrawLine(Pens.Gray, x, y, ancho, y); y += 6;

                    // DATOS DE LA VENTA
                    g.DrawString("Fecha emisión: " + fechaVenta.ToString("dd/MM/yyyy HH:mm"), fontSmall, Brushes.Black, x, y); y += 12;
                    g.DrawString("Cajero(a): " + cajero, fontSmall, Brushes.Black, x, y); y += 12;

                    // DATOS DEL RECEPTOR (FACTURA)
                    if (tipoDocumento == "Factura" && !string.IsNullOrWhiteSpace(rutCliente))
                    {
                        g.DrawLine(Pens.Black, x, y, ancho, y); y += 5;
                        g.DrawString("DATOS DEL RECEPTOR:", fontBold, Brushes.Black, x, y); y += 13;
                        g.DrawString("R.U.T.: " + rutCliente, fontBold, Brushes.Black, x, y); y += 12;
                        g.DrawString("Razón Social: " + razonCliente, fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 24)); y += 20;
                        if (!string.IsNullOrWhiteSpace(giroCliente))
                        {
                            g.DrawString("Giro: " + giroCliente, fontSmall, Brushes.Black, x, y); y += 12;
                        }
                        g.DrawString("Dirección: " + dirCliente + (string.IsNullOrWhiteSpace(comunaCliente) ? "" : ", " + comunaCliente), fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 24)); y += 20;
                    }
                }

                g.DrawLine(Pens.Black, x, y, ancho, y); y += 6;

                // ENCABEZADO DE PRODUCTOS
                g.DrawString("DESCRIPCIÓN", fontBold, Brushes.Black, x, y);
                g.DrawString("CANT", fontBold, Brushes.Black, x + 165, y);
                g.DrawString("TOTAL", fontBold, Brushes.Black, ancho - 5, y, derecha);
                y += 14;
                g.DrawLine(Pens.Black, x, y, ancho, y); y += 5;

                // ITEMS
                decimal subtotalCalculado = 0;
                foreach (DataRow row in detalleItems.Rows)
                {
                    string nom = row["Producto"].ToString();
                    if (nom.Length > 24) nom = nom.Substring(0, 24) + "...";
                    int cant = Convert.ToInt32(row["Cantidad"]);
                    decimal sub = Convert.ToDecimal(row["Subtotal"]);
                    subtotalCalculado += sub;

                    g.DrawString(nom, fontRegular, Brushes.Black, x, y);
                    g.DrawString(cant.ToString(), fontRegular, Brushes.Black, x + 172, y);
                    g.DrawString(sub.ToString("N0"), fontRegular, Brushes.Black, ancho - 5, y, derecha);
                    y += 13;
                }

                g.DrawLine(Pens.Black, x, y, ancho, y); y += 6;

                // TOTALES Y DESGLOSE TRIBUTARIO
                float xLbl = x + 130;
                float xVal = ancho - 5;

                if (descuento > 0)
                {
                    decimal subBruto = subtotalCalculado > 0 ? subtotalCalculado : total + descuento;
                    g.DrawString("SUBTOTAL BRUTO: $", fontRegular, Brushes.Black, xLbl, y, derecha);
                    g.DrawString(subBruto.ToString("N0"), fontRegular, Brushes.Black, xVal, y, derecha); y += 14;

                    g.DrawString("DESCUENTO: -$ ", fontRegular, Brushes.Black, xLbl, y, derecha);
                    g.DrawString(descuento.ToString("N0"), fontRegular, Brushes.Black, xVal, y, derecha); y += 14;
                }

                if (!modoControlInterno && tipoDocumento == "Factura")
                {
                    g.DrawString("MONTO NETO: $", fontRegular, Brushes.Black, xLbl, y, derecha);
                    g.DrawString(subtotalNeto.ToString("N0"), fontRegular, Brushes.Black, xVal, y, derecha); y += 14;

                    g.DrawString("I.V.A. (19%): $", fontRegular, Brushes.Black, xLbl, y, derecha);
                    g.DrawString(iva.ToString("N0"), fontRegular, Brushes.Black, xVal, y, derecha); y += 14;
                }

                g.DrawString("TOTAL A PAGAR: $", fontHeader, Brushes.Black, xLbl, y, derecha);
                g.DrawString(total.ToString("N0"), fontHeader, Brushes.Black, xVal, y, derecha); y += 20;

                if (!modoControlInterno && tipoDocumento == "Boleta")
                {
                    decimal ivaEstimado = iva > 0 ? iva : (total - Math.Round(total / 1.19m, 0));
                    g.DrawString(string.Format("El IVA de esta boleta es: ${0:N0}", ivaEstimado), fontSmall, Brushes.Black, xVal, y, derecha); y += 18;
                }

                g.DrawLine(Pens.Gray, x, y, ancho, y); y += 6;

                // DESGLOSE DEL PAGO
                g.DrawString("DETALLE DEL PAGO:", fontBold, Brushes.Black, x, y); y += 13;

                if (montoEf > 0 || montoTar > 0 || montoTrans > 0)
                {
                    if (montoEf > 0)
                    {
                        g.DrawString(string.Format("• Efectivo: ${0:N0}", montoEf), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                    if (montoTar > 0)
                    {
                        string ext = !string.IsNullOrWhiteSpace(voucher) ? " [Voucher: " + voucher + "]" : "";
                        g.DrawString(string.Format("• Tarjeta: ${0:N0}{1}", montoTar, ext), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                    if (montoTrans > 0)
                    {
                        string ext = !string.IsNullOrWhiteSpace(compTrans) ? " [Comp: " + compTrans + "]" : "";
                        g.DrawString(string.Format("• Transf.: ${0:N0}{1}", montoTrans, ext), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                    if (cambio > 0)
                    {
                        g.DrawString(string.Format("• VUELTO: ${0:N0}", cambio), fontBold, Brushes.Black, x, y); y += 13;
                    }
                }
                else
                {
                    g.DrawString(string.Format("• Forma de Pago: {0}", metodoPago), fontSmall, Brushes.Black, x, y); y += 12;
                    if (metodoPago == "Efectivo")
                    {
                        g.DrawString(string.Format("• Pagado: ${0:N0}  |  Vuelto: ${1:N0}", montoRecibido, cambio), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                    else if (!string.IsNullOrWhiteSpace(voucher))
                    {
                        g.DrawString(string.Format("• Voucher / Aut.: {0}", voucher), fontSmall, Brushes.Black, x, y); y += 12;
                    }
                }

                y += 10;
                g.DrawLine(Pens.Gray, x, y, ancho, y); y += 10;

                if (modoControlInterno)
                {
                    g.DrawString("ESTE VOUCHER NO ES VÁLIDO COMO BOLETA", fontBold, Brushes.Black, new RectangleF(x, y, ancho, 24), centro);
                    y += 26;
                }
                else
                {
                    // TIMBRE ELECTRÓNICO DTE OFICIAL SII (PDF417)
                    int tipoDte = TimbreElectronicoService.ObtenerTipoDte(tipoDocumento);
                    string primerItem = detalleItems.Rows.Count > 0 ? detalleItems.Rows[0]["Producto"].ToString() : "VENTA EN LOCAL";
                    string xmlTed = TimbreElectronicoService.GenerarXmlTED(rutEmpresa, tipoDte, idVenta, fechaVenta, rutCliente, razonCliente, total, primerItem);
                    Bitmap bmpTed = TimbreElectronicoService.GenerarPdf417(xmlTed, ancho - 30, 75);

                    g.DrawString("Timbre Electrónico D.T.E.", fontBold, Brushes.Black, new RectangleF(x, y, ancho, 14), centro); y += 14;
                    g.DrawString("Res. 80 de 2014 - Verifique documento: www.sii.cl", fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 14), centro); y += 18;

                    if (bmpTed != null)
                    {
                        int xBmp = x + (ancho - bmpTed.Width) / 2;
                        g.DrawImage(bmpTed, xBmp, y, bmpTed.Width, bmpTed.Height);
                        y += bmpTed.Height + 6;
                    }
                    else
                    {
                        g.FillRectangle(Brushes.Black, x + 35, y, ancho - 70, 24);
                        y += 30;
                    }

                    g.DrawString(string.Format("DTE Tipo: {0} ({1})  |  Folio: #{2:D6}", tipoDte, tipoDocumento, idVenta), fontSmall, Brushes.Black, new RectangleF(x, y, ancho, 14), centro);
                    y += 18;
                }

                // Pie de página personalizado
                if (!string.IsNullOrWhiteSpace(piePagina))
                {
                    g.DrawString(piePagina, fontSmall, Brushes.DarkSlateGray, new RectangleF(x, y, ancho, 28), centro);
                    y += 30;
                }
                else
                {
                    g.DrawString("¡GRACIAS POR SU COMPRA!", fontBold, Brushes.Black, new RectangleF(x, y, ancho, 14), centro);
                    y += 18;
                }

                e.HasMorePages = false;
            };

            if (mostrarVistaPrevia)
            {
                using (PrintPreviewDialog preview = new PrintPreviewDialog())
                {
                    preview.Document = pd;
                    preview.Text = string.Format("Vista Previa - Ticket Venta #{0}", idVenta);
                    preview.StartPosition = FormStartPosition.CenterParent;
                    preview.Width = 460;
                    preview.Height = 700;
                    if (parent != null) preview.ShowDialog(parent);
                    else preview.ShowDialog();
                }
            }
            else
            {
                pd.Print();
            }
        }

        /// <summary>
        /// Envía el pulso eléctrico ESC/POS (a través de la impresora térmica) para abrir
        /// automáticamente la gaveta / cajón de dinero conectado por cable RJ11.
        /// </summary>
        /// <param name="nombreImpresora">Nombre de la impresora de tickets. Si es null, lee la configuración guardada.</param>
        /// <param name="pin">Pin de la gaveta: 2 (estándar ESC/POS) o 5 (alternativo).</param>
        /// <returns>True si el comando fue enviado con éxito al spooler de la impresora.</returns>
        public static bool AbrirGaveta(string nombreImpresora = null, int? pin = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(nombreImpresora))
                {
                    nombreImpresora = DatabaseHelper.GetConfiguracion("Impresora_Nombre");
                }

                if (string.IsNullOrWhiteSpace(nombreImpresora))
                {
                    try
                    {
                        var ps = new PrinterSettings();
                        nombreImpresora = ps.PrinterName;
                    }
                    catch { }
                }

                if (string.IsNullOrWhiteSpace(nombreImpresora))
                    return false;

                if (!pin.HasValue)
                {
                    string cfgPin = DatabaseHelper.GetConfiguracion("Gaveta_Pin");
                    pin = (cfgPin == "5") ? 5 : 2;
                }

                byte pinByte = (byte)(pin.Value == 5 ? 0x01 : 0x00);

                // Secuencia ESC/POS estándar de apertura de gaveta:
                // ESC p m t1 t2 (27, 112, m, 25, 250)
                // m = 0 (Pin 2) o m = 1 (Pin 5)
                // t1 = 25 (pulso de 50ms)
                // t2 = 250 (espera de 500ms)
                byte[] pulsoEscPos = new byte[] { 0x1B, 0x70, pinByte, 0x19, 0xFA };

                return RawPrinterHelper.SendBytesToPrinter(nombreImpresora, pulsoEscPos);
            }
            catch
            {
                return false;
            }
        }
    }
}
