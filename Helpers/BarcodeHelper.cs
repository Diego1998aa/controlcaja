using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Threading;
using ZXing;
using ZXing.Common;

namespace SistemaPOS.Helpers
{
    public class BarcodeScanResult
    {
        public string Text { get; set; }
        public BarcodeFormat Format { get; set; }
        public DateTime Timestamp { get; set; }
        public long ElapsedMilliseconds { get; set; }
        public string StrategyUsed { get; set; }
    }

    public static class BarcodeHelper
    {
        private static readonly object readerLock = new object();
        private static readonly BarcodeReader ReaderHybrid;
        private static readonly BarcodeReader ReaderGlobal;

        static BarcodeHelper()
        {
            var options = new DecodingOptions
            {
                TryHarder = true,
                TryInverted = true,
                PureBarcode = false,
                PossibleFormats = new List<BarcodeFormat>
                {
                    BarcodeFormat.EAN_13,
                    BarcodeFormat.EAN_8,
                    BarcodeFormat.UPC_A,
                    BarcodeFormat.UPC_E,
                    BarcodeFormat.CODE_128,
                    BarcodeFormat.CODE_39,
                    BarcodeFormat.CODE_93,
                    BarcodeFormat.ITF,
                    BarcodeFormat.CODABAR,
                    BarcodeFormat.QR_CODE,
                    BarcodeFormat.DATA_MATRIX
                }
            };

            // Lector 1: Con HybridBinarizer (excelente para contrastes locales)
            ReaderHybrid = new BarcodeReader
            {
                AutoRotate = true,
                Options = options
            };

            // Lector 2: Con GlobalHistogramBinarizer (excelente para rescatar códigos con iluminación tenue o sombras)
            ReaderGlobal = new BarcodeReader(null, null, ls => new GlobalHistogramBinarizer(ls))
            {
                AutoRotate = true,
                Options = options
            };
        }

