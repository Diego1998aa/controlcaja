using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using AForge.Video;
using AForge.Video.DirectShow;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;
using ZXing;

namespace SistemaPOS.Forms
{
    public partial class ScannerTestForm : Form
    {
        // Pestañas / Paneles principales
        private Panel pnlContenido;
        private Panel pnlTabCamara;
        private Panel pnlTabPistola;
        private Panel pnlTabGenerador;
        private Button btnTabCamara;
        private Button btnTabPistola;
        private Button btnTabGenerador;

        // --- Controles Pestaña Cámara ---
        private FilterInfoCollection videoDevices;
        private VideoCaptureDevice videoSource;
        private ComboBox cboCamaras;
        private PictureBox pbCamara;
        private Label lblEstadoCamara;
        private Label lblCamaraMetricas;
        private Label lblCamaraProdNombre;
        private Label lblCamaraProdDetalles;
        private DataGridView dgvHistorialCamara;
        private volatile bool isDecoding = false;
        private string camaraLastCode = "";
        private DateTime camaraLastTime = DateTime.MinValue;
        private Button btnCrearProductoCamara;
        private string ultimoCodigoDetectadoCamara = "";
        private float zoomCamara = 1.0f;
        private Button btnZoomCamara;
        private bool espejoCamara = true;
        private Button btnEspejoCamara;

        // --- Controles Pestaña Pistola HID ---
        private TextBox txtPistolaInput;
        private Label lblPistolaResultado;
        private Label lblPistolaMetricas;
        private Label lblPistolaProdNombre;
        private Label lblPistolaProdDetalles;
        private DataGridView dgvHistorialPistola;
        private List<long> intervalostiempoPistola = new List<long>();
        private DateTime ultimoTiempoTeclaPistola = DateTime.MinValue;
        private System.Diagnostics.Stopwatch cronometroPistola = new System.Diagnostics.Stopwatch();
        private Button btnCrearProductoPistola;
        private string ultimoCodigoDetectadoPistola = "";

        // --- Controles Pestaña Generador ---
        private ComboBox cboProductosExistentes;
        private TextBox txtTextoGenerar;
        private ComboBox cboFormatoGenerar;
        private PictureBox pbCodigoGenerado;
        private Label lblCodigoGeneradoInfo;
        private Bitmap codigoGeneradoBitmap;

        public ScannerTestForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Size = new Size(1100, 680);
            this.MinimumSize = new Size(950, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;
            this.KeyPreview = true;
            this.FormClosing += ScannerTestForm_FormClosing;

            // ══════════════════════════════════════════
            // HEADER BAR
            // ══════════════════════════════════════════
            Panel header = UITheme.CrearHeaderBar(
                "\U0001F52C  Centro de Pruebas y Diagnóstico de Escáner",
                "Pruebe su cámara web, calibre su pistola lectora USB y genere códigos de prueba"
            );

            // ══════════════════════════════════════════
            // BARRA DE PESTAÑAS (TABS)
            // ══════════════════════════════════════════
            Panel pnlTabs = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(18, 24, 38),
                Padding = new Padding(16, 8, 16, 6)
            };

            btnTabCamara = CrearBotonTab("\U0001F4F7  Pruebas con Cámara Web", 0);
            btnTabPistola = CrearBotonTab("\U0001F52B  Pruebas Pistola Lector USB", 1);
            btnTabGenerador = CrearBotonTab("\U0001F3F7\uFE0F  Generador de Códigos", 2);

            btnTabCamara.Click += (s, e) => SeleccionarPestaña(0);
            btnTabPistola.Click += (s, e) => SeleccionarPestaña(1);
            btnTabGenerador.Click += (s, e) => SeleccionarPestaña(2);

            pnlTabs.Controls.Add(btnTabCamara);
            pnlTabs.Controls.Add(btnTabPistola);
            pnlTabs.Controls.Add(btnTabGenerador);

            // ══════════════════════════════════════════
            // CONTENEDOR DE PANELES
            // ══════════════════════════════════════════
            pnlContenido = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.DarkBackground,
                Padding = new Padding(16)
            };

            ConstruirTabCamara();
            ConstruirTabPistola();
            ConstruirTabGenerador();

            pnlContenido.Controls.Add(pnlTabCamara);
            pnlContenido.Controls.Add(pnlTabPistola);
            pnlContenido.Controls.Add(pnlTabGenerador);

            this.Controls.Add(pnlContenido);
            this.Controls.Add(pnlTabs);
            this.Controls.Add(header);

