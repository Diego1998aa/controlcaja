using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class MainForm : Form
    {
        private DataGridView dgvCola;
        private Timer tmrMonitor;
        private Label lblEstadoCaja;
        private Label lblEfectivoCaja;
        private Label lblVendidoTurno;
        private Label lblPedidosCola;
        private RoundedButton btnAbrirCaja;
        private RoundedButton btnMovimientoCaja;
        private RoundedButton btnArqueoCaja;
        private RoundedButton btnTablets;
        private RoundedButton btnGavetaCaja;
        private FlowLayoutPanel pnlAlertas;
        private Label lblAlertaTitulo;
        private Label lblReloj;
        private int _ultimoConteoPendientes = -1;

        public MainForm()
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;
            this.Text = "ZyncPOS - Control de Caja y Ventas";
            UITheme.AplicarIcono(this);

            try
            {
                TabletServerService.Iniciar(SistemaPOS.Data.DatabaseHelper.ObtenerPuertoTablets());
                TabletServerService.OnNuevoPedidoRecibido += TabletServer_OnNuevoPedidoRecibido;
                this.FormClosing += MainForm_FormClosing;
            }
            catch { }

            IniciarMonitor();
        }

        private void InitializeComponent()
        {
            this.AutoScaleMode = AutoScaleMode.None;
            this.Size = new Size(1280, 750);
            this.MinimumSize = new Size(1050, 650);
            this.BackColor = UITheme.DarkBackground;
            this.KeyPreview = true;
            this.KeyDown += MainForm_KeyDown;

            // ==========================================
            // SIDEBAR IZQUIERDA
            // ==========================================
            Panel sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 232,
                BackColor = UITheme.SidebarBackground
            };

            // Logo en sidebar
            sidebar.Controls.Add(UITheme.CrearSidebarLogoPanel("CAJA Y VENTAS"));

            FlowLayoutPanel sidebarItems = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = false,
                BackColor = Color.Transparent,
                Padding = new Padding(10, 14, 10, 8)
            };
            sidebarItems.Resize += (s, e) =>
            {
                int w = Math.Max(120, sidebarItems.ClientSize.Width - sidebarItems.Padding.Horizontal);
                foreach (Control c in sidebarItems.Controls)
                    c.Width = w;
            };

            // Botón cerrar sesión al fondo
            Panel logoutPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 118,
                BackColor = Color.Transparent,
                Padding = new Padding(10, 8, 10, 10)
            };
            SidebarItem btnLogout = new SidebarItem("\uE8AB", "Cerrar Sesión", CerrarSesion, false, true);
            btnLogout.Margin = new Padding(0);
            btnLogout.Dock = DockStyle.Top;
            logoutPanel.Controls.Add(btnLogout);
            SidebarItem btnTema = new SidebarItem(ThemeEngine.IconoTemaOpuesto, ThemeEngine.NombreTemaOpuesto, () => ThemeEngine.AlternarTema(this));
            btnTema.Margin = new Padding(0);
            btnTema.Dock = DockStyle.Top;
            logoutPanel.Controls.Add(btnTema);
            sidebar.Controls.Add(logoutPanel);

            // Items del menú de navegación
            var menuItems = new List<SidebarItem>();
            menuItems.Add(new SidebarItem("\uE8A5", "Cola de Cobro", () => { }, true));

            if (SesionActual.TienePermiso(Permiso.GestionarCaja))
            {
                menuItems.Add(new SidebarItem("💵", "Control de Caja", AbrirControlCaja));
                menuItems.Add(new SidebarItem("📜", "Historial Turnos", () => AbrirForm(new HistorialTurnosForm())));
            }

            if (SesionActual.TienePermiso(Permiso.CrearPedidos))
                menuItems.Add(new SidebarItem("\U0001F4B3", "Terminal Venta", () => AbrirForm(new TerminalVentaForm())));

            if (SesionActual.TienePermiso(Permiso.EditarProductos))
                menuItems.Add(new SidebarItem("\U0001F4E6", "Productos", () => AbrirForm(new InventarioForm())));

            if (SesionActual.TienePermiso(Permiso.VerUsuarios))
                menuItems.Add(new SidebarItem("\U0001F465", "Usuarios", () => AbrirForm(new UsuariosForm())));

            if (SesionActual.TienePermiso(Permiso.VerReportes))
            {
                menuItems.Add(new SidebarItem("\U0001F4CA", "Reportes", () => AbrirForm(new ReportesForm())));
                menuItems.Add(new SidebarItem("\U0001F6E1", "Auditoría", () => AbrirForm(new HistorialAuditoriaForm())));
            }

            if (SesionActual.TienePermiso(Permiso.ConfigurarSistema))
                menuItems.Add(new SidebarItem("\u2699", "Configuración", () => AbrirForm(new ConfiguracionForm())));

            menuItems.Add(new SidebarItem("\U0001F52C", "Diagnóstico Escáner", () => AbrirForm(new ScannerTestForm())));

            foreach (SidebarItem item in menuItems)
                sidebarItems.Controls.Add(item);

            sidebar.Controls.Add(sidebarItems);

            // ==========================================
            // HEADER BAR
            // ==========================================
            string rolTexto = SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.Rol : "";
            string nombreUsuario = SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.NombreCompleto : "";
            Panel header = UITheme.CrearHeaderBar("Control de Caja y Cobro", string.Format("Bienvenido(a), {0} ({1})", nombreUsuario, rolTexto));

            lblReloj = new Label
            {
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                AutoSize = true,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(900, 20)
            };
            header.Controls.Add(lblReloj);
            lblReloj.BringToFront();
            header.Resize += (s, e) =>
            {
                lblReloj.Location = new Point(header.Width - lblReloj.PreferredWidth - 25, 20);
            };

            // ==========================================
            // CONTENIDO PRINCIPAL
            // ==========================================
            Panel contenido = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.DarkBackground,
                Padding = new Padding(20, 15, 20, 15)
            };

            // 1. KPIs de Caja en la parte superior
            FlowLayoutPanel pnlKPIs = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 104,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 0, 0, 10)
            };

            Panel card1 = UITheme.CrearTarjetaKPI("Estado de Caja", "🔒", UITheme.PrimaryColor, ref lblEstadoCaja, 260);
            Panel card2 = UITheme.CrearTarjetaKPI("Efectivo en Caja", "💵", UITheme.SuccessColor, ref lblEfectivoCaja, 260);
            Panel card3 = UITheme.CrearTarjetaKPI("Total Vendido Turno", "🛍️", UITheme.AccentColor, ref lblVendidoTurno, 260);
            Panel card4 = UITheme.CrearTarjetaKPI("Pedidos en Espera", "⏳", ThemeEngine.C(245, 158, 11), ref lblPedidosCola, 260);

            pnlKPIs.Controls.Add(card1);
            pnlKPIs.Controls.Add(card2);
            pnlKPIs.Controls.Add(card3);
            pnlKPIs.Controls.Add(card4);

            pnlKPIs.Resize += (s, e) =>
            {
                int totalW = pnlKPIs.ClientSize.Width - 48;
                int cardW = Math.Max(220, Math.Min(360, totalW / 4));
                card1.Width = cardW;
                card2.Width = cardW;
                card3.Width = cardW;
                card4.Width = cardW;
            };

            // 2. Barra de Acciones de Caja (Apertura, Movimiento, Arqueo)
            Panel pnlAccionesCaja = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(12, 6, 12, 6)
            };

            btnAbrirCaja = new RoundedButton
            {
                Text = "💵 ABRIR CAJA (FONDO INICIAL)",
                Location = new Point(12, 6),
                Size = new Size(250, 40),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Radius = 7,
                Cursor = Cursors.Hand
            };
            btnAbrirCaja.Click += (s, e) => AbrirCajaDialog();

            btnMovimientoCaja = new RoundedButton
            {
                Text = "💸 CAJA CHICA / GASTOS",
                Location = new Point(12, 6),
                Size = new Size(230, 40),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = ThemeEngine.C(79, 70, 229),
                HoverColor = ThemeEngine.C(99, 102, 241),
                PressColor = ThemeEngine.C(67, 56, 202),
                Radius = 7,
                Cursor = Cursors.Hand
            };
            btnMovimientoCaja.Click += (s, e) => AbrirMovimientoCajaDialog();

            btnArqueoCaja = new RoundedButton
            {
                Text = "📊 ARQUEO / CIERRE (F11)",
                Location = new Point(252, 6),
                Size = new Size(225, 40),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = UITheme.AccentColor,
                HoverColor = UITheme.LightenColor(UITheme.AccentColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.AccentColor, 15),
                Radius = 7,
                Cursor = Cursors.Hand
            };
            btnArqueoCaja.Click += (s, e) => AbrirArqueoCierreDialog();

            btnTablets = new RoundedButton
            {
                Text = "📱 TABLETS (F9)",
                Location = new Point(487, 6),
                Size = new Size(155, 40),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = ThemeEngine.C(14, 165, 233),
                HoverColor = ThemeEngine.C(56, 189, 248),
                PressColor = ThemeEngine.C(2, 132, 199),
                Radius = 7,
                Cursor = Cursors.Hand
            };
            btnTablets.Click += (s, e) => AbrirTabletsDialog();

            btnGavetaCaja = new RoundedButton
            {
                Text = "🔓 GAVETA (F12)",
                Location = new Point(652, 6),
                Size = new Size(155, 40),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = ThemeEngine.C(16, 185, 129),
                HoverColor = ThemeEngine.C(52, 211, 153),
                PressColor = ThemeEngine.C(5, 150, 105),
                Radius = 7,
                Cursor = Cursors.Hand
            };
            btnGavetaCaja.Click += (s, e) => AbrirGavetaManual();

            pnlAccionesCaja.Controls.Add(btnAbrirCaja);
            pnlAccionesCaja.Controls.Add(btnMovimientoCaja);
            pnlAccionesCaja.Controls.Add(btnArqueoCaja);
            pnlAccionesCaja.Controls.Add(btnTablets);
            pnlAccionesCaja.Controls.Add(btnGavetaCaja);

            Panel sepCaja = new Panel { Dock = DockStyle.Top, Height = 10 };

            // 3. Grid de Cola de Cobro y sus acciones
            Panel pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(15)
            };

            // Barra superior del Grid (Título + Botones de Cobrar / Descartar)
            Panel pnlBarraGrid = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = Color.Transparent
            };

            Label lblTituloCola = new Label
            {
                Text = "PEDIDOS PENDIENTES DE COBRO (COLA)",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(0, 10),
                AutoSize = true
            };

            RoundedButton btnCobrarSeleccionado = new RoundedButton
            {
                Text = "✔ COBRAR (F10 / Enter)",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Size = new Size(195, 36),
                Radius = 6,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlGrid.Width - 450, 4),
                Cursor = Cursors.Hand
            };
            btnCobrarSeleccionado.Click += (s, e) => CobrarPedidoSeleccionado();

            RoundedButton btnDescartar = new RoundedButton
            {
                Text = "✕ DESCARTAR (Supr)",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.DangerColor, 15),
                Size = new Size(165, 36),
                Radius = 6,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlGrid.Width - 245, 4),
                Cursor = Cursors.Hand
            };
            btnDescartar.Click += (s, e) => DescartarPedidoSeleccionado();

            RoundedButton btnRefrescar = new RoundedButton
            {
                Text = "⟳ F5",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ButtonColor = UITheme.SecondaryColor,
                HoverColor = UITheme.LightenColor(UITheme.SecondaryColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SecondaryColor, 15),
                Size = new Size(72, 36),
                Radius = 6,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlGrid.Width - 75, 4),
                Cursor = Cursors.Hand
            };
            btnRefrescar.Click += (s, e) => ActualizarDatos();

            pnlBarraGrid.Resize += (s, e) =>
            {
                btnRefrescar.Location = new Point(pnlBarraGrid.Width - btnRefrescar.Width, 4);
                btnDescartar.Location = new Point(btnRefrescar.Left - btnDescartar.Width - 10, 4);
                btnCobrarSeleccionado.Location = new Point(btnDescartar.Left - btnCobrarSeleccionado.Width - 10, 4);
            };

            TextBox txtScanPedido = new TextBox
            {
                Location = new Point(365, 8),
                Size = new Size(155, 28),
                Font = new Font("Segoe UI", 9.5f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            UITheme.StyleTextBox(txtScanPedido);
            txtScanPedido.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    string raw = txtScanPedido.Text.Trim().ToUpper().Replace("PED-", "").Replace("#", "");
                    int idPed;
                    if (int.TryParse(raw, out idPed) && idPed > 0)
                    {
                        txtScanPedido.Clear();
                        ProcesarCobro(idPed);
                    }
                }
            };

            pnlBarraGrid.Controls.Add(lblTituloCola);
            pnlBarraGrid.Controls.Add(txtScanPedido);
            pnlBarraGrid.Controls.Add(btnCobrarSeleccionado);
            pnlBarraGrid.Controls.Add(btnDescartar);
            pnlBarraGrid.Controls.Add(btnRefrescar);

            Label lblInstruccion = new Label
            {
                Text = Data.DatabaseHelper.EsModoControlInterno()
                    ? "Haga doble clic o presione ENTER / F10 sobre el pedido para abrir la ventana de cobro y comprobante interno."
                    : "Haga doble clic o presione ENTER / F10 sobre el pedido para abrir la ventana de cobro y boleta.",
                Font = UITheme.FontSmall,
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 22
            };

            dgvCola = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                Font = new Font("Segoe UI", 11)
            };
            UITheme.StyleDataGridView(dgvCola);

            dgvCola.Columns.Add("Id", "Pedido #");
            dgvCola.Columns.Add("Puesto", "Puesto");
            dgvCola.Columns.Add("Vendedor", "Vendedor");
            dgvCola.Columns.Add("Items", "Ítems");
            dgvCola.Columns.Add("Detalle", "Productos (Vista previa)");
            dgvCola.Columns.Add("Total", "Total CLP");
            dgvCola.Columns.Add("Hora", "Hora");
            dgvCola.Columns.Add("Estado", "Estado");
            dgvCola.Columns[0].FillWeight = 9;
            dgvCola.Columns[1].FillWeight = 11;
            dgvCola.Columns[2].FillWeight = 16;
            dgvCola.Columns[3].FillWeight = 8;
            dgvCola.Columns[4].FillWeight = 26;
            dgvCola.Columns[5].FillWeight = 12;
            dgvCola.Columns[6].FillWeight = 9;
            dgvCola.Columns[7].FillWeight = 9;

            dgvCola.CellDoubleClick += DgvCola_CellDoubleClick;

            pnlGrid.Controls.Add(dgvCola);
            pnlGrid.Controls.Add(lblInstruccion);
            pnlGrid.Controls.Add(pnlBarraGrid);

            // 4. Panel de Alertas de Stock inferior
            Panel pnlAlertaContenedor = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 120,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(15, 6, 15, 6)
            };

            Panel alertaSep = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = UITheme.BorderColor
            };

            lblAlertaTitulo = new Label
            {
                Text = "ALERTAS DE STOCK",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.WarningColor,
                Dock = DockStyle.Top,
                Height = 24
            };

            pnlAlertas = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = Color.Transparent
            };

            pnlAlertaContenedor.Controls.Add(pnlAlertas);
            pnlAlertaContenedor.Controls.Add(lblAlertaTitulo);
            pnlAlertaContenedor.Controls.Add(alertaSep);

            // Ensamblaje en orden
            contenido.Controls.Add(pnlGrid);
            contenido.Controls.Add(pnlAlertaContenedor);
            contenido.Controls.Add(sepCaja);
            contenido.Controls.Add(pnlAccionesCaja);
            contenido.Controls.Add(pnlKPIs);

            this.Controls.Add(contenido);
            this.Controls.Add(header);
            this.Controls.Add(sidebar);
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5)
            {
                ActualizarDatos();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F10)
            {
                CobrarPedidoSeleccionado();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F11)
            {
                AbrirControlCaja();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F9)
            {
                AbrirTabletsDialog();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F12)
            {
                AbrirGavetaManual();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                if (dgvCola.Focused)
                {
                    DescartarPedidoSeleccionado();
                    e.Handled = true;
                }
            }
        }

        private void IniciarMonitor()
        {
            tmrMonitor = new Timer { Interval = 4000 };
            tmrMonitor.Tick += (s, e) =>
            {
                ActualizarDatos();
                if (lblReloj != null)
                    lblReloj.Text = DateTime.Now.ToString("HH:mm:ss");
            };
            tmrMonitor.Start();
            ActualizarDatos();
            if (lblReloj != null)
                lblReloj.Text = DateTime.Now.ToString("HH:mm:ss");
        }

        private void ActualizarDatos()
        {
            // 1. Cargar cola de pedidos pendientes
            var pendientes = PedidoService.ObtenerPendientes();

            // Alerta sonora y visual si llegó un nuevo pedido a la cola
            if (_ultimoConteoPendientes >= 0 && pendientes.Count > _ultimoConteoPendientes)
            {
                try
                {
                    System.Media.SystemSounds.Asterisk.Play();
                }
                catch { }

                if (lblAlertaTitulo != null)
                {
                    lblAlertaTitulo.Text = string.Format("🔔 ¡NUEVO PEDIDO RECIBIDO EN COLA! ({0} pendientes)", pendientes.Count);
                    lblAlertaTitulo.ForeColor = ThemeEngine.C(56, 189, 248);
                }
            }
            _ultimoConteoPendientes = pendientes.Count;

            int filaSeleccionada = dgvCola.SelectedRows.Count > 0 ? dgvCola.SelectedRows[0].Index : -1;

            dgvCola.Rows.Clear();
            foreach (var p in pendientes)
            {
                TimeSpan espera = DateTime.Now - p.Fecha;
                if (espera < TimeSpan.Zero) espera = TimeSpan.Zero;
                string preview = string.IsNullOrWhiteSpace(p.ResumenProductos) ? (p.Nota ?? "") : p.ResumenProductos;
                if (!string.IsNullOrWhiteSpace(p.Nota) && !string.IsNullOrWhiteSpace(p.ResumenProductos))
                    preview = p.ResumenProductos + " (" + p.Nota + ")";

                int idx = dgvCola.Rows.Add(
                    p.IdPedido,
                    string.IsNullOrWhiteSpace(p.Puesto) ? "Caja" : p.Puesto,
                    p.NombreVendedor,
                    p.CantidadItems,
                    preview,
                    p.Total.ToString("C0"),
                    p.Fecha.ToString("HH:mm"),
                    p.Estado
                );

                if (p.Estado == "EN_COBRO")
                    dgvCola.Rows[idx].DefaultCellStyle.ForeColor = ThemeEngine.C(56, 189, 248);
                else if (espera.TotalMinutes > 10)
                    dgvCola.Rows[idx].DefaultCellStyle.ForeColor = UITheme.DangerColor;
                else if (espera.TotalMinutes > 5)
                    dgvCola.Rows[idx].DefaultCellStyle.ForeColor = UITheme.WarningColor;
            }

            if (filaSeleccionada >= 0 && filaSeleccionada < dgvCola.Rows.Count)
            {
                dgvCola.Rows[filaSeleccionada].Selected = true;
            }
            else if (dgvCola.Rows.Count > 0)
            {
                dgvCola.Rows[0].Selected = true;
            }

            lblPedidosCola.Text = pendientes.Count.ToString();

            // 2. Cargar estado de caja y KPIs
            TurnoCaja turno = CajaService.ObtenerTurnoActivo();
            if (turno != null)
            {
                ResumenTurnoCaja res = CajaService.ObtenerResumenTurno(turno.IdTurno);
                lblEstadoCaja.Text = string.Format("Turno #{0} (Abierto)", turno.IdTurno);
                lblEstadoCaja.ForeColor = UITheme.SuccessColor;

                decimal esperado = res != null ? res.EfectivoEsperado : turno.MontoInicial;
                decimal vendido = res != null ? res.TotalVendido : 0;

                lblEfectivoCaja.Text = string.Format("{0:C0}", esperado);
                lblVendidoTurno.Text = string.Format("{0:C0}", vendido);

                btnAbrirCaja.Visible = false;
                btnMovimientoCaja.Visible = true;
                btnArqueoCaja.Visible = true;
            }
            else
            {
                lblEstadoCaja.Text = "Caja Cerrada";
                lblEstadoCaja.ForeColor = UITheme.DangerColor;
                lblEfectivoCaja.Text = "$0";
                lblVendidoTurno.Text = "$0";

                btnAbrirCaja.Visible = true;
                btnMovimientoCaja.Visible = false;
                btnArqueoCaja.Visible = false;
            }

            ActualizarAlertas();
        }

        private void ActualizarAlertas()
        {
            int diasUrgente = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaUrgente", 7);
            int diasPreventivo = DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaPreventiva", 15);
            int totalVencidos, totalUrgentes, totalPreventivos;
            ProductoService.ContarAlertasVencimiento(out totalVencidos, out totalUrgentes, out totalPreventivos, diasUrgente, diasPreventivo);
            var productosBajoStock = ProductoService.ObtenerConBajoStock();
            pnlAlertas.Controls.Clear();

            int totalPorVencer = totalUrgentes + totalPreventivos;
            int totalAlertas = (totalVencidos > 0 ? 1 : 0) + (totalPorVencer > 0 ? 1 : 0) + productosBajoStock.Count;

            if (totalAlertas == 0)
            {
                lblAlertaTitulo.Text = "SIN ALERTAS ACTIVAS";
                lblAlertaTitulo.ForeColor = UITheme.SuccessColor;
                pnlAlertas.Controls.Add(new Label
                {
                    Text = "\u2705  Inventario y fechas de caducidad en perfecto orden",
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = UITheme.TextSecondary,
                    AutoSize = true,
                    Margin = new Padding(5)
                });
                return;
            }

            if (totalVencidos > 0)
            {
                lblAlertaTitulo.Text = string.Format("🚨 ALERTAS CRÍTICAS: {0} VENCIDO(S)  •  {1} CRÍTICOS ({2}d)  •  {3} PRÓXIMOS ({4}d)  •  {5} STOCK BAJO",
                    totalVencidos, totalUrgentes, diasUrgente, totalPreventivos, diasPreventivo, productosBajoStock.Count);
                lblAlertaTitulo.ForeColor = UITheme.DangerColor;
            }
            else if (totalUrgentes > 0)
            {
                lblAlertaTitulo.Text = string.Format("🟠 ALERTAS: {0} POR VENCER ({1}d)  •  {2} PREV. ({3}d)  •  {4} STOCK BAJO",
                    totalUrgentes, diasUrgente, totalPreventivos, diasPreventivo, productosBajoStock.Count);
                lblAlertaTitulo.ForeColor = ThemeEngine.C(249, 115, 22);
            }
            else if (totalPreventivos > 0)
            {
                lblAlertaTitulo.Text = string.Format("⚠️ ALERTAS: {0} PRÓXIMOS A VENCER ({1}d)  •  {2} STOCK BAJO",
                    totalPreventivos, diasPreventivo, productosBajoStock.Count);
                lblAlertaTitulo.ForeColor = UITheme.WarningColor;
            }
            else
            {
                lblAlertaTitulo.Text = string.Format("ALERTAS DE STOCK ({0})", productosBajoStock.Count);
                lblAlertaTitulo.ForeColor = UITheme.WarningColor;
            }

            // 1. Tarjeta destacada de Lotes Vencidos (Rojo)
            if (totalVencidos > 0)
            {
                Panel cardVencidos = CrearTarjetaAlertaEspecial(
                    "🔴 VENCIDOS",
                    string.Format("{0} Lote(s) Caducado(s)", totalVencidos),
                    "Haga clic para retirar como merma →",
                    UITheme.DangerColor,
                    ThemeEngine.C(52, 24, 28),
                    () => AbrirForm(new InventarioForm("🔴 Solo Vencidos"))
                );
                pnlAlertas.Controls.Add(cardVencidos);
            }

            // 2. Tarjeta Crítica (Naranjo - <= diasUrgente)
            if (totalUrgentes > 0)
            {
                Panel cardUrgentes = CrearTarjetaAlertaEspecial(
                    string.Format("🟠 CRÍTICO {0}D", diasUrgente),
                    string.Format("{0} Producto(s) en {1} días", totalUrgentes, diasUrgente),
                    "Haga clic para revisar →",
                    ThemeEngine.C(249, 115, 22),
                    ThemeEngine.C(62, 34, 18),
                    () => AbrirForm(new InventarioForm(string.Format("🟠 Críticos ({0}d)", diasUrgente)))
                );
                pnlAlertas.Controls.Add(cardUrgentes);
            }

            // 3. Tarjeta Preventiva (Amarillo - <= diasPreventivo)
            if (totalPreventivos > 0)
            {
                Panel cardPorVencer = CrearTarjetaAlertaEspecial(
                    string.Format("⚠️ PREV. {0}D", diasPreventivo),
                    string.Format("{0} Producto(s) en {1} días", totalPreventivos, diasPreventivo),
                    "Haga clic para liquidar →",
                    ThemeEngine.C(245, 158, 11),
                    ThemeEngine.C(55, 42, 20),
                    () => AbrirForm(new InventarioForm(string.Format("⚠️ Próximos a vencer ({0}d)", diasPreventivo)))
                );
                pnlAlertas.Controls.Add(cardPorVencer);
            }

            // 3. Tarjetas de Bajo Stock
            foreach (var p in productosBajoStock)
            {
                bool sinStock = p.SinStock();
                Color colorBorde = sinStock ? UITheme.DangerColor : UITheme.WarningColor;
                string icono = sinStock ? "AGOTADO" : "BAJO";

                Panel card = new Panel
                {
                    Size = new Size(190, 72),
                    BackColor = ThemeEngine.C(40, 50, 65),
                    Margin = new Padding(4),
                    Padding = new Padding(6),
                    Cursor = Cursors.Hand
                };

                Panel barra = new Panel
                {
                    Dock = DockStyle.Left,
                    Width = 4,
                    BackColor = colorBorde
                };

                Label lblEstado = new Label
                {
                    Text = icono,
                    Font = new Font("Segoe UI", 7, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = colorBorde,
                    AutoSize = false,
                    Size = new Size(58, 16),
                    Location = new Point(12, 6),
                    TextAlign = ContentAlignment.MiddleCenter
                };

                Label lblNombre = new Label
                {
                    Text = p.Nombre,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = Color.White,
                    AutoSize = false,
                    Size = new Size(165, 18),
                    Location = new Point(12, 25)
                };

                Label lblDetalle = new Label
                {
                    Text = string.Format("Stock: {0}  |  Mín: {1}", p.StockActual, p.StockMinimo),
                    Font = new Font("Segoe UI", 8),
                    ForeColor = UITheme.TextSecondary,
                    AutoSize = false,
                    Size = new Size(165, 16),
                    Location = new Point(12, 45)
                };

                Action verInventario = () => AbrirForm(new InventarioForm());
                card.Click += (s, e) => verInventario();
                lblEstado.Click += (s, e) => verInventario();
                lblNombre.Click += (s, e) => verInventario();
                lblDetalle.Click += (s, e) => verInventario();

                card.Controls.Add(lblEstado);
                card.Controls.Add(lblNombre);
                card.Controls.Add(lblDetalle);
                card.Controls.Add(barra);

                pnlAlertas.Controls.Add(card);
            }
        }

        private Panel CrearTarjetaAlertaEspecial(string badge, string titulo, string subtitulo, Color colorBorde, Color fondo, Action onClick)
        {
            Panel card = new Panel
            {
                Size = new Size(215, 72),
                BackColor = fondo,
                Margin = new Padding(4),
                Padding = new Padding(6),
                Cursor = Cursors.Hand
            };

            Panel barra = new Panel
            {
                Dock = DockStyle.Left,
                Width = 5,
                BackColor = colorBorde
            };

            Label lblBadge = new Label
            {
                Text = badge,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = colorBorde,
                AutoSize = false,
                Size = new Size(88, 16),
                Location = new Point(12, 6),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblTitulo = new Label
            {
                Text = titulo,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(190, 20),
                Location = new Point(12, 26)
            };

            Label lblSub = new Label
            {
                Text = subtitulo,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Italic),
                ForeColor = UITheme.TextSecondary,
                AutoSize = false,
                Size = new Size(190, 16),
                Location = new Point(12, 47)
            };

            card.Click += (s, e) => onClick();
            lblBadge.Click += (s, e) => onClick();
            lblTitulo.Click += (s, e) => onClick();
            lblSub.Click += (s, e) => onClick();

            card.Controls.Add(lblBadge);
            card.Controls.Add(lblTitulo);
            card.Controls.Add(lblSub);
            card.Controls.Add(barra);

            return card;
        }

        private void AbrirGavetaManual()
        {
            if (!SesionActual.TienePermiso(Permiso.GestionarCaja) && !SesionActual.TienePermiso(Permiso.ProcesarCobros))
            {
                MessageBox.Show("No cuenta con permisos de caja para abrir la gaveta de dinero.", "Acceso Restringido",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                TicketPrinterService.AbrirGaveta();
                AuditoriaService.Registrar("APERTURA_MANUAL_GAVETA", "Caja", "Apertura manual de gaveta de dinero desde pantalla principal (F12)");
                System.Media.SystemSounds.Beep.Play();
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo enviar la orden de apertura a la impresora:\n" + ex.Message, "Error Gaveta",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvCola_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                int idPedido = Convert.ToInt32(dgvCola.Rows[e.RowIndex].Cells[0].Value);
                ProcesarCobro(idPedido);
            }
        }

        private void CobrarPedidoSeleccionado()
        {
            if (dgvCola.SelectedRows.Count == 0)
            {
                MessageBox.Show("Por favor seleccione un pedido de la lista para cobrar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int idPedido = Convert.ToInt32(dgvCola.SelectedRows[0].Cells[0].Value);
            ProcesarCobro(idPedido);
        }

        private void DescartarPedidoSeleccionado()
        {
            if (dgvCola.SelectedRows.Count == 0) return;

            int idPedido = Convert.ToInt32(dgvCola.SelectedRows[0].Cells[0].Value);
            DialogResult dr = MessageBox.Show(
                string.Format("¿Está seguro de que desea descartar / cancelar el Pedido #{0}?\n\nEsta acción no se puede deshacer.", idPedido),
                "Confirmar Descarte de Pedido",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (dr == DialogResult.Yes)
            {
                Usuario supervisor = SesionActual.UsuarioActivo;
                if (DatabaseHelper.GetConfigBool("Seguridad_AuthAnularPedido", true))
                {
                    supervisor = AutorizacionSupervisorModal.Solicitar(
                        string.Format("Anular / descartar Pedido #{0} de cola", idPedido), this);
                    if (supervisor == null) return;
                }

                PedidoService.CancelarPedido(idPedido);
                AuditoriaService.Registrar("ANULAR_PEDIDO", "ColaPedidos",
                    string.Format("Pedido #{0} descartado de la cola. Autorizado por: {1}",
                        idPedido, supervisor != null ? supervisor.NombreUsuario : "Sistema"));
                ActualizarDatos();
            }
        }

        private void ProcesarCobro(int idPedido)
        {
            // Validar que la caja esté abierta antes de cobrar
            TurnoCaja turno = CajaService.ObtenerTurnoActivo();
            if (turno == null)
            {
                DialogResult dr = MessageBox.Show(
                    "La caja se encuentra CERRADA.\n\nPara poder procesar cobros y registrar el dinero en efectivo o tarjetas, debe realizar la Apertura de Caja ingresando el fondo inicial.\n\n¿Desea abrir la caja ahora?",
                    "Caja Cerrada",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (dr == DialogResult.Yes)
                {
                    using (var fApertura = new AperturaCajaForm())
                    {
                        if (fApertura.ShowDialog(this) != DialogResult.OK)
                            return;
                        ActualizarDatos();
                    }
                }
                else
                {
                    return;
                }
            }

            if (!PedidoService.TomarPedidoParaCobro(idPedido))
            {
                MessageBox.Show("Este pedido ya está siendo cobrado o fue procesado por otro operador.", "Pedido Ocupado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ActualizarDatos();
                return;
            }

            var pedido = PedidoService.ObtenerPedidoPorId(idPedido);
            if (pedido != null)
            {
                var items = new List<ItemVenta>();
                foreach (var det in pedido.Detalles)
                {
                    items.Add(new ItemVenta(det.Producto, det.Cantidad));
                }

                bool cobrado = false;
                try
                {
                    using (var form = new CobrarForm(items, DatabaseHelper.ObtenerTasaIVA(), idPedido))
                    {
                        if (form.ShowDialog() == DialogResult.OK)
                        {
                            cobrado = true;
                        }
                    }
                }
                finally
                {
                    if (!cobrado)
                    {
                        PedidoService.LiberarPedidoEnCobro(idPedido);
                    }
                    ActualizarDatos();
                }
            }
            else
            {
                PedidoService.LiberarPedidoEnCobro(idPedido);
            }
        }

        private void AbrirControlCaja()
        {
            TurnoCaja turno = CajaService.ObtenerTurnoActivo();
            if (turno == null)
            {
                AbrirCajaDialog();
            }
            else
            {
                AbrirArqueoCierreDialog();
            }
        }

        private void AbrirCajaDialog()
        {
            using (var form = new AperturaCajaForm())
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    ActualizarDatos();
                }
            }
        }

        private void AbrirMovimientoCajaDialog()
        {
            using (var form = new MovimientoCajaForm())
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    ActualizarDatos();
                }
            }
        }

        private void AbrirArqueoCierreDialog()
        {
            using (var form = new ArqueoCierreCajaForm())
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    ActualizarDatos();
                }
            }
        }

        private void AbrirForm(Form form)
        {
            form.StartPosition = FormStartPosition.CenterScreen;
            form.ShowDialog();
            ActualizarDatos();
        }

        private void AbrirTabletsDialog()
        {
            using (var form = new ConectarTabletsForm())
            {
                form.ShowDialog(this);
            }
        }

        private void TabletServer_OnNuevoPedidoRecibido(int idPedido, string vendedor, decimal total, string nota)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;

            try
            {
                this.BeginInvoke((Action)(() =>
                {
                    try
                    {
                        System.Media.SystemSounds.Asterisk.Play();
                    }
                    catch { }

                    ActualizarDatos();

                    if (lblAlertaTitulo != null)
                    {
                        string detalle = string.Format("🔔 ¡NUEVO PEDIDO #{0} RECIBIDO DESDE TABLET! Vendedor: {1} | Total: {2:C}{3}",
                            idPedido, vendedor, total, string.IsNullOrEmpty(nota) ? "" : " | " + nota);
                        lblAlertaTitulo.Text = detalle;
                        lblAlertaTitulo.ForeColor = ThemeEngine.C(56, 189, 248);
                    }
                }));
            }
            catch { }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                TabletServerService.OnNuevoPedidoRecibido -= TabletServer_OnNuevoPedidoRecibido;
                TabletServerService.Detener();
            }
            catch { }
        }

        private void CerrarSesion()
        {
            if (MessageBox.Show("¿Está seguro de que desea cerrar la sesión de usuario?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                SesionActual.CerrarSesion();
                if (tmrMonitor != null) tmrMonitor.Stop();
                this.Close();
            }
        }
    }
}