        /// <summary>
        /// Decodifica un código de barras o QR utilizando un motor multi-estrategia adaptativo
        /// optimizado específicamente para cámaras web de laptop y condiciones reales de iluminación.
        /// </summary>
        public static BarcodeScanResult Decodificar(Bitmap bitmap, Rectangle? roi = null)
        {
            if (bitmap == null) return null;

            var sw = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                lock (readerLock)
                {
                    Result result = null;
                    string estrategia = "";

                    // ═══════════════════════════════════════════════════════════
                    // ESTRATEGIA 1 & 2: ZONA CENTRAL DE ENFOQUE (ROI)
                    // Si se especifica una zona o se toma el tercio central,
                    // se elimina el 75% del ruido visual del fondo (habitación, ropa, etc.)
                    // ═══════════════════════════════════════════════════════════
                    Rectangle targetRoi = roi.HasValue
                        ? roi.Value
                        : ObtenerRoiPredeterminado(bitmap.Width, bitmap.Height);

                    if (targetRoi.Width > 40 && targetRoi.Height > 40 &&
                        targetRoi.Right <= bitmap.Width && targetRoi.Bottom <= bitmap.Height)
                    {
                        using (Bitmap cropBmp = bitmap.Clone(targetRoi, bitmap.PixelFormat))
                        {
                            // Pase 1A: Recorte directo con HybridBinarizer (ultra-rápido: ~8-15 ms)
                            result = ReaderHybrid.Decode(cropBmp);
                            if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                            {
                                estrategia = "ROI Central (Híbrido)";
                                goto FIN;
                            }

                            // Pase 1B: Recorte directo con GlobalHistogramBinarizer (rescata sombras)
                            result = ReaderGlobal.Decode(cropBmp);
                            if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                            {
                                estrategia = "ROI Central (Global)";
                                goto FIN;
                            }

                            // Pase 2: Super-muestreo / Zoom 1.6x de la zona central
                            // Clave para cámaras de laptop de foco fijo: permite al usuario sostener
                            // el producto a 20-25 cm donde la lente enfoca nítido, engrosando las barras.
                            using (Bitmap scaledBmp = EscalarBitmap(cropBmp, 1.6f))
                            {
                                result = ReaderHybrid.Decode(scaledBmp);
                                if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                                {
                                    estrategia = "ROI Super-Muestreo (1.6x)";
                                    goto FIN;
                                }

                                result = ReaderGlobal.Decode(scaledBmp);
                                if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                                {
                                    estrategia = "ROI Super-Muestreo (Global)";
                                    goto FIN;
                                }
                            }

                            // Pase 3: Realce de contraste sobre la zona central (estiramiento de luminosidad)
                            using (Bitmap contrastBmp = RealzarContraste(cropBmp, 1.7f, -0.05f))
                            {
                                result = ReaderHybrid.Decode(contrastBmp);
                                if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                                {
                                    estrategia = "ROI Contraste Realzado";
                                    goto FIN;
                                }

                                result = ReaderGlobal.Decode(contrastBmp);
                                if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                                {
                                    estrategia = "ROI Contraste + Global";
                                    goto FIN;
                                }
                            }

                            // Pase 4: Filtro de nitidez (Sharpening) para cámaras de foco fijo / levemente borrosas
                            using (Bitmap sharpBmp = AplicarNitidez(cropBmp))
                            {
                                result = ReaderHybrid.Decode(sharpBmp);
                                if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                                {
                                    estrategia = "ROI Nitidez (Sharpen)";
                                    goto FIN;
                                }

                                result = ReaderGlobal.Decode(sharpBmp);
                                if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                                {
                                    estrategia = "ROI Nitidez + Global";
                                    goto FIN;
                                }
                            }

                            // Pase 5: Espejo horizontal (para webcams que entregan imagen invertida)
                            using (Bitmap flipBmp = (Bitmap)cropBmp.Clone())
                            {
                                flipBmp.RotateFlip(RotateFlipType.RotateNoneFlipX);
                                result = ReaderHybrid.Decode(flipBmp);
                                if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                                {
                                    estrategia = "ROI Espejo Horizontal";
                                    goto FIN;
                                }
                            }
                        }
                    }

                    // ═══════════════════════════════════════════════════════════
                    // ESTRATEGIA 3: MARCO COMPLETO (FALLBACK)
                    // Por si el usuario sostuvo el producto en un borde o fuera del cuadro central.
                    // ═══════════════════════════════════════════════════════════
                    result = ReaderHybrid.Decode(bitmap);
                    if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                    {
                        estrategia = "Marco Completo (Híbrido)";
                        goto FIN;
                    }

                    result = ReaderGlobal.Decode(bitmap);
                    if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                    {
                        estrategia = "Marco Completo (Global)";
                        goto FIN;
                    }

                FIN:
                    sw.Stop();
                    if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                    {
                        return new BarcodeScanResult
                        {
                            Text = result.Text.Trim(),
                            Format = result.BarcodeFormat,
                            Timestamp = DateTime.Now,
                            ElapsedMilliseconds = sw.ElapsedMilliseconds,
                            StrategyUsed = estrategia
                        };
                    }
                }
            }
            catch
            {
                // Silenciar excepciones en frames corruptos
            }

            return null;
        }

        private static Rectangle ObtenerRoiPredeterminado(int w, int h)
        {
            int rw = (int)(w * 0.70);
            int rh = (int)(h * 0.60);
            int rx = (w - rw) / 2;
            int ry = (h - rh) / 2;
            return new Rectangle(rx, ry, rw, rh);
        }

        private static Bitmap EscalarBitmap(Bitmap src, float factor)
        {
            int nw = Math.Max(10, (int)(src.Width * factor));
            int nh = Math.Max(10, (int)(src.Height * factor));

            Bitmap dest = new Bitmap(nw, nh, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(dest))
            {
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(src, 0, 0, nw, nh);
            }
            return dest;
        }

        private static Bitmap AplicarNitidez(Bitmap src)
        {
            // Filtro Unsharp / Laplaciano suave 3x3 usando LockBits para máxima velocidad
            int w = src.Width;
            int h = src.Height;
            Bitmap rgbSrc = src.PixelFormat == PixelFormat.Format24bppRgb
                ? src
                : src.Clone(new Rectangle(0, 0, w, h), PixelFormat.Format24bppRgb);

            Bitmap dest = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            BitmapData srcData = rgbSrc.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            BitmapData dstData = dest.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);

