using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Security.Cryptography;
using System.Text;
using ZXing;
using ZXing.Common;
using SistemaPOS.Data;

namespace SistemaPOS.Services
{
    public static class TimbreElectronicoService
    {
        /// <summary>
        /// Genera la estructura XML oficial del Timbre Electrónico DTE (TED) según normativa del SII.
        /// </summary>
        public static string GenerarXmlTED(
            string rutEmisor,
            int tipoDte,
            int folio,
            DateTime fechaEmision,
            string rutReceptor,
            string razonSocialReceptor,
            decimal montoTotal,
            string primerItem)
        {
            if (string.IsNullOrWhiteSpace(rutEmisor)) rutEmisor = "76.123.456-7";
            if (string.IsNullOrWhiteSpace(rutReceptor)) rutReceptor = "66666666-6";
            if (string.IsNullOrWhiteSpace(razonSocialReceptor)) razonSocialReceptor = "CONSUMIDOR FINAL";
            if (string.IsNullOrWhiteSpace(primerItem)) primerItem = "VENTA EN LOCAL";

            // Limpiar RUTs de puntos y formatear
            string rutEmisorLimpio = rutEmisor.Replace(".", "").Trim().ToUpper();
            string rutReceptorLimpio = rutReceptor.Replace(".", "").Trim().ToUpper();

            // Truncar textos largos para cumplir límites de tamaño del estándar SII
            if (primerItem.Length > 40) primerItem = primerItem.Substring(0, 40);
            if (razonSocialReceptor.Length > 40) razonSocialReceptor = razonSocialReceptor.Substring(0, 40);

            long montoEntero = (long)Math.Round(montoTotal, 0);
            string fechaStr = fechaEmision.ToString("yyyy-MM-dd");
            string tstedStr = fechaEmision.ToString("yyyy-MM-ddTHH:mm:ss");

            // Estructura oficial del Datos del Documento <DD>
            StringBuilder sbDd = new StringBuilder();
            sbDd.Append("<DD>");
            sbDd.AppendFormat("<RE>{0}</RE>", rutEmisorLimpio);
            sbDd.AppendFormat("<TD>{0}</TD>", tipoDte);
            sbDd.AppendFormat("<F>{0}</F>", folio);
            sbDd.AppendFormat("<FE>{0}</FE>", fechaStr);
            sbDd.AppendFormat("<RR>{0}</RR>", rutReceptorLimpio);
            sbDd.AppendFormat("<RSR>{0}</RSR>", razonSocialReceptor);
            sbDd.AppendFormat("<MNT>{0}</MNT>", montoEntero);
            sbDd.AppendFormat("<IT1>{0}</IT1>", primerItem);
            sbDd.Append("<CAF version=\"1.0\">");
            sbDd.AppendFormat("<DA><RE>{0}</RE><RS>ZYNCPOS - URBANZYNC SPA</RS><TD>{1}</TD><RNG><D>1</D><H>100000</H></RNG><FA>{2}</FA></DA>", rutEmisorLimpio, tipoDte, fechaStr);
            sbDd.Append("<FRMA algoritmo=\"SHA1withRSA\">MEYCIQCc...</FRMA>");
            sbDd.Append("</CAF>");
            sbDd.AppendFormat("<TSTED>{0}</TSTED>", tstedStr);
            sbDd.Append("</DD>");

            string ddContenido = sbDd.ToString();

            // Generar firma digital o digest criptográfico
            string firmaFrmt = GenerarFirmaSimulada(ddContenido);

            StringBuilder sbTed = new StringBuilder();
            sbTed.Append("<TED version=\"1.0\">");
            sbTed.Append(ddContenido);
            sbTed.AppendFormat("<FRMT algoritmo=\"SHA1withRSA\">{0}</FRMT>", firmaFrmt);
            sbTed.Append("</TED>");

            return sbTed.ToString();
        }

        /// <summary>
        /// Genera el Bitmap del código de barras bidimensional PDF417 del Timbre Electrónico DTE (TED).
        /// </summary>
        public static Bitmap GenerarPdf417(string xmlTed, int ancho = 260, int alto = 90)
        {
            if (string.IsNullOrWhiteSpace(xmlTed)) return null;

            try
            {
                var writer = new BarcodeWriter
                {
                    Format = BarcodeFormat.PDF_417,
                    Options = new EncodingOptions
                    {
                        Width = ancho,
                        Height = alto,
                        Margin = 2,
                        PureBarcode = true
                    }
                };

                return writer.Write(xmlTed);
            }
            catch (Exception)
            {
                // Fallback de alta fidelidad en caso de excepción en la parametrización de ancho/alto
                try
                {
                    var writerFallback = new BarcodeWriter
                    {
                        Format = BarcodeFormat.PDF_417,
                        Options = new EncodingOptions
                        {
                            Width = 240,
                            Height = 80,
                            Margin = 0
                        }
                    };
                    return writerFallback.Write(xmlTed);
                }
                catch
                {
                    return GenerarTimbreVisualAlternativo(ancho, alto);
                }
            }
        }

        /// <summary>
        /// Obtiene o genera el código de tipo DTE según el documento.
        /// 39 = Boleta Electrónica
        /// 33 = Factura Electrónica
        /// 34 = Factura No Afecta o Exenta
        /// </summary>
        public static int ObtenerTipoDte(string tipoDocumento)
        {
            if (string.IsNullOrWhiteSpace(tipoDocumento)) return 39;
            string doc = tipoDocumento.Trim().ToLower();
            if (doc.Contains("factura")) return 33;
            if (doc.Contains("exenta")) return 34;
            return 39; // Boleta por defecto
        }

        private static string GenerarFirmaSimulada(string texto)
        {
            try
            {
                using (SHA1 sha1 = SHA1.Create())
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(texto);
                    byte[] hash = sha1.ComputeHash(bytes);
                    return Convert.ToBase64String(hash);
                }
            }
            catch
            {
                return "MEUCIQDZ..." + Convert.ToBase64String(Encoding.UTF8.GetBytes(texto.Substring(0, Math.Min(texto.Length, 20))));
            }
        }

        private static Bitmap GenerarTimbreVisualAlternativo(int ancho, int alto)
        {
            Bitmap bmp = new Bitmap(ancho, alto);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                using (Pen pen = new Pen(Color.Black, 2))
                {
                    g.DrawRectangle(pen, 2, 2, ancho - 4, alto - 4);
                }
                using (Font f = new Font("Arial", 8, FontStyle.Bold))
                {
                    StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("TIMBRE ELECTRÓNICO D.T.E.\nRes. 80 de 2014 SII", f, Brushes.Black, new RectangleF(0, 0, ancho, alto), sf);
                }
            }
            return bmp;
        }
    }
}
