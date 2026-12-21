using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public class ConectarTabletsForm : Form
    {
        private PictureBox picQR;
        private ComboBox cboIPs;
        private TextBox txtUrl;
        private Label lblKpiServidor;
        private Label lblKpiDispositivos;
        private Label lblKpiPedidos;
        private Label lblSinDispositivos;
        private DataGridView dgvDispositivos;
        private DataGridView dgvLogs;
        private Timer tmrRefresh;

        // Sub-menú de pestañas
        private RoundedButton btnTabConectados;
        private RoundedButton btnTabQR;
        private RoundedButton btnTabHistorial;
        private Panel pnlTabConectados;
        private Panel pnlTabQR;
        private Panel pnlTabHistorial;
        private int tabActivo = 0;

        public ConectarTabletsForm()
        {
            InitializeComponent();
            CargarDatos();
        }

        private void InitializeComponent()
        {
            this.Text = "Centro de Conexión - Tablets y Móviles";
            this.Size = new Size(940, 680);
            this.MinimumSize = new Size(880, 620);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };

            UITheme.ApplyTheme(this);

            // ==========================================
            // 1. CONTENEDOR PRINCIPAL (Dock.Fill - debe agregarse antes que Top/Bottom)
            // ==========================================
            Panel pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 14, 20, 10),
                BackColor = UITheme.DarkBackground
            };

            ConstruirTabConectados(pnlMain);
            ConstruirTabQR(pnlMain);
            ConstruirTabHistorial(pnlMain);

            // ==========================================
            // 2. FOOTER FIJO CON BOTÓN CERRAR FUNCIONAL
            // ==========================================
            Panel pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(20, 10, 20, 10)
            };
            pnlFooter.Paint += (s, e) =>
            {
                using (var pen = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(pen, 0, 0, pnlFooter.Width, 0);
            };

            Label lblFooterInfo = new Label
            {
                Text = "🔄 Actualización automática en tiempo real cada 2 segundos",
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(20, 20),
                AutoSize = true
            };
            pnlFooter.Controls.Add(lblFooterInfo);

            RoundedButton btnActualizar = new RoundedButton
            {
                Text = "🔄 ACTUALIZAR AHORA",
                Location = new Point(625, 11),
                Size = new Size(165, 38),
                ButtonColor = UITheme.SecondaryColor,
                HoverColor = UITheme.LightenColor(UITheme.SecondaryColor, 18),
                PressColor = UITheme.DarkenColor(UITheme.SecondaryColor, 15),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnActualizar.Click += (s, e) => RefrescarEnVivo();
            pnlFooter.Controls.Add(btnActualizar);

            RoundedButton btnCerrar = new RoundedButton
            {
                Text = "✕ CERRAR",
                Location = new Point(800, 11),
                Size = new Size(120, 38),
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 18),
                PressColor = UITheme.DarkenColor(UITheme.DangerColor, 15),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnCerrar.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            pnlFooter.Controls.Add(btnCerrar);

            // ==========================================
            // 3. SUB-MENÚ DE PESTAÑAS APARTE
            // ==========================================
            Panel pnlSubMenu = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(20, 10, 20, 10)
            };
            pnlSubMenu.Paint += (s, e) =>
            {
                using (var pen = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(pen, 0, pnlSubMenu.Height - 1, pnlSubMenu.Width, pnlSubMenu.Height - 1);
            };

            btnTabConectados = CrearBotonSubMenu("📡  Dispositivos Conectados (0)", 20, 270);
            btnTabQR = CrearBotonSubMenu("📱  Conectar Nuevo (QR y Red)", 302, 260);
            btnTabHistorial = CrearBotonSubMenu("📋  Historial de Pedidos", 574, 230);

            btnTabConectados.Click += (s, e) => SeleccionarTab(0);
            btnTabQR.Click += (s, e) => SeleccionarTab(1);
            btnTabHistorial.Click += (s, e) => SeleccionarTab(2);

            pnlSubMenu.Controls.Add(btnTabConectados);
            pnlSubMenu.Controls.Add(btnTabQR);
            pnlSubMenu.Controls.Add(btnTabHistorial);

            // ==========================================
            // 4. HEADER SUPERIOR
            // ==========================================
            var header = UITheme.CrearHeaderBar(
                "📱  Conexión de Tablets y Celulares (Vendedores)",
                "Monitoree dispositivos conectados en tiempo real, escanee el QR o revise pedidos recibidos");

            // Orden estricto de Dock: Fill primero, luego Bottom, luego Top en orden inverso (SubMenu antes que Header)
            this.Controls.Add(pnlMain);
            this.Controls.Add(pnlFooter);
            this.Controls.Add(pnlSubMenu);
            this.Controls.Add(header);

            SeleccionarTab(0);

            tmrRefresh = new Timer { Interval = 2000 };
            tmrRefresh.Tick += (s, e) => RefrescarEnVivo();
            tmrRefresh.Start();

            this.FormClosing += (s, e) =>
            {
                if (tmrRefresh != null)
                {
                    tmrRefresh.Stop();
                    tmrRefresh.Dispose();
                    tmrRefresh = null;
                }
            };
        }

        private RoundedButton CrearBotonSubMenu(string texto, int x, int width)
        {
            return new RoundedButton
            {
                Text = texto,
                Location = new Point(x, 10),
                Size = new Size(width, 36),
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ButtonColor = UITheme.SurfaceColor,
                HoverColor = UITheme.LightenColor(UITheme.SurfaceColor, 15),
                PressColor = UITheme.DarkenColor(UITheme.SurfaceColor, 10),
                Radius = 8,
                Cursor = Cursors.Hand
            };
        }

        private void SeleccionarTab(int index)
        {
            tabActivo = index;
            pnlTabConectados.Visible = (index == 0);
            pnlTabQR.Visible = (index == 1);
            pnlTabHistorial.Visible = (index == 2);

            ActualizarEstiloTab(btnTabConectados, index == 0);
            ActualizarEstiloTab(btnTabQR, index == 1);
            ActualizarEstiloTab(btnTabHistorial, index == 2);
        }

        private void ActualizarEstiloTab(RoundedButton btn, bool activo)
        {
            btn.ButtonColor = activo ? UITheme.PrimaryColor : Color.FromArgb(26, 36, 56);
            btn.HoverColor = activo ? UITheme.PrimaryLight : Color.FromArgb(36, 50, 76);
            btn.ForeColor = activo ? Color.White : UITheme.TextSecondary;
            btn.Invalidate();
        }

        private void ConstruirTabConectados(Panel parent)
        {
            pnlTabConectados = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            // Fila de 3 tarjetas KPI limpias y ordenadas
            Panel pnlKpis = new Panel
            {
                Dock = DockStyle.Top,
                Height = 86,
                BackColor = Color.Transparent
            };

            lblKpiServidor = CrearTarjetaKpi(pnlKpis, "ESTADO DEL SERVIDOR", "🟢 Activo (Puerto 5000)", Color.FromArgb(52, 211, 153), 0, 286);
            lblKpiDispositivos = CrearTarjetaKpi(pnlKpis, "DISPOSITIVOS EN LÍNEA", "0 activos ahora", Color.FromArgb(34, 211, 238), 300, 286);
            lblKpiPedidos = CrearTarjetaKpi(pnlKpis, "PEDIDOS RECIBIDOS HOY", "0 pedidos", Color.FromArgb(96, 165, 250), 600, 284);

            // Contenedor de la tabla en vivo
            RoundedPanel cardTabla = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.PanelBackground,
                Radius = 12,
                Padding = new Padding(16, 46, 16, 16)
            };

            Label lblTitTabla = new Label
            {
                Text = "TABLETS Y CELULARES CONECTADOS EN TIEMPO REAL",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(16, 14),
                AutoSize = true
            };
            cardTabla.Controls.Add(lblTitTabla);

            dgvDispositivos = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = UITheme.SurfaceColor,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            UITheme.StyleDataGridView(dgvDispositivos);
            dgvDispositivos.RowTemplate.Height = 38;

            dgvDispositivos.Columns.Add("Dispositivo", "Dispositivo");
            dgvDispositivos.Columns.Add("IP", "Dirección IP");
            dgvDispositivos.Columns.Add("Puesto", "Puesto");
            dgvDispositivos.Columns.Add("Usuario", "Usuario Activo");
            dgvDispositivos.Columns.Add("Estado", "Estado en Vivo");

            dgvDispositivos.Columns["Dispositivo"].FillWeight = 22;
            dgvDispositivos.Columns["IP"].FillWeight = 16;
            dgvDispositivos.Columns["Puesto"].FillWeight = 14;
            dgvDispositivos.Columns["Usuario"].FillWeight = 28;
            dgvDispositivos.Columns["Estado"].FillWeight = 20;

            cardTabla.Controls.Add(dgvDispositivos);

            lblSinDispositivos = new Label
            {
                Text = "No hay tablets ni celulares conectados en este momento.\nAbre la pestaña 'Conectar Nuevo (QR y Red)' y escanea el código QR desde tu móvil o tablet.",
                Font = new Font("Segoe UI", 9.8f),
                ForeColor = UITheme.TextMuted,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                BackColor = UITheme.SurfaceColor,
                Visible = true
            };
            cardTabla.Controls.Add(lblSinDispositivos);
            lblSinDispositivos.BringToFront();

            pnlTabConectados.Controls.Add(cardTabla);
            pnlTabConectados.Controls.Add(pnlKpis);
            parent.Controls.Add(pnlTabConectados);
        }

        private Label CrearTarjetaKpi(Panel parent, string titulo, string valorInicial, Color colorValor, int x, int width)
        {
            RoundedPanel card = new RoundedPanel
            {
                Location = new Point(x, 0),
                Size = new Size(width, 74),
                BackColor = UITheme.PanelBackground,
                Radius = 10
            };

            Label lblTit = new Label
            {
                Text = titulo,
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(14, 12),
                AutoSize = true
            };
            card.Controls.Add(lblTit);

            Label lblVal = new Label
            {
                Text = valorInicial,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = colorValor,
                Location = new Point(14, 34),
                Size = new Size(width - 28, 26)
            };
            card.Controls.Add(lblVal);
            parent.Controls.Add(card);
            return lblVal;
        }

        private void ConstruirTabQR(Panel parent)
        {
            pnlTabQR = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Visible = false
            };

            // Columna izquierda: QR y URL
            RoundedPanel pnlQR = new RoundedPanel
            {
                Location = new Point(0, 0),
                Size = new Size(360, 495),
                BackColor = UITheme.PanelBackground,
                Radius = 12
            };

            Label lblTituloQR = new Label
            {
                Text = "CÓDIGO QR DE CONEXIÓN",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            pnlQR.Controls.Add(lblTituloQR);

            Panel pnlWhiteQR = new Panel
            {
                Location = new Point(45, 50),
                Size = new Size(270, 270),
                BackColor = Color.White,
                Padding = new Padding(10)
            };
            picQR = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White
            };
            pnlWhiteQR.Controls.Add(picQR);
            pnlQR.Controls.Add(pnlWhiteQR);

            Label lblSelectIP = new Label
            {
                Text = "Dirección IP de esta Caja:",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(18, 332),
                AutoSize = true
            };
            pnlQR.Controls.Add(lblSelectIP);

            cboIPs = new ComboBox
            {
                Location = new Point(18, 354),
                Size = new Size(324, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            UITheme.StyleComboBox(cboIPs);
            cboIPs.SelectedIndexChanged += (s, e) => ActualizarQR();
            pnlQR.Controls.Add(cboIPs);

            txtUrl = new TextBox
            {
                Location = new Point(18, 394),
                Size = new Size(246, 28),
                ReadOnly = true,
                BackColor = UITheme.InputBackground,
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Consolas", 10f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle
            };
            pnlQR.Controls.Add(txtUrl);

            Button btnCopiar = new Button
            {
                Text = "Copiar",
                Location = new Point(270, 393),
                Size = new Size(72, 29),
                BackColor = UITheme.SurfaceColor,
                ForeColor = UITheme.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnCopiar.FlatAppearance.BorderColor = UITheme.BorderColor;
            btnCopiar.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(txtUrl.Text))
                {
                    Clipboard.SetText(txtUrl.Text);
                    MessageBox.Show("Enlace copiado al portapapeles.", "Copiado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            pnlQR.Controls.Add(btnCopiar);

            RoundedButton btnProbarNavegador = new RoundedButton
            {
                Text = "🌐  PROBAR EN ESTA PC",
                Location = new Point(18, 436),
                Size = new Size(324, 40),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.LightenColor(UITheme.PrimaryColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.PrimaryColor, 15),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnProbarNavegador.Click += (s, e) =>
            {
                try
                {
                    Process.Start(txtUrl.Text);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("No se pudo abrir el navegador: " + ex.Message);
                }
            };
            pnlQR.Controls.Add(btnProbarNavegador);

            // Columna derecha: Guía clara y bien espaciada
            RoundedPanel pnlGuia = new RoundedPanel
            {
                Location = new Point(376, 0),
                Size = new Size(508, 495),
                BackColor = UITheme.PanelBackground,
                Radius = 12
            };

            Label lblTituloGuia = new Label
            {
                Text = "PASOS PARA CONECTAR TABLETS O CELULARES",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(22, 16),
                AutoSize = true
            };
            pnlGuia.Controls.Add(lblTituloGuia);

            int yStep = 56;
            AgregarPasoGuia(pnlGuia, "1", "Conectar al mismo Wi-Fi",
                "Asegúrese de que el celular o tablet esté conectado a la misma red Wi-Fi de esta PC de Caja.", yStep);
            yStep += 88;
            AgregarPasoGuia(pnlGuia, "2", "Escanear el código QR",
                "Abra la cámara o Google Chrome en el dispositivo y escanee el código QR de la izquierda (o escriba la URL).", yStep);
            yStep += 88;
            AgregarPasoGuia(pnlGuia, "3", "Instalar como App (Pantalla Completa)",
                "En Chrome, toque los 3 puntos (⋮) y seleccione 'Agregar a pantalla principal' para usarla como aplicación.", yStep);
            yStep += 88;
            AgregarPasoGuia(pnlGuia, "4", "Monitoreo en Tiempo Real",
                "Una vez abierta, el dispositivo aparecerá automáticamente en la pestaña 'Dispositivos Conectados' mostrando el usuario activo.", yStep);

            pnlTabQR.Controls.Add(pnlQR);
            pnlTabQR.Controls.Add(pnlGuia);
            parent.Controls.Add(pnlTabQR);
        }

        private void AgregarPasoGuia(Panel parent, string numero, string titulo, string descripcion, int y)
        {
            RoundedPanel badge = new RoundedPanel
            {
                Location = new Point(22, y),
                Size = new Size(34, 34),
                BackColor = Color.FromArgb(24, 52, 86),
                Radius = 17
            };
            Label lblNum = new Label
            {
                Text = numero,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            badge.Controls.Add(lblNum);
            parent.Controls.Add(badge);

            Label lblTit = new Label
            {
                Text = titulo,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(68, y),
                Size = new Size(416, 22)
            };
            parent.Controls.Add(lblTit);

            Label lblDesc = new Label
            {
                Text = descripcion,
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(68, y + 23),
                Size = new Size(416, 46)
            };
            parent.Controls.Add(lblDesc);
        }

        private void ConstruirTabHistorial(Panel parent)
        {
            pnlTabHistorial = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Visible = false
            };

            RoundedPanel cardHist = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.PanelBackground,
                Radius = 12,
                Padding = new Padding(16, 46, 16, 16)
            };

            Label lblTituloLogs = new Label
            {
                Text = "HISTORIAL DE PEDIDOS RECIBIDOS DESDE TABLETS",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(16, 14),
                AutoSize = true
            };
            cardHist.Controls.Add(lblTituloLogs);

            dgvLogs = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = UITheme.SurfaceColor,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            UITheme.StyleDataGridView(dgvLogs);
            dgvLogs.RowTemplate.Height = 34;

            dgvLogs.Columns.Add("Hora", "Hora");
            dgvLogs.Columns.Add("Pedido", "N°");
            dgvLogs.Columns.Add("Vendedor", "Vendedor");
            dgvLogs.Columns.Add("Total", "Total ($)");
            dgvLogs.Columns.Add("Nota", "Mesa / Nota");

            dgvLogs.Columns["Hora"].FillWeight = 16;
            dgvLogs.Columns["Pedido"].FillWeight = 12;
            dgvLogs.Columns["Vendedor"].FillWeight = 24;
            dgvLogs.Columns["Total"].FillWeight = 18;
            dgvLogs.Columns["Nota"].FillWeight = 30;

            cardHist.Controls.Add(dgvLogs);
            pnlTabHistorial.Controls.Add(cardHist);
            parent.Controls.Add(pnlTabHistorial);
        }

        private void CargarDatos()
        {
            if (!TabletServerService.IsRunning)
            {
                TabletServerService.Iniciar(DatabaseHelper.ObtenerPuertoTablets());
            }

            cboIPs.Items.Clear();
            var ips = TabletServerService.ObtenerDireccionesIPLocales();
            foreach (var ip in ips)
            {
                cboIPs.Items.Add(ip);
            }

            string ipPrincipal = TabletServerService.ObtenerIPPrincipal();
            int idx = cboIPs.Items.IndexOf(ipPrincipal);
            if (idx >= 0) cboIPs.SelectedIndex = idx;
            else if (cboIPs.Items.Count > 0) cboIPs.SelectedIndex = 0;

            ActualizarQR();
            RefrescarEnVivo();
        }

        private void ActualizarQR()
        {
            string ip = cboIPs.SelectedItem != null ? cboIPs.SelectedItem.ToString() : TabletServerService.ObtenerIPPrincipal();
            string url = TabletServerService.ObtenerUrlServidor(ip);
            txtUrl.Text = url;

            if (picQR.Image != null) picQR.Image.Dispose();
            picQR.Image = TabletServerService.GenerarCodigoQR(url, 250, 250);
        }

        private void RefrescarEnVivo()
        {
            // 1. Estado servidor
            int puerto = TabletServerService.IsRunning ? TabletServerService.Puerto : DatabaseHelper.ObtenerPuertoTablets();
            lblKpiServidor.Text = TabletServerService.IsRunning
                ? string.Format("🟢 Activo (Puerto {0})", puerto)
                : "🔴 Servidor Inactivo";
            lblKpiServidor.ForeColor = TabletServerService.IsRunning
                ? Color.FromArgb(52, 211, 153)
                : UITheme.DangerColor;

            // 2. Dispositivos conectados en tiempo real
            var dispositivos = TabletServerService.ObtenerDispositivosConectados();
            btnTabConectados.Text = string.Format("📡  Dispositivos Conectados ({0})", dispositivos.Count);
            lblKpiDispositivos.Text = string.Format("{0} {1}", dispositivos.Count, dispositivos.Count == 1 ? "activo ahora" : "activos ahora");

            dgvDispositivos.Rows.Clear();
            if (dispositivos.Count == 0)
            {
                lblSinDispositivos.Visible = true;
            }
            else
            {
                lblSinDispositivos.Visible = false;
                DateTime ahora = DateTime.Now;
                foreach (var d in dispositivos)
                {
                    int seg = Math.Max(0, (int)(ahora - d.UltimoPing).TotalSeconds);
                    string estadoTxt = seg <= 15
                        ? string.Format("🟢 Activo (hace {0}s)", seg)
                        : string.Format("🟡 En espera (hace {0}s)", seg);
                    string usuarioTxt = d.Autenticado
                        ? "👤 " + d.UsuarioActivo
                        : "🔒 En pantalla de PIN";

                    dgvDispositivos.Rows.Add(
                        d.Dispositivo,
                        d.Ip,
                        d.Puesto,
                        usuarioTxt,
                        estadoTxt
                    );
                }
            }

            // 3. Historial de pedidos
            var logs = TabletServerService.ObtenerHistorialPedidos();
            lblKpiPedidos.Text = string.Format("{0} {1}", logs.Count, logs.Count == 1 ? "pedido" : "pedidos");

            dgvLogs.Rows.Clear();
            foreach (var log in logs)
            {
                dgvLogs.Rows.Add(
                    log.Hora.ToString("HH:mm:ss"),
                    "#" + log.IdPedido,
                    log.Vendedor,
                    log.Total.ToString("C"),
                    log.Nota ?? ""
                );
            }
        }
    }
}
