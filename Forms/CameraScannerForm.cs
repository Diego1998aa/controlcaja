using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using AForge.Video;
using AForge.Video.DirectShow;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class CameraScannerForm : Form
    {
        // Dispositivos y captura de video
        private FilterInfoCollection videoDevices;
        private VideoCaptureDevice videoSource;
        private volatile bool isDecoding = false;
        private string lastScannedCode = "";
        private DateTime lastScannedTime = DateTime.MinValue;

        // UI Controls
        private ComboBox cboCamaras;
        private PictureBox pbCamera;
        private Panel pnlResultado;
        private Label lblResultadoCodigo;
        private Label lblResultadoProducto;
        private Label lblResultadoDetalle;
        private Label lblEstadoCamara;
        private CheckBox chkContinuo;
        private TextBox txtManual;
        private Button btnZoom;
        private float zoomLevel = 1.0f;
        private bool espejoActivo = true;
        private DateTime ultimoFrameUI = DateTime.MinValue;
        private System.Windows.Forms.Timer tmrLaser;
        private int laserPos = 0;
        private bool laserBajar = true;
        private bool scanSuccessFlash = false;
        private System.Windows.Forms.Timer tmrFlashReset;

        // Propiedades públicas y eventos
        public string CodigoEscaneado { get; private set; }
        public Producto ProductoEncontrado { get; private set; }
        public bool ModoContinuo { get; set; }

        public event Action<string, Producto> BarcodeDetected;

        public CameraScannerForm(bool modoContinuo = false)
        {
            this.ModoContinuo = modoContinuo;
            InitializeComponent();
            ConfigurarTimers();
        }

        private void InitializeComponent()
        {
            this.Text = "Escáner de Código de Barras por Cámara";
            this.Size = new Size(860, 720);
            this.MinimumSize = new Size(740, 640);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.KeyPreview = true;
            this.KeyDown += CameraScannerForm_KeyDown;
            this.FormClosing += CameraScannerForm_FormClosing;

            // ══════════════════════════════════════════
            // HEADER BAR
            // ══════════════════════════════════════════
            Panel header = UITheme.CrearHeaderBar(
                "\U0001F4F7  Escáner de Productos por Cámara",
                "Apunte el código de barras o código QR hacia la cámara web"
            );

            // ══════════════════════════════════════════
            // BARRA SUPERIOR DE CONTROL DE CÁMARA
            // ══════════════════════════════════════════
            Panel pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.FromArgb(20, 26, 38),
                Padding = new Padding(12, 12, 12, 12)
            };

            Label lblCamara = new Label
            {
                Text = "\U0001F4F9 Cámara:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(10, 18),
                AutoSize = true
            };

            cboCamaras = new ComboBox
            {
                Location = new Point(85, 14),
                Width = 210,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9),
                BackColor = UITheme.PanelBackground,
                ForeColor = UITheme.TextPrimary,
                FlatStyle = FlatStyle.Flat
            };
            cboCamaras.SelectedIndexChanged += CboCamaras_SelectedIndexChanged;

            Button btnReintentar = new Button
            {
                Text = "\u21BB Recargar",
                Location = new Point(302, 12),
                Size = new Size(95, 34),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnReintentar, UITheme.SecondaryColor);
            btnReintentar.Click += (s, e) => CargarDispositivos();

            btnZoom = new Button
            {
                Text = "\U0001F50D Zoom: 1.0x",
                Location = new Point(404, 12),
                Size = new Size(122, 34),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnZoom, UITheme.PanelBorder);
            btnZoom.Click += (s, e) =>
            {
                if (zoomLevel == 1.0f) zoomLevel = 1.5f;
                else if (zoomLevel == 1.5f) zoomLevel = 2.0f;
                else zoomLevel = 1.0f;

                btnZoom.Text = string.Format("\U0001F50D Zoom: {0:0.0}x", zoomLevel);
                if (zoomLevel > 1.0f)
                    btnZoom.BackColor = Color.FromArgb(79, 70, 229);
                else
                    btnZoom.BackColor = Color.FromArgb(55, 65, 81);
            };

            Button btnEspejo = new Button
            {
                Text = "⇄ Espejo: ON",
                Location = new Point(532, 12),
                Size = new Size(106, 34),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnEspejo, Color.FromArgb(79, 70, 229));
            btnEspejo.Click += (s, e) =>
            {
                espejoActivo = !espejoActivo;
                btnEspejo.Text = espejoActivo ? "⇄ Espejo: ON" : "⇄ Espejo: OFF";
                btnEspejo.BackColor = espejoActivo ? Color.FromArgb(79, 70, 229) : Color.FromArgb(55, 65, 81);
            };

            lblEstadoCamara = new Label
            {
                Text = "\u25CF Iniciando...",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.WarningColor,
                Location = new Point(630, 18),
                AutoSize = true
            };

            chkContinuo = new CheckBox
            {
                Text = "Continuo",
                Checked = this.ModoContinuo,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(625, 18),
                AutoSize = true
            };
            chkContinuo.CheckedChanged += (s, e) => { this.ModoContinuo = chkContinuo.Checked; };

            Button btnProbador = new Button
            {
                Text = "\U0001F52C Calibrar",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(720, 12),
                Size = new Size(110, 34),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnProbador, Color.FromArgb(124, 58, 237));
            btnProbador.Click += (s, e) =>
            {
                DetenerCamara();
                using (var test = new ScannerTestForm())
                {
                    test.ShowDialog(this);
                }
                CargarDispositivos();
            };

            pnlTop.Controls.Add(lblCamara);
            pnlTop.Controls.Add(cboCamaras);
            pnlTop.Controls.Add(btnReintentar);
            pnlTop.Controls.Add(btnZoom);
            pnlTop.Controls.Add(btnEspejo);
            pnlTop.Controls.Add(lblEstadoCamara);
            pnlTop.Controls.Add(chkContinuo);
            pnlTop.Controls.Add(btnProbador);

            // ══════════════════════════════════════════
            // PANEL INFERIOR: RESULTADO Y ENTRADA MANUAL
            // ══════════════════════════════════════════
            Panel pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 145,
                BackColor = Color.FromArgb(17, 24, 39),
                Padding = new Padding(16, 8, 16, 10)
            };

            // Card informativa del último código detectado
            pnlResultado = new Panel
            {
                Dock = DockStyle.Top,
                Height = 78,
                BackColor = Color.FromArgb(31, 41, 55)
            };
            pnlResultado.Paint += PnlResultado_Paint;

            lblResultadoCodigo = new Label
            {
                Text = "Esperando código...",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(16, 8),
                AutoSize = true
            };

            lblResultadoProducto = new Label
            {
                Text = "Acerque el producto al centro del recuadro rojo/verde",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(16, 32),
                AutoSize = true
            };

            lblResultadoDetalle = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(16, 54),
                AutoSize = true
            };

            pnlResultado.Controls.Add(lblResultadoCodigo);
            pnlResultado.Controls.Add(lblResultadoProducto);
            pnlResultado.Controls.Add(lblResultadoDetalle);

            // Fila de Entrada Manual como alternativa de respaldo
            Panel pnlManual = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                BackColor = Color.Transparent
            };

            Label lblManual = new Label
            {
                Text = "O escribir código manual:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(6, 12),
                AutoSize = true
            };

            txtManual = new TextBox
            {
                Location = new Point(180, 8),
                Width = 260,
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = UITheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle
            };
            txtManual.KeyDown += TxtManual_KeyDown;

            Button btnManualAceptar = new Button
            {
                Text = "\u2714 Agregar",
                Location = new Point(450, 5),
                Size = new Size(115, 34),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnManualAceptar, UITheme.PrimaryColor);
            btnManualAceptar.Click += (s, e) => ProcesarEntradaManual();

            Button btnCerrar = new Button
            {
                Text = "✕ Cerrar (Esc)",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(660, 5),
                Size = new Size(125, 34),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnCerrar, UITheme.SecondaryColor);
            btnCerrar.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.CancelButton = btnCerrar;

            pnlManual.Controls.Add(lblManual);
            pnlManual.Controls.Add(txtManual);
            pnlManual.Controls.Add(btnManualAceptar);
            pnlManual.Controls.Add(btnCerrar);

            pnlBottom.Controls.Add(pnlResultado);
            pnlBottom.Controls.Add(pnlManual);

            // ══════════════════════════════════════════
            // VISOR CENTRAL DE LA CÁMARA CON GUÍA LÁSER
            // ══════════════════════════════════════════
            Panel pnlCentro = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                Padding = new Padding(0)
            };

            pbCamera = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(10, 14, 20)
            };
            pbCamera.Paint += PbCamera_Paint;

            pnlCentro.Controls.Add(pbCamera);

            // Ensamblar todo
            this.Controls.Add(pnlCentro);
            this.Controls.Add(pnlBottom);
            this.Controls.Add(pnlTop);
            this.Controls.Add(header);

            this.Load += CameraScannerForm_Load;
        }

        private void ConfigurarTimers()
        {
            // Timer para animar la línea láser de escaneo (30 FPS)
            tmrLaser = new System.Windows.Forms.Timer { Interval = 28 };
            tmrLaser.Tick += (s, e) =>
            {
                if (laserBajar)
                {
                    laserPos += 4;
                    if (laserPos > 180) laserBajar = false;
                }
                else
                {
                    laserPos -= 4;
                    if (laserPos < 0) laserBajar = true;
                }
                pbCamera.Invalidate();
            };

            // Timer para apagar el destello verde de éxito
            tmrFlashReset = new System.Windows.Forms.Timer { Interval = 500 };
            tmrFlashReset.Tick += (s, e) =>
            {
                scanSuccessFlash = false;
                tmrFlashReset.Stop();
                pbCamera.Invalidate();
            };
        }

        private void CameraScannerForm_Load(object sender, EventArgs e)
        {
            CargarDispositivos();
            tmrLaser.Start();
        }

        private void CargarDispositivos()
        {
            try
            {
                DetenerCamara();
                cboCamaras.Items.Clear();

                videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
                if (videoDevices.Count == 0)
                {
                    lblEstadoCamara.Text = "\u26A0 No se detectó cámara web";
                    lblEstadoCamara.ForeColor = UITheme.DangerColor;
                    cboCamaras.Items.Add("Sin cámaras disponibles");
                    cboCamaras.SelectedIndex = 0;
                    cboCamaras.Enabled = false;

                    lblResultadoProducto.Text = "No se detectó cámara conectada en el equipo.";
                    lblResultadoDetalle.Text = "Puede conectar una webcam USB o ingresar los códigos manualmente en la barra inferior.";
                    return;
                }

                cboCamaras.Enabled = true;
                foreach (FilterInfo dev in videoDevices)
                {
                    cboCamaras.Items.Add(dev.Name);
                }

                cboCamaras.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                lblEstadoCamara.Text = "\u26A0 Error al listar cámaras: " + ex.Message;
                lblEstadoCamara.ForeColor = UITheme.DangerColor;
            }
        }

        private void CboCamaras_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboCamaras.SelectedIndex >= 0 && videoDevices != null && cboCamaras.SelectedIndex < videoDevices.Count)
            {
                IniciarCamara(videoDevices[cboCamaras.SelectedIndex].MonikerString);
            }
        }

        private void IniciarCamara(string moniker)
        {
            try
            {
                DetenerCamara();

                videoSource = new VideoCaptureDevice(moniker);
                // Si la cámara soporta capacidades de resolución, preferir resolución nítida con >= 15 FPS
                if (videoSource.VideoCapabilities != null && videoSource.VideoCapabilities.Length > 0)
                {
                    var candidatas = videoSource.VideoCapabilities
                        .Where(c => c.AverageFrameRate >= 15)
                        .ToArray();
                    var pool = candidatas.Length > 0 ? candidatas : videoSource.VideoCapabilities;

                    var mejorCap = pool
                        .OrderBy(c => Math.Abs(c.FrameSize.Width - 1280))
                        .ThenByDescending(c => c.AverageFrameRate)
                        .FirstOrDefault();
                    if (mejorCap != null)
                        videoSource.VideoResolution = mejorCap;
                }

                videoSource.NewFrame += VideoSource_NewFrame;
                videoSource.Start();

                lblEstadoCamara.Text = "\u25CF Cámara Activa";
                lblEstadoCamara.ForeColor = UITheme.SuccessColor;
            }
            catch (Exception ex)
            {
                lblEstadoCamara.Text = "\u26A0 Error al iniciar: " + ex.Message;
                lblEstadoCamara.ForeColor = UITheme.DangerColor;
            }
        }

        private void VideoSource_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            try
            {
                if (eventArgs.Frame == null || this.IsDisposed) return;

                Bitmap raw = eventArgs.Frame;
                Bitmap displayFrame = null;
                Bitmap decodeFrame = null;

                bool pintarUI = (DateTime.Now - ultimoFrameUI).TotalMilliseconds >= 33;

                if (zoomLevel > 1.05f)
                {
                    int zw = (int)(raw.Width / zoomLevel);
                    int zh = (int)(raw.Height / zoomLevel);
                    int zx = (raw.Width - zw) / 2;
                    int zy = (raw.Height - zh) / 2;
                    Rectangle zRect = new Rectangle(zx, zy, zw, zh);

                    if (pintarUI) displayFrame = raw.Clone(zRect, raw.PixelFormat);
                    if (!isDecoding)
                        decodeFrame = raw.Clone(zRect, raw.PixelFormat);
                }
                else
                {
                    if (pintarUI) displayFrame = (Bitmap)raw.Clone();
                    if (!isDecoding)
                        decodeFrame = (Bitmap)raw.Clone();
                }

                // Aplicar espejo solo a la vista previa para que el cajero se oriente natural como en celular,
                // manteniendo el frame de decodificación en su orientación real para ZXing.
                if (espejoActivo && displayFrame != null)
                {
                    displayFrame.RotateFlip(RotateFlipType.RotateNoneFlipX);
                }

                if (displayFrame != null && !this.IsDisposed && this.IsHandleCreated)
                {
                    ultimoFrameUI = DateTime.Now;
                    this.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            if (this.IsDisposed || pbCamera.IsDisposed)
                            {
                                displayFrame?.Dispose();
                                return;
                            }
                            var viejo = pbCamera.Image;
                            pbCamera.Image = displayFrame;
                            if (viejo != null) viejo.Dispose();
                        }
                        catch
                        {
                            displayFrame?.Dispose();
                        }
                    }));
                }
                else
                {
                    displayFrame?.Dispose();
                }

                // 2. Si el decodificador no está ocupado, enviar copia independiente a ZXing
                if (decodeFrame != null)
                {
                    isDecoding = true;

                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try
                        {
                            var resultado = BarcodeHelper.Decodificar(decodeFrame);
                            if (resultado != null && !string.IsNullOrWhiteSpace(resultado.Text))
                            {
                                if (!this.IsDisposed && this.IsHandleCreated)
                                {
                                    this.BeginInvoke(new Action(() =>
                                    {
                                        if (!this.IsDisposed)
                                            ManejarCodigoDetectado(resultado.Text, resultado.Format.ToString(), resultado.StrategyUsed, resultado.ElapsedMilliseconds);
                                    }));
                                }
                            }
                        }
                        catch { }
                        finally
                        {
                            decodeFrame.Dispose(); // Liberar inmediatamente la copia de decodificación
                            isDecoding = false;
                        }
                    });
                }
            }
            catch { }
        }

        private void ManejarCodigoDetectado(string codigo, string formato, string estrategia = "", long ms = 0)
        {
            // Debounce / Cooldown: Evitar disparar el mismo código 30 veces seguidas por segundo
            if (codigo == lastScannedCode && (DateTime.Now - lastScannedTime).TotalSeconds < 1.3)
            {
                return;
            }

            lastScannedCode = codigo;
            lastScannedTime = DateTime.Now;

            // Feedback auditivo y visual inmediato
            BarcodeHelper.ReproducirBeepExito();
            scanSuccessFlash = true;
            tmrFlashReset.Stop();
            tmrFlashReset.Start();
            pbCamera.Invalidate();

            // Buscar en base de datos
            Producto prod = ProductoService.BuscarPorCodigo(codigo);
            this.CodigoEscaneado = codigo;
            this.ProductoEncontrado = prod;

            string infoEstrategia = string.IsNullOrEmpty(estrategia) ? "" : string.Format("  |  {0} ({1} ms)", estrategia, ms);

            // Actualizar tarjeta inferior
            lblResultadoCodigo.Text = string.Format("\u2705 {0} [{1}]{2}", codigo, formato, infoEstrategia);
            if (prod != null)
            {
                lblResultadoProducto.Text = prod.Nombre;
                lblResultadoDetalle.Text = string.Format("Precio: {0:C}  |  Stock: {1} uds.  |  Categoría: {2}",
                    prod.PrecioVenta, prod.StockActual, string.IsNullOrEmpty(prod.NombreCategoria) ? "General" : prod.NombreCategoria);
            }
            else
            {
                lblResultadoProducto.Text = "Producto no registrado en inventario";
                lblResultadoDetalle.Text = "El código fue leído exitosamente pero aún no está asignado a un producto.";
            }

            // Disparar evento a formularios suscriptores (ej. TerminalVentaForm)
            BarcodeDetected?.Invoke(codigo, prod);

            // Si es modo individual, esperar un instante breve para que el usuario vea el feedback y cerrar
            if (!this.ModoContinuo)
            {
                var tmrCerrar = new System.Windows.Forms.Timer { Interval = 380 };
                tmrCerrar.Tick += (s, e) =>
                {
                    tmrCerrar.Stop();
                    tmrCerrar.Dispose();
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                };
                tmrCerrar.Start();
            }
        }

        private void ProcesarEntradaManual()
        {
            string codigo = txtManual.Text.Trim();
            if (string.IsNullOrEmpty(codigo)) return;

            txtManual.Clear();
            ManejarCodigoDetectado(codigo, "Manual");
        }

        private void TxtManual_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                ProcesarEntradaManual();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void PbCamera_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int w = pbCamera.ClientSize.Width;
            int h = pbCamera.ClientSize.Height;

            if (w <= 0 || h <= 0) return;

            // Cuadro objetivo centrado para guiar el escaneo
            int boxW = Math.Min(440, (int)(w * 0.75));
            int boxH = Math.Min(220, (int)(h * 0.55));
            int boxX = (w - boxW) / 2;
            int boxY = (h - boxH) / 2;

            Rectangle rectBox = new Rectangle(boxX, boxY, boxW, boxH);

            // Máscara oscura semitransparente fuera del cuadro objetivo
            using (Region region = new Region(new Rectangle(0, 0, w, h)))
            {
                region.Exclude(rectBox);
                using (Brush maskBrush = new SolidBrush(Color.FromArgb(140, 0, 0, 0)))
                {
                    g.FillRegion(maskBrush, region);
                }
            }

            // Color del marco y esquinas: Verde neón en éxito, Cian/Turquesa en escaneo activo
            Color colorBorde = scanSuccessFlash ? Color.FromArgb(72, 187, 120) : Color.FromArgb(56, 178, 172);

            using (Pen borderPen = new Pen(Color.FromArgb(80, colorBorde), 2))
            {
                g.DrawRectangle(borderPen, rectBox);
            }

            // Esquinas resaltadas estilo escáner profesional
            int cornerLen = 28;
            using (Pen cornerPen = new Pen(colorBorde, 4))
            {
                // Superior izquierda
                g.DrawLine(cornerPen, boxX, boxY, boxX + cornerLen, boxY);
                g.DrawLine(cornerPen, boxX, boxY, boxX, boxY + cornerLen);

                // Superior derecha
                g.DrawLine(cornerPen, boxX + boxW, boxY, boxX + boxW - cornerLen, boxY);
                g.DrawLine(cornerPen, boxX + boxW, boxY, boxX + boxW, boxY + cornerLen);

                // Inferior izquierda
                g.DrawLine(cornerPen, boxX, boxY + boxH, boxX + cornerLen, boxY + boxH);
                g.DrawLine(cornerPen, boxX, boxY + boxH, boxX, boxY + boxH - cornerLen);

                // Inferior derecha
                g.DrawLine(cornerPen, boxX + boxW, boxY + boxH, boxX + boxW - cornerLen, boxY + boxH);
                g.DrawLine(cornerPen, boxX + boxW, boxY + boxH, boxX + boxW, boxY + boxH - cornerLen);
            }

            // Línea láser animada recorriendo el área de lectura
            int currentLaserY = boxY + (int)((laserPos / 180.0) * boxH);
            Color laserColor = scanSuccessFlash ? Color.FromArgb(200, 72, 187, 120) : Color.FromArgb(220, 239, 68, 68);

            using (Pen laserPen = new Pen(laserColor, 2))
            {
                g.DrawLine(laserPen, boxX + 6, currentLaserY, boxX + boxW - 6, currentLaserY);
            }

            // Banner superior de orientación de distancia (clave para cámaras de laptop con foco fijo)
            string tipDistancia = "💡 Mantenga el producto a 15–25 cm frente a la cámara (donde se vea nítido, no pegado al lente)";
            using (Font fTip = new Font("Segoe UI", 9, FontStyle.Regular))
            using (Brush bBg = new SolidBrush(Color.FromArgb(210, 15, 23, 42)))
            using (Brush bFg = new SolidBrush(Color.FromArgb(226, 232, 240)))
            {
                SizeF szTip = g.MeasureString(tipDistancia, fTip);
                int tipX = (w - (int)szTip.Width) / 2 - 12;
                int tipY = 12;
                Rectangle rTip = new Rectangle(tipX, tipY, (int)szTip.Width + 24, 24);
                g.FillRectangle(bBg, rTip);
                using (Pen pBorder = new Pen(Color.FromArgb(100, 99, 102, 241), 1))
                    g.DrawRectangle(pBorder, rTip);
                g.DrawString(tipDistancia, fTip, bFg, tipX + 12, tipY + 4);
            }

            // Badge de Zoom si está activo
            if (zoomLevel > 1.05f)
            {
                string txtZoom = string.Format("\U0001F50D ZOOM {0:0.0}x ACTIVO", zoomLevel);
                using (Font fZ = new Font("Segoe UI", 8, FontStyle.Bold))
                using (Brush bZBg = new SolidBrush(Color.FromArgb(220, 79, 70, 229)))
                using (Brush bZFg = new SolidBrush(Color.White))
                {
                    SizeF szZ = g.MeasureString(txtZoom, fZ);
                    Rectangle rZ = new Rectangle(w - (int)szZ.Width - 24, 12, (int)szZ.Width + 14, 24);
                    g.FillRectangle(bZBg, rZ);
                    g.DrawString(txtZoom, fZ, bZFg, rZ.X + 7, rZ.Y + 4);
                }
            }

            // Texto guía sobre el área
            string guiaTexto = scanSuccessFlash ? "¡CÓDIGO DETECTADO!" : "Alinee el código de barras dentro del recuadro";
            using (Font f = new Font("Segoe UI", 10, FontStyle.Bold))
            using (Brush b = new SolidBrush(colorBorde))
            {
                SizeF sz = g.MeasureString(guiaTexto, f);
                g.DrawString(guiaTexto, f, b, (w - sz.Width) / 2, boxY - 26);
            }

            // Texto secundario debajo del área
            string consejoInferior = "Consejo: Si el código es pequeño, use el botón superior [🔍 Zoom] para ampliarlo";
            using (Font fSub = new Font("Segoe UI", 8, FontStyle.Regular))
            using (Brush bSub = new SolidBrush(Color.FromArgb(160, 203, 213, 225)))
            {
                SizeF szSub = g.MeasureString(consejoInferior, fSub);
                g.DrawString(consejoInferior, fSub, bSub, (w - szSub.Width) / 2, boxY + boxH + 8);
            }
        }

        private void PnlResultado_Paint(object sender, PaintEventArgs e)
        {
            Color borderColor = scanSuccessFlash ? UITheme.SuccessColor : UITheme.BorderColor;
            using (Pen p = new Pen(borderColor, 1))
            {
                e.Graphics.DrawRectangle(p, 0, 0, pnlResultado.Width - 1, pnlResultado.Height - 1);
            }
        }

        private void DetenerCamara()
        {
            try
            {
                if (videoSource != null)
                {
                    videoSource.NewFrame -= VideoSource_NewFrame;
                    if (videoSource.IsRunning)
                    {
                        videoSource.SignalToStop();
                        videoSource.WaitForStop();
                    }
                    videoSource = null;
                }
            }
            catch { }
        }

        private void CameraScannerForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            }
        }

        private void CameraScannerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            tmrLaser?.Stop();
            tmrLaser?.Dispose();
            tmrFlashReset?.Stop();
            tmrFlashReset?.Dispose();
            DetenerCamara();

            if (pbCamera.Image != null)
            {
                pbCamera.Image.Dispose();
                pbCamera.Image = null;
            }
        }
    }
}