            this.Load += (s, e) => SeleccionarPestaña(0);
        }

        private Button CrearBotonTab(string texto, int index)
        {
            Button btn = new Button
            {
                Text = texto,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Size = new Size(250, 38),
                Location = new Point(16 + index * 260, 6)
            };
            UITheme.StyleButton(btn, Color.FromArgb(35, 43, 58), 6);
            return btn;
        }

        private void SeleccionarPestaña(int index)
        {
            btnTabCamara.BackColor = index == 0 ? UITheme.PrimaryColor : Color.FromArgb(35, 43, 58);
            btnTabCamara.ForeColor = index == 0 ? Color.White : UITheme.TextSecondary;
            btnTabCamara.Invalidate();

            btnTabPistola.BackColor = index == 1 ? UITheme.PrimaryColor : Color.FromArgb(35, 43, 58);
            btnTabPistola.ForeColor = index == 1 ? Color.White : UITheme.TextSecondary;
            btnTabPistola.Invalidate();

            btnTabGenerador.BackColor = index == 2 ? UITheme.PrimaryColor : Color.FromArgb(35, 43, 58);
            btnTabGenerador.ForeColor = index == 2 ? Color.White : UITheme.TextSecondary;
            btnTabGenerador.Invalidate();

            pnlTabCamara.Visible = index == 0;
            pnlTabPistola.Visible = index == 1;
            pnlTabGenerador.Visible = index == 2;

            if (index == 0)
            {
                CargarCamaras();
            }
            else
            {
                DetenerCamara();
            }

            if (index == 1)
            {
                txtPistolaInput.Focus();
            }

            if (index == 2)
            {
                CargarProductosEnGenerador();
            }
        }

        // ════════════════════════════════════════════════════════════════════════
        // SECCIÓN 1: PRUEBAS CON CÁMARA WEB
        // ════════════════════════════════════════════════════════════════════════
        private void ConstruirTabCamara()
        {
            pnlTabCamara = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            // Panel Superior Cámara: Controles
            Panel topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = Color.FromArgb(22, 30, 44),
                Padding = new Padding(12, 8, 12, 8)
            };

            Label lbl = new Label
            {
                Text = "Cámara activa:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(10, 15),
                AutoSize = true
            };

            cboCamaras = new ComboBox
            {
                Location = new Point(115, 12),
                Width = 220,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9),
                BackColor = UITheme.PanelBackground,
                ForeColor = UITheme.TextPrimary,
                FlatStyle = FlatStyle.Flat
            };
            cboCamaras.SelectedIndexChanged += (s, e) =>
            {
                if (cboCamaras.SelectedIndex >= 0 && videoDevices != null && cboCamaras.SelectedIndex < videoDevices.Count)
                    IniciarCamara(videoDevices[cboCamaras.SelectedIndex].MonikerString);
            };

            Button btnRecargar = new Button
            {
                Text = "\u21BB Detectar",
                Location = new Point(342, 9),
                Size = new Size(90, 32),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnRecargar, UITheme.SecondaryColor);
            btnRecargar.Click += (s, e) => CargarCamaras();

            btnZoomCamara = new Button
            {
                Text = "\U0001F50D Zoom: 1.0x",
                Location = new Point(439, 9),
                Size = new Size(110, 32),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnZoomCamara, UITheme.PanelBorder);
            btnZoomCamara.Click += (s, e) =>
            {
                if (zoomCamara == 1.0f) zoomCamara = 1.5f;
                else if (zoomCamara == 1.5f) zoomCamara = 2.0f;
                else zoomCamara = 1.0f;

                btnZoomCamara.Text = string.Format("\U0001F50D Zoom: {0:0.0}x", zoomCamara);
                if (zoomCamara > 1.0f)
                    btnZoomCamara.BackColor = Color.FromArgb(79, 70, 229);
                else
                    btnZoomCamara.BackColor = Color.FromArgb(55, 65, 81);
            };

            btnEspejoCamara = new Button
            {
                Text = "⇄ Espejo: ON",
                Location = new Point(556, 9),
                Size = new Size(106, 32),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnEspejoCamara, Color.FromArgb(79, 70, 229));
            btnEspejoCamara.Click += (s, e) =>
            {
                espejoCamara = !espejoCamara;
                btnEspejoCamara.Text = espejoCamara ? "⇄ Espejo: ON" : "⇄ Espejo: OFF";
                btnEspejoCamara.BackColor = espejoCamara ? Color.FromArgb(79, 70, 229) : Color.FromArgb(55, 65, 81);
            };

            lblEstadoCamara = new Label
            {
                Text = "\u25CF Estado",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(672, 15),
                AutoSize = true
            };

            lblCamaraMetricas = new Label
            {
                Text = "Lecturas: 0  |  Última latencia: -- ms",
                Font = new Font("Segoe UI", 9),
                ForeColor = UITheme.AccentColor,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(780, 15),
                AutoSize = true
            };

            topBar.Controls.Add(lbl);
            topBar.Controls.Add(cboCamaras);
            topBar.Controls.Add(btnRecargar);
            topBar.Controls.Add(btnZoomCamara);
            topBar.Controls.Add(btnEspejoCamara);
            topBar.Controls.Add(lblEstadoCamara);
            topBar.Controls.Add(lblCamaraMetricas);

            // Layout 2 Columnas: Izquierda Visor Cámara | Derecha Resultado y Registro
            TableLayoutPanel split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 10, 0, 0)
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

            // Columna Izquierda: Visor
            Panel pnlVisor = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Black,
                Padding = new Padding(2)
            };

            pbCamara = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(12, 16, 24)
            };
            pbCamara.Paint += PbCamara_Paint;
            pnlVisor.Controls.Add(pbCamara);

            // Columna Derecha: Tarjeta de Producto + Historial
            Panel pnlDetalleDerecho = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(12, 0, 0, 0)
            };

            // Tarjeta de resultado
            Panel cardProducto = new Panel
            {
                Dock = DockStyle.Top,
                Height = 160,
                BackColor = Color.FromArgb(31, 41, 55),
                Padding = new Padding(14)
            };

            Label cardTitulo = new Label
            {
                Text = "\U0001F4E6  ÚLTIMO PRODUCTO DETECTADO POR CÁMARA",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 22
            };

            lblCamaraProdNombre = new Label
            {
                Text = "Esperando que acerque un código...",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 36
            };

            lblCamaraProdDetalles = new Label
            {
                Text = "Apunte cualquier producto frente a la cámara web.",
                Font = new Font("Segoe UI", 10),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Fill
            };

            btnCrearProductoCamara = new Button
            {
                Text = "➕ Crear Producto con este Código",
                Dock = DockStyle.Bottom,
                Height = 38,
                Visible = false,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnCrearProductoCamara, UITheme.AccentColor);
            btnCrearProductoCamara.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(ultimoCodigoDetectadoCamara))
                {
                    using (var form = new ProductoEditForm())
                    {
                        // Se abre el formulario y se puede pre-rellenar
                        form.ShowDialog();
                    }
                }
            };

            cardProducto.Controls.Add(lblCamaraProdDetalles);
            cardProducto.Controls.Add(btnCrearProductoCamara);
            cardProducto.Controls.Add(lblCamaraProdNombre);
            cardProducto.Controls.Add(cardTitulo);

            // Historial de escaneos
            Label lblHistTitulo = new Label
            {
                Text = "\U0001F4CB Historial de Lecturas en Vivo",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 30,
                Padding = new Padding(0, 10, 0, 0)
            };

            dgvHistorialCamara = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                ReadOnly = true
            };
            UITheme.StyleDataGridView(dgvHistorialCamara);
            dgvHistorialCamara.Columns.Add("Hora", "Hora");
            dgvHistorialCamara.Columns.Add("Codigo", "Código");
            dgvHistorialCamara.Columns.Add("Formato", "Formato");
            dgvHistorialCamara.Columns.Add("Producto", "Producto en BD");
            dgvHistorialCamara.Columns.Add("Stock", "Stock");

            dgvHistorialCamara.Columns[0].Width = 70;
            dgvHistorialCamara.Columns[1].Width = 120;
            dgvHistorialCamara.Columns[2].Width = 90;
            dgvHistorialCamara.Columns[3].FillWeight = 140;
            dgvHistorialCamara.Columns[4].Width = 70;

            pnlDetalleDerecho.Controls.Add(dgvHistorialCamara);
            pnlDetalleDerecho.Controls.Add(lblHistTitulo);
            pnlDetalleDerecho.Controls.Add(cardProducto);

            split.Controls.Add(pnlVisor, 0, 0);
            split.Controls.Add(pnlDetalleDerecho, 1, 0);

            pnlTabCamara.Controls.Add(split);
            pnlTabCamara.Controls.Add(topBar);
        }

        private void CargarCamaras()
        {
            try
            {
                DetenerCamara();
                cboCamaras.Items.Clear();

                videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
                if (videoDevices.Count == 0)
                {
                    lblEstadoCamara.Text = "\u26A0 Sin cámara";
                    lblEstadoCamara.ForeColor = UITheme.DangerColor;
                    cboCamaras.Items.Add("No se detectó cámara web");
                    cboCamaras.SelectedIndex = 0;
                    cboCamaras.Enabled = false;
                    return;
                }

                cboCamaras.Enabled = true;
                foreach (FilterInfo dev in videoDevices)
                    cboCamaras.Items.Add(dev.Name);

                cboCamaras.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                lblEstadoCamara.Text = "Error: " + ex.Message;
                lblEstadoCamara.ForeColor = UITheme.DangerColor;
            }
        }

        private void IniciarCamara(string moniker)
        {
            try
            {
                DetenerCamara();
                videoSource = new VideoCaptureDevice(moniker);
                videoSource.NewFrame += VideoSource_NewFrame;
                videoSource.Start();

                lblEstadoCamara.Text = "\u25CF Transmitiendo en Vivo";
                lblEstadoCamara.ForeColor = UITheme.SuccessColor;
            }
            catch (Exception ex)
            {
                lblEstadoCamara.Text = "Error al iniciar: " + ex.Message;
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

                if (zoomCamara > 1.05f)
                {
                    int zw = (int)(raw.Width / zoomCamara);
                    int zh = (int)(raw.Height / zoomCamara);
                    int zx = (raw.Width - zw) / 2;
                    int zy = (raw.Height - zh) / 2;
                    Rectangle zRect = new Rectangle(zx, zy, zw, zh);

                    displayFrame = raw.Clone(zRect, raw.PixelFormat);
                    if (!isDecoding)
                        decodeFrame = raw.Clone(zRect, raw.PixelFormat);
                }
                else
                {
                    displayFrame = (Bitmap)raw.Clone();
                    if (!isDecoding)
                        decodeFrame = (Bitmap)raw.Clone();
                }

                // Espejar solo la vista previa para movimiento natural tipo celular; mantener decodeFrame sin voltear para ZXing
                if (espejoCamara && displayFrame != null)
                {
                    displayFrame.RotateFlip(RotateFlipType.RotateNoneFlipX);
                }

                if (!this.IsDisposed && this.IsHandleCreated)
                {
                    this.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            if (this.IsDisposed || pbCamara.IsDisposed)
                            {
                                displayFrame?.Dispose();
                                return;
                            }
                            var viejo = pbCamara.Image;
                            pbCamara.Image = displayFrame;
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

                // 2. Si el decodificador no está ocupado, enviar copia a ZXing
                if (decodeFrame != null)
                {
                    isDecoding = true;

                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try
                        {
                            var res = BarcodeHelper.Decodificar(decodeFrame);
                            if (res != null && !string.IsNullOrWhiteSpace(res.Text))
                            {
                                if (!this.IsDisposed && this.IsHandleCreated)
                                {
                                    this.BeginInvoke(new Action(() =>
                                    {
                                        if (!this.IsDisposed)
                                            ProcesarLecturaCamara(res);
                                    }));
                                }
                            }
                        }
                        catch { }
                        finally
                        {
                            decodeFrame.Dispose();
                            isDecoding = false;
                        }
                    });
                }
            }
            catch { }
        }

        private void ProcesarLecturaCamara(BarcodeScanResult res)
        {
            if (res.Text == camaraLastCode && (DateTime.Now - camaraLastTime).TotalSeconds < 1.4)
                return;

            camaraLastCode = res.Text;
            camaraLastTime = DateTime.Now;
            ultimoCodigoDetectadoCamara = res.Text;

            BarcodeHelper.ReproducirBeepExito();
            pbCamara.Invalidate();

            Producto p = ProductoService.BuscarPorCodigo(res.Text);

            lblCamaraProdNombre.Text = string.Format("\u2705 {0}", res.Text);
            if (p != null)
            {
                lblCamaraProdDetalles.Text = string.Format(
                    "Producto: {0}\nPrecio: {1:C}  |  Stock: {2} unidades\nCategoría: {3}  |  Estado: {4}",
                    p.Nombre, p.PrecioVenta, p.StockActual,
                    string.IsNullOrEmpty(p.NombreCategoria) ? "General" : p.NombreCategoria,
                    p.Estado);
                btnCrearProductoCamara.Visible = false;

                dgvHistorialCamara.Rows.Insert(0,
                    DateTime.Now.ToString("HH:mm:ss"),
                    res.Text,
                    res.Format.ToString(),
                    p.Nombre,
                    p.StockActual + " uds.");
            }
            else
            {
                lblCamaraProdDetalles.Text = "El código no existe en la base de datos de productos.\nPuede crearlo rápidamente pulsando el botón inferior.";
                btnCrearProductoCamara.Visible = true;

                dgvHistorialCamara.Rows.Insert(0,
                    DateTime.Now.ToString("HH:mm:ss"),
                    res.Text,
                    res.Format.ToString(),
                    "⚠️ No registrado",
                    "—");
            }

            string estrategia = string.IsNullOrEmpty(res.StrategyUsed) ? "" : " | " + res.StrategyUsed;
            lblCamaraMetricas.Text = string.Format("Formato: {0}  |  Latencia: {1} ms{2}  |  Total: {3}",
                res.Format, res.ElapsedMilliseconds, estrategia, dgvHistorialCamara.Rows.Count);
        }

        private void PbCamara_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int w = pbCamara.ClientSize.Width;
            int h = pbCamara.ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            int boxW = Math.Min(360, (int)(w * 0.75));
            int boxH = Math.Min(180, (int)(h * 0.55));
            int boxX = (w - boxW) / 2;
            int boxY = (h - boxH) / 2;

            using (Pen p = new Pen(Color.FromArgb(160, 56, 178, 172), 2))
            {
                p.DashStyle = DashStyle.Dash;
                g.DrawRectangle(p, boxX, boxY, boxW, boxH);
            }

            // Banner superior de distancia
            string tip = "💡 Mantenga el producto a 15–25 cm frente a la cámara (donde se vea nítido, no pegado al lente)";
            using (Font fTip = new Font("Segoe UI", 8, FontStyle.Regular))
            using (Brush bBg = new SolidBrush(Color.FromArgb(200, 15, 23, 42)))
            using (Brush bFg = new SolidBrush(Color.FromArgb(226, 232, 240)))
            {
                SizeF szTip = g.MeasureString(tip, fTip);
                int tipX = (w - (int)szTip.Width) / 2 - 8;
                int tipY = 8;
                Rectangle rTip = new Rectangle(tipX, tipY, (int)szTip.Width + 16, 22);
                g.FillRectangle(bBg, rTip);
                g.DrawString(tip, fTip, bFg, tipX + 8, tipY + 3);
            }

            if (zoomCamara > 1.05f)
            {
                string txtZ = string.Format("\U0001F50D ZOOM {0:0.0}x ACTIVO", zoomCamara);
                using (Font fZ = new Font("Segoe UI", 8, FontStyle.Bold))
                using (Brush bZBg = new SolidBrush(Color.FromArgb(220, 79, 70, 229)))
                using (Brush bZFg = new SolidBrush(Color.White))
                {
                    SizeF szZ = g.MeasureString(txtZ, fZ);
                    Rectangle rZ = new Rectangle(w - (int)szZ.Width - 18, 8, (int)szZ.Width + 12, 22);
                    g.FillRectangle(bZBg, rZ);
                    g.DrawString(txtZ, fZ, bZFg, rZ.X + 6, rZ.Y + 3);
                }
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

        // ════════════════════════════════════════════════════════════════════════
        // SECCIÓN 2: PRUEBAS CON PISTOLA LECTORA USB (HID)
        // ════════════════════════════════════════════════════════════════════════
        private void ConstruirTabPistola()
        {
            pnlTabPistola = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            // Panel Superior: Área de Captura de Pistola
            Panel pnlCaptura = new Panel
            {
                Dock = DockStyle.Top,
                Height = 220,
                BackColor = Color.FromArgb(24, 32, 47),
                Padding = new Padding(20, 14, 20, 14)
            };

            Label lblInstruccion = new Label
            {
                Text = "\U0001F52B  DISPARE SU PISTOLA LECTORA DE CÓDIGOS DE BARRA AQUÍ:",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Dock = DockStyle.Top,
                Height = 28
            };

            Label lblExplicacion = new Label
            {
                Text = "Las pistolas lectoras USB/inalámbricas emulan un teclado ultrarrápido y envían la tecla ENTER al final.",
                Font = new Font("Segoe UI", 9),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 20
            };

            txtPistolaInput = new TextBox
            {
                Font = new Font("Consolas", 18, FontStyle.Bold),
                BackColor = Color.FromArgb(45, 55, 72),
                ForeColor = Color.FromArgb(247, 250, 252),
                BorderStyle = BorderStyle.FixedSingle,
                Dock = DockStyle.Top,
                Height = 45
            };
            txtPistolaInput.KeyDown += TxtPistolaInput_KeyDown;
            txtPistolaInput.KeyPress += TxtPistolaInput_KeyPress;

            lblPistolaResultado = new Label
            {
                Text = "Esperando lectura de pistola...",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 32,
                Padding = new Padding(0, 8, 0, 0)
            };

            lblPistolaMetricas = new Label
            {
                Text = "Velocidad entre caracteres: -- ms  |  Terminador: --  |  Validación EAN-13: --",
                Font = new Font("Segoe UI", 9),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 24
            };

            Button btnFoco = new Button
            {
                Text = "\U0001F3AF Hacer Clic para Enfocar Pistola",
                Dock = DockStyle.Bottom,
                Height = 38,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnFoco, UITheme.PrimaryColor);
            btnFoco.Click += (s, e) => { txtPistolaInput.Focus(); txtPistolaInput.SelectAll(); };

            pnlCaptura.Controls.Add(lblPistolaMetricas);
            pnlCaptura.Controls.Add(lblPistolaResultado);
            pnlCaptura.Controls.Add(btnFoco);
            pnlCaptura.Controls.Add(txtPistolaInput);
            pnlCaptura.Controls.Add(lblExplicacion);
            pnlCaptura.Controls.Add(lblInstruccion);

            // Layout Inferior: 2 Columnas (Info Producto + Consejos de Pistola)
            TableLayoutPanel splitPistola = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 10, 0, 0)
            };
            splitPistola.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            splitPistola.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

            // Columna Izquierda: Historial de Pistola
            Panel pnlHistPistola = new Panel { Dock = DockStyle.Fill };
            Label lblHistPistolaTitulo = new Label
            {
                Text = "\U0001F4CB Historial de Disparos de Pistola",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 28
            };

            dgvHistorialPistola = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                ReadOnly = true
            };
            UITheme.StyleDataGridView(dgvHistorialPistola);
            dgvHistorialPistola.Columns.Add("Hora", "Hora");
            dgvHistorialPistola.Columns.Add("Codigo", "Código");
            dgvHistorialPistola.Columns.Add("Velocidad", "Velocidad");
            dgvHistorialPistola.Columns.Add("Producto", "Producto");
            dgvHistorialPistola.Columns.Add("Stock", "Stock");

            dgvHistorialPistola.Columns[0].Width = 70;
            dgvHistorialPistola.Columns[1].Width = 130;
            dgvHistorialPistola.Columns[2].Width = 90;
            dgvHistorialPistola.Columns[3].FillWeight = 140;
            dgvHistorialPistola.Columns[4].Width = 70;

            pnlHistPistola.Controls.Add(dgvHistorialPistola);
            pnlHistPistola.Controls.Add(lblHistPistolaTitulo);

            // Columna Derecha: Tarjeta Producto + Guía de Pistola
            Panel pnlDerechaPistola = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 0, 0, 0)
            };

            Panel cardProdPistola = new Panel
            {
                Dock = DockStyle.Top,
                Height = 150,
                BackColor = Color.FromArgb(31, 41, 55),
                Padding = new Padding(14)
            };

            Label lblProdPistolaTitulo = new Label
            {
                Text = "\U0001F4E6  PRODUCTO IDENTIFICADO",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 20
            };

            lblPistolaProdNombre = new Label
            {
                Text = "Esperando disparo de pistola...",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 32
            };

            lblPistolaProdDetalles = new Label
            {
                Text = "El producto asociado aparecerá aquí inmediatamente.",
                Font = new Font("Segoe UI", 9),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Fill
            };

            btnCrearProductoPistola = new Button
            {
                Text = "➕ Registrar Producto con este Código",
                Dock = DockStyle.Bottom,
                Height = 38,
                Visible = false,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnCrearProductoPistola, UITheme.AccentColor);
            btnCrearProductoPistola.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(ultimoCodigoDetectadoPistola))
                {
                    using (var form = new ProductoEditForm())
                    {
                        form.ShowDialog();
                    }
                }
            };

            cardProdPistola.Controls.Add(lblPistolaProdDetalles);
            cardProdPistola.Controls.Add(btnCrearProductoPistola);
            cardProdPistola.Controls.Add(lblPistolaProdNombre);
            cardProdPistola.Controls.Add(lblProdPistolaTitulo);

            // Guía de Configuración para Pistolas Lectoras
            Panel cardGuia = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(20, 26, 38),
                Padding = new Padding(14),
                Margin = new Padding(0, 10, 0, 0)
            };

            Label lblGuiaTitulo = new Label
            {
                Text = "\U0001F4D6  GUÍA RÁPIDA: CÓMO FUNCIONA LA PISTOLA USB",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = UITheme.WarningColor,
                Dock = DockStyle.Top,
                Height = 24
            };

            TextBox txtGuia = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                BackColor = Color.FromArgb(20, 26, 38),
                ForeColor = UITheme.TextSecondary,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9),
                ScrollBars = ScrollBars.Vertical,
                Text = "1. Conexión Plug & Play:\r\n" +
                       "Las pistolas lectoras se conectan a cualquier puerto USB y Windows las reconoce como un teclado estándar (dispositivo HID). No requieren drivers.\r\n\r\n" +
                       "2. El sufijo Enter (CR/LF):\r\n" +
                       "Para que la pistola agregue productos automáticamente a la venta, debe estar configurada para enviar 'ENTER' tras leer el código. Casi todas las marcas (Netum, Eyoyo, Honeywell, Zebra, etc.) vienen así de fábrica o incluyen un código en su manual para activar 'Add Enter Suffix'.\r\n\r\n" +
                       "3. Velocidad de disparo:\r\n" +
                       "Este panel mide los milisegundos entre letras. Si los caracteres llegan en menos de 40 ms, el sistema confirma automáticamente que provienen de una pistola física y no de tipeo humano.\r\n\r\n" +
                       "4. Uso actual con Cámara:\r\n" +
                       "Mientras adquiere la pistola, puede usar la pestaña de Cámara o presionar F3 en la Terminal de Venta para escanear productos con su webcam!"
            };

            cardGuia.Controls.Add(txtGuia);
            cardGuia.Controls.Add(lblGuiaTitulo);

            pnlDerechaPistola.Controls.Add(cardGuia);
            pnlDerechaPistola.Controls.Add(cardProdPistola);

            splitPistola.Controls.Add(pnlHistPistola, 0, 0);
            splitPistola.Controls.Add(pnlDerechaPistola, 1, 0);

            pnlTabPistola.Controls.Add(splitPistola);
            pnlTabPistola.Controls.Add(pnlCaptura);
        }

        private void TxtPistolaInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                cronometroPistola.Stop();
                string codigo = txtPistolaInput.Text.Trim();
                txtPistolaInput.Clear();

                if (!string.IsNullOrEmpty(codigo))
                {
                    ProcesarLecturaPistola(codigo, "Enter");
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void TxtPistolaInput_KeyPress(object sender, KeyPressEventArgs e)
        {
            DateTime ahora = DateTime.Now;
            if (ultimoTiempoTeclaPistola != DateTime.MinValue)
            {
                long delta = (long)(ahora - ultimoTiempoTeclaPistola).TotalMilliseconds;
                intervalostiempoPistola.Add(delta);
            }
            else
            {
                cronometroPistola.Restart();
            }
            ultimoTiempoTeclaPistola = ahora;
        }

        private void ProcesarLecturaPistola(string codigo, string terminador)
        {
            double promedioMs = intervalostiempoPistola.Count > 0 ? intervalostiempoPistola.Average() : 0;
            intervalostiempoPistola.Clear();
            ultimoTiempoTeclaPistola = DateTime.MinValue;

            bool esPistolaHardware = promedioMs > 0 && promedioMs < 55;
            ultimoCodigoDetectadoPistola = codigo;

            BarcodeHelper.ReproducirBeepExito();

            bool eanValido = BarcodeHelper.EsEan13Valido(codigo);
            string eanInfo = codigo.Length == 13 ? (eanValido ? "EAN-13 Válido" : "EAN-13 Checksum Inválido") : "Formato libre / SKU";

            lblPistolaResultado.Text = string.Format("\u2705 Código Recibido: \"{0}\"", codigo);
            lblPistolaResultado.ForeColor = UITheme.SuccessColor;

            lblPistolaMetricas.Text = string.Format(
                "Velocidad: {0:F1} ms/char ({1})  |  Terminador: {2}  |  {3}",
                promedioMs,
                esPistolaHardware ? "\U0001F52B Pistola física detectada" : "\u2328\uFE0F Teclado manual",
                terminador,
                eanInfo);

            Producto p = ProductoService.BuscarPorCodigo(codigo);
            if (p != null)
            {
                lblPistolaProdNombre.Text = p.Nombre;
                lblPistolaProdDetalles.Text = string.Format("Precio: {0:C}  |  Stock: {1} uds.  |  Categoría: {2}",
                    p.PrecioVenta, p.StockActual, string.IsNullOrEmpty(p.NombreCategoria) ? "General" : p.NombreCategoria);
                btnCrearProductoPistola.Visible = false;

                dgvHistorialPistola.Rows.Insert(0,
                    DateTime.Now.ToString("HH:mm:ss"),
                    codigo,
                    string.Format("{0:F0} ms", promedioMs),
                    p.Nombre,
                    p.StockActual + " uds.");
            }
            else
            {
                lblPistolaProdNombre.Text = "⚠️ Código no registrado en inventario";
                lblPistolaProdDetalles.Text = "La pistola leyó el código correctamente, pero no está asignado a ningún producto.";
                btnCrearProductoPistola.Visible = true;

                dgvHistorialPistola.Rows.Insert(0,
                    DateTime.Now.ToString("HH:mm:ss"),
                    codigo,
                    string.Format("{0:F0} ms", promedioMs),
                    "No registrado",
                    "—");
            }
        }

        // ════════════════════════════════════════════════════════════════════════
        // SECCIÓN 3: GENERADOR DE CÓDIGOS DE BARRA PARA PRUEBAS
        // ════════════════════════════════════════════════════════════════════════
        private void ConstruirTabGenerador()
        {
            pnlTabGenerador = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            Panel panelIzquierdo = new Panel
            {
                Dock = DockStyle.Left,
                Width = 420,
                BackColor = Color.FromArgb(24, 32, 47),
                Padding = new Padding(18)
            };

            Label lblGenTitulo = new Label
            {
                Text = "\U0001F3F7\uFE0F  GENERADOR DE CÓDIGOS DE PRUEBA",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Dock = DockStyle.Top,
                Height = 30
            };

            Label lblGenDesc = new Label
            {
                Text = "Genere códigos de barras reales para probar su cámara o pistola apuntando a la pantalla o imprimiéndolos.",
                Font = new Font("Segoe UI", 9),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 44
            };

            // Selector de productos existentes
            Label lblProdSel = new Label
            {
                Text = "Cargar código desde producto existente:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(18, 90),
                AutoSize = true
            };

            cboProductosExistentes = new ComboBox
            {
                Location = new Point(18, 114),
                Width = 380,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9),
                BackColor = UITheme.PanelBackground,
                ForeColor = UITheme.TextPrimary,
                FlatStyle = FlatStyle.Flat
            };
            cboProductosExistentes.SelectedIndexChanged += CboProductosExistentes_SelectedIndexChanged;

            // Entrada manual
            Label lblTexto = new Label
            {
                Text = "O escribir texto / número del código:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(18, 155),
                AutoSize = true
            };

            txtTextoGenerar = new TextBox
            {
                Location = new Point(18, 178),
                Width = 260,
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(45, 55, 72),
                ForeColor = UITheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Text = "780123456789"
            };

            Button btnEanAleatorio = new Button
            {
                Text = "\U0001F3B2 EAN-13",
                Location = new Point(286, 177),
                Size = new Size(112, 30),
                Font = new Font("Segoe UI", 8, FontStyle.Bold)
            };
            UITheme.StyleButton(btnEanAleatorio, UITheme.SecondaryColor);
            btnEanAleatorio.Click += (s, e) =>
            {
                txtTextoGenerar.Text = BarcodeHelper.GenerarEan13Aleatorio();
                cboFormatoGenerar.SelectedItem = "EAN-13";
                GenerarCodigoVisual();
            };

            // Formato
            Label lblFormato = new Label
            {
                Text = "Formato de simbología:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Location = new Point(18, 222),
                AutoSize = true
            };

            cboFormatoGenerar = new ComboBox
            {
                Location = new Point(18, 245),
                Width = 260,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9),
                BackColor = UITheme.PanelBackground,
                ForeColor = UITheme.TextPrimary,
                FlatStyle = FlatStyle.Flat
            };
            cboFormatoGenerar.Items.AddRange(new object[] { "CODE-128 (Universal)", "EAN-13 (Comercial 13 dígitos)", "QR CODE", "CODE-39" });
            cboFormatoGenerar.SelectedIndex = 0;

            Button btnGenerar = new Button
            {
                Text = "✔ GENERAR CÓDIGO",
                Location = new Point(18, 295),
                Size = new Size(380, 44),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnGenerar, UITheme.PrimaryColor);
            btnGenerar.Click += (s, e) => GenerarCodigoVisual();

            // Botones de acción
            Button btnCopiar = new Button
            {
                Text = "📋 Copiar Imagen al Portapapeles",
                Location = new Point(18, 355),
                Size = new Size(380, 38),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnCopiar, UITheme.SecondaryColor);
            btnCopiar.Click += BtnCopiar_Click;

            Button btnGuardar = new Button
            {
                Text = "💾 Guardar como Archivo PNG",
                Location = new Point(18, 403),
                Size = new Size(380, 38),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnGuardar, UITheme.SecondaryColor);
            btnGuardar.Click += BtnGuardar_Click;

            Button btnImprimir = new Button
            {
                Text = "🖨️ Imprimir Hoja de Pruebas",
                Location = new Point(18, 451),
                Size = new Size(380, 38),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnImprimir, UITheme.SecondaryColor);
            btnImprimir.Click += BtnImprimir_Click;

            panelIzquierdo.Controls.Add(lblGenTitulo);
            panelIzquierdo.Controls.Add(lblGenDesc);
            panelIzquierdo.Controls.Add(lblProdSel);
            panelIzquierdo.Controls.Add(cboProductosExistentes);
            panelIzquierdo.Controls.Add(lblTexto);
            panelIzquierdo.Controls.Add(txtTextoGenerar);
            panelIzquierdo.Controls.Add(btnEanAleatorio);
            panelIzquierdo.Controls.Add(lblFormato);
            panelIzquierdo.Controls.Add(cboFormatoGenerar);
            panelIzquierdo.Controls.Add(btnGenerar);
            panelIzquierdo.Controls.Add(btnCopiar);
            panelIzquierdo.Controls.Add(btnGuardar);
            panelIzquierdo.Controls.Add(btnImprimir);

            // Panel Derecho: Vista previa en grande
            Panel panelDerecho = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(17, 24, 39),
                Padding = new Padding(30)
            };

            Label lblPreviewTitulo = new Label
            {
                Text = "\U0001F5BC\uFE0F  VISTA PREVIA DEL CÓDIGO (APUNTE SU CÁMARA O PISTOLA A ESTA ZONA)",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Dock = DockStyle.Top,
                Height = 35
            };

            pbCodigoGenerado = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.CenterImage,
                BackColor = Color.White
            };

            lblCodigoGeneradoInfo = new Label
            {
                Text = "Haga clic en 'GENERAR CÓDIGO' para visualizarlo en pantalla.",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Bottom,
                Height = 45,
                TextAlign = ContentAlignment.MiddleCenter
            };

            panelDerecho.Controls.Add(pbCodigoGenerado);
            panelDerecho.Controls.Add(lblCodigoGeneradoInfo);
            panelDerecho.Controls.Add(lblPreviewTitulo);

            pnlTabGenerador.Controls.Add(panelDerecho);
            pnlTabGenerador.Controls.Add(panelIzquierdo);
        }

        private void CargarProductosEnGenerador()
        {
            try
            {
                cboProductosExistentes.Items.Clear();
                cboProductosExistentes.Items.Add("-- Seleccionar un producto de la base de datos --");

                var prods = ProductoService.ObtenerTodos(true);
                foreach (var p in prods)
                {
                    string cod = !string.IsNullOrEmpty(p.CodigoBarras) ? p.CodigoBarras : p.SKU;
                    if (!string.IsNullOrEmpty(cod))
                    {
                        cboProductosExistentes.Items.Add(string.Format("{0}  [{1}]", p.Nombre, cod));
                    }
                }

                cboProductosExistentes.SelectedIndex = 0;
            }
            catch { }
        }

        private void CboProductosExistentes_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboProductosExistentes.SelectedIndex > 0)
            {
                string item = cboProductosExistentes.SelectedItem.ToString();
                int idxInicio = item.LastIndexOf('[');
                int idxFin = item.LastIndexOf(']');
                if (idxInicio >= 0 && idxFin > idxInicio)
                {
                    string cod = item.Substring(idxInicio + 1, idxFin - idxInicio - 1).Trim();
                    txtTextoGenerar.Text = cod;

                    if (cod.Length == 13 && cod.All(char.IsDigit))
                        cboFormatoGenerar.SelectedItem = "EAN-13 (Comercial 13 dígitos)";
                    else
                        cboFormatoGenerar.SelectedItem = "CODE-128 (Universal)";

                    GenerarCodigoVisual();
                }
            }
        }

        private void GenerarCodigoVisual()
        {
            string texto = txtTextoGenerar.Text.Trim();
            if (string.IsNullOrEmpty(texto))
            {
                MessageBox.Show("Ingrese un texto o código para generar", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            BarcodeFormat formato = BarcodeFormat.CODE_128;
            string sel = cboFormatoGenerar.SelectedItem != null ? cboFormatoGenerar.SelectedItem.ToString() : "";

            if (sel.StartsWith("EAN-13"))
            {
                if (texto.Length != 13 || !texto.All(char.IsDigit))
                {
                    MessageBox.Show("El formato EAN-13 requiere exactamente 13 dígitos numéricos.\nPuede presionar el botón '🎲 EAN-13' para generar uno válido automáticamente.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                formato = BarcodeFormat.EAN_13;
            }
            else if (sel.StartsWith("QR"))
            {
                formato = BarcodeFormat.QR_CODE;
            }
            else if (sel.StartsWith("CODE-39"))
            {
                formato = BarcodeFormat.CODE_39;
            }

            int w = formato == BarcodeFormat.QR_CODE ? 260 : 450;
            int h = formato == BarcodeFormat.QR_CODE ? 260 : 150;

            Bitmap bmp = BarcodeHelper.GenerarCodigoBarras(texto, formato, w, h);
            if (bmp != null)
            {
                codigoGeneradoBitmap?.Dispose();
                codigoGeneradoBitmap = bmp;
                pbCodigoGenerado.Image = bmp;
                lblCodigoGeneradoInfo.Text = string.Format("Código: {0}  |  Formato: {1}  |  Dimensiones: {2}x{3} px", texto, formato, w, h);
            }
            else
            {
                MessageBox.Show("No se pudo generar el código con el texto y formato especificados.", "Error de Generación", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnCopiar_Click(object sender, EventArgs e)
        {
            if (codigoGeneradoBitmap != null)
            {
                Clipboard.SetImage(codigoGeneradoBitmap);
                MessageBox.Show("¡Código de barras copiado al portapapeles!", "Copiado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Primero genere un código de barras.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (codigoGeneradoBitmap == null)
            {
                MessageBox.Show("Primero genere un código de barras.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Imagen PNG (*.png)|*.png";
                sfd.FileName = "Codigo_" + txtTextoGenerar.Text.Trim() + ".png";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    codigoGeneradoBitmap.Save(sfd.FileName, System.Drawing.Imaging.ImageFormat.Png);
                    MessageBox.Show("Imagen guardada exitosamente en:\n" + sfd.FileName, "Guardado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void BtnImprimir_Click(object sender, EventArgs e)
        {
            if (codigoGeneradoBitmap == null)
            {
                MessageBox.Show("Primero genere un código de barras.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                PrintDocument pd = new PrintDocument();
                pd.PrintPage += (s, ev) =>
                {
                    Graphics g = ev.Graphics;
                    using (Font titleFont = new Font("Segoe UI", 16, FontStyle.Bold))
                    using (Font textFont = new Font("Segoe UI", 11))
                    {
                        g.DrawString("HOJA DE PRUEBAS DE ESCÁNER - ZYNCPOS", titleFont, Brushes.Black, 50, 50);
                        g.DrawString(string.Format("Fecha: {0}  |  Código: {1}", DateTime.Now.ToString("dd/MM/yyyy HH:mm"), txtTextoGenerar.Text.Trim()), textFont, Brushes.Gray, 50, 85);
                        g.DrawLine(Pens.Gray, 50, 110, 750, 110);

                        // Dibujar código de barras
                        g.DrawImage(codigoGeneradoBitmap, 150, 150);

                        g.DrawString("Instrucciones:", titleFont, Brushes.Black, 50, 340);
                        g.DrawString("1. Apunte su webcam o pistola lectora USB al código superior.\n2. Asegúrese de que la iluminación sea uniforme y evite reflejos directos.\n3. La lectura debe ser instantánea y emitir el sonido de confirmación.", textFont, Brushes.Black, 50, 375);
                    }
                };

                using (PrintPreviewDialog ppd = new PrintPreviewDialog())
                {
                    ppd.Document = pd;
                    ppd.WindowState = FormWindowState.Maximized;
                    ppd.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al preparar impresión: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ScannerTestForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            DetenerCamara();
            codigoGeneradoBitmap?.Dispose();
        }
    }
}