            try
            {
                int stride = srcData.Stride;
                int bytes = stride * h;
                byte[] srcBuf = new byte[bytes];
                byte[] dstBuf = new byte[bytes];

                System.Runtime.InteropServices.Marshal.Copy(srcData.Scan0, srcBuf, 0, bytes);
                Buffer.BlockCopy(srcBuf, 0, dstBuf, 0, bytes);

                // Kernel: [ 0 -1  0; -1  5 -1; 0 -1  0 ]
                for (int y = 1; y < h - 1; y++)
                {
                    int row = y * stride;
                    int rowUp = (y - 1) * stride;
                    int rowDn = (y + 1) * stride;
                    for (int x = 1; x < w - 1; x++)
                    {
                        int idx = row + x * 3;
                        for (int c = 0; c < 3; c++)
                        {
                            int val = 5 * srcBuf[idx + c]
                                    - srcBuf[rowUp + x * 3 + c]
                                    - srcBuf[rowDn + x * 3 + c]
                                    - srcBuf[idx - 3 + c]
                                    - srcBuf[idx + 3 + c];
                            if (val < 0) val = 0;
                            else if (val > 255) val = 255;
                            dstBuf[idx + c] = (byte)val;
                        }
                    }
                }

                System.Runtime.InteropServices.Marshal.Copy(dstBuf, 0, dstData.Scan0, bytes);
            }
            finally
            {
                rgbSrc.UnlockBits(srcData);
                dest.UnlockBits(dstData);
                if (!ReferenceEquals(rgbSrc, src)) rgbSrc.Dispose();
            }

            return dest;
        }

        public static Bitmap RealzarContraste(Bitmap src, float contraste = 1.6f, float brillo = -0.05f)
        {
            Bitmap dest = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(dest))
            {
                float c = contraste;
                float b = brillo;

                ColorMatrix cm = new ColorMatrix(new float[][]
                {
                    new float[] { c, 0, 0, 0, 0 },
                    new float[] { 0, c, 0, 0, 0 },
                    new float[] { 0, 0, c, 0, 0 },
                    new float[] { 0, 0, 0, 1, 0 },
                    new float[] { b, b, b, 0, 1 }
                });

                using (ImageAttributes ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height),
                        0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
            }
            return dest;
        }

        /// <summary>
        /// Genera una imagen de código de barras o QR lista para visualizar o imprimir.
        /// </summary>
        public static Bitmap GenerarCodigoBarras(string texto, BarcodeFormat formato = BarcodeFormat.CODE_128, int ancho = 320, int alto = 110)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;

            try
            {
                var writer = new BarcodeWriter
                {
                    Format = formato,
                    Options = new EncodingOptions
                    {
                        Width = ancho,
                        Height = alto,
                        Margin = 6,
                        PureBarcode = false
                    }
                };

                return writer.Write(texto.Trim());
            }
            catch
            {
                if (formato != BarcodeFormat.CODE_128)
                {
                    try
                    {
                        var fallbackWriter = new BarcodeWriter
                        {
                            Format = BarcodeFormat.CODE_128,
                            Options = new EncodingOptions
                            {
                                Width = ancho,
                                Height = alto,
                                Margin = 6
                            }
                        };
                        return fallbackWriter.Write(texto.Trim());
                    }
                    catch
                    {
                        return null;
                    }
                }
                return null;
            }
        }

        /// <summary>
        /// Genera un código EAN-13 válido (13 dígitos con dígito verificador estándar internacional).
        /// Utiliza el prefijo interno de tienda '200'.
        /// </summary>
        public static string GenerarEan13Aleatorio()
        {
            var rnd = new Random();
            string base12 = "200" + rnd.Next(100000000, 999999999).ToString();
            int checkDigit = CalcularDigitoVerificadorEan13(base12);
            return base12 + checkDigit.ToString();
        }

        /// <summary>
        /// Calcula el dígito verificador oficial según el algoritmo estándar GS1 EAN-13.
        /// </summary>
        public static int CalcularDigitoVerificadorEan13(string doceDigitos)
        {
            if (string.IsNullOrEmpty(doceDigitos) || doceDigitos.Length < 12)
                return 0;

            int sumImpares = 0;
            int sumPares = 0;

            for (int i = 0; i < 12; i++)
            {
                int digito = doceDigitos[i] - '0';
                if (digito < 0 || digito > 9) digito = 0;

                if (i % 2 == 0)
                    sumImpares += digito;
                else
                    sumPares += digito * 3;
            }

            int total = sumImpares + sumPares;
            int modulo = total % 10;
            return modulo == 0 ? 0 : 10 - modulo;
        }

        /// <summary>
        /// Valida si una cadena de 13 dígitos es un EAN-13 matemáticamente correcto.
        /// </summary>
        public static bool EsEan13Valido(string codigo)
        {
            if (string.IsNullOrEmpty(codigo) || codigo.Length != 13) return false;
            foreach (char c in codigo)
            {
                if (!char.IsDigit(c)) return false;
            }

            string base12 = codigo.Substring(0, 12);
            int digitoEsperado = CalcularDigitoVerificadorEan13(base12);
            int digitoActual = codigo[12] - '0';
            return digitoEsperado == digitoActual;
        }

        public class PesableBarcodeResult
        {
            public bool EsPesable { get; set; }
            public string Plu { get; set; }
            public decimal PesoKg { get; set; }
            public decimal PrecioClp { get; set; }
            public string Modo { get; set; }
            public string CodigoOriginal { get; set; }
        }

        public static bool EsPrefijoPesable(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo) || codigo.Length != 13) return false;
            string prefijo = codigo.Substring(0, 2);
            string prefijosConf = SistemaPOS.Data.DatabaseHelper.GetConfiguracion("Balanza_PrefijosPesables");
            if (string.IsNullOrWhiteSpace(prefijosConf))
                prefijosConf = "20,21,22,23,24,25,26,27,28,29";

            foreach (var p in prefijosConf.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(p.Trim(), prefijo, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Parsea un código EAN-13 de balanza (ej. Impotec 4613):
        /// [2 dígitos prefijo 20-29][5 dígitos PLU][5 dígitos peso en gramos o precio CLP][1 dígito verificador].
        /// </summary>
        public static PesableBarcodeResult ParsearEan13Pesable(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return null;
            codigo = codigo.Trim();
            if (codigo.Length != 13) return null;
            foreach (char c in codigo)
            {
                if (!char.IsDigit(c)) return null;
            }

            if (!EsPrefijoPesable(codigo)) return null;
            if (!EsEan13Valido(codigo)) return null;

            string plu = codigo.Substring(2, 5);
            string valorStr = codigo.Substring(7, 5);
            int valorInt;
            if (!int.TryParse(valorStr, out valorInt) || valorInt <= 0) return null;

            string modo = SistemaPOS.Data.DatabaseHelper.GetConfiguracion("Balanza_Modo");
            if (string.IsNullOrWhiteSpace(modo)) modo = "Peso";

            var res = new PesableBarcodeResult
            {
                EsPesable = true,
                Plu = plu,
                Modo = modo,
                CodigoOriginal = codigo
            };

            if (string.Equals(modo, "Precio", StringComparison.OrdinalIgnoreCase))
            {
                res.PrecioClp = valorInt;
            }
            else
            {
                res.PesoKg = valorInt / 1000m;
            }

            return res;
        }

        /// <summary>
        /// Emite un sonido de confirmación de lectura de alta fidelidad estilo caja registradora.
        /// </summary>
        public static void ReproducirBeepExito()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Console.Beep(2400, 80);
                }
                catch
                {
                    try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
                }
            });
        }

        /// <summary>
        /// Emite un tono suave de advertencia cuando un producto no existe o está sin stock.
        /// </summary>
        public static void ReproducirSonidoError()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Console.Beep(850, 160);
                }
                catch
                {
                    try { System.Media.SystemSounds.Hand.Play(); } catch { }
                }
            });
        }
    }
}
