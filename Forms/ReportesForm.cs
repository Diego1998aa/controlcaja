using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using SistemaPOS.Services;
using SistemaPOS.Models;
using SistemaPOS.Helpers;

namespace SistemaPOS.Forms
{
    public partial class ReportesForm : Form
    {
        private DateTimePicker dtpInicio, dtpFin;
        private DataGridView dgvReporte;
        private CheckBox chkDetalle;
        private TextBox txtBuscar;

        // KPI Cards labels
        private Label lblKpiVentasValor, lblKpiVentasSub;
        private Label lblKpiGananciaValor, lblKpiGananciaSub;
        private Label lblKpiTicketValor, lblKpiTicketSub;
        private Label lblKpiMermasValor, lblKpiMermasSub;
        private Label lblKpiDescuadreValor, lblKpiDescuadreSub;
        private Label lblKpiMetodosEfec, lblKpiMetodosTarj, lblKpiMetodosTrans, lblKpiAnuladas;
        private Label lblAlertasKpi;
        private DataGridView dgvTopVendidos, dgvTopMermas, dgvVendedores, dgvUltimosCierres;

        // Tabla en memoria para búsquedas instantáneas
        private DataTable dtDatosActuales;

        public ReportesForm()
        {
            InitializeComponent();
            this.Load += (s, e) => EstablecerFiltroMesActual();
        }

        private void InitializeComponent()
        {
            this.Text = "Reportes y Analítica de Ventas | ZyncPOS";
            this.Size = new Size(1180, 680);
            this.MinimumSize = new Size(960, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;

            // ══════════════════════════════════════════════
            // 1. HEADER BAR
            // ══════════════════════════════════════════════
            Panel header = UITheme.CrearHeaderBar(
                "📊  Reportes y Estadísticas de Ventas",
                "KPIs financieros en tiempo real, desglose de ventas, reimpresión oficial y exportación a Excel"
            );
            this.Controls.Add(header);

            // Panel contenedor superior (KPIs + Alertas + Filtros)
            Panel pnlTopContainer = new Panel
            {
                Dock = DockStyle.Top,
                Height = 278,
                BackColor = Color.Transparent
            };

            // ══════════════════════════════════════════════
            // 2. KPI DASHBOARD CARDS (6 TARJETAS)
            // ══════════════════════════════════════════════
            TableLayoutPanel pnlKpis = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 105,
                ColumnCount = 6,
                RowCount = 1,
                Padding = new Padding(12, 10, 12, 6),
                BackColor = Color.Transparent
            };
            pnlKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17));
            pnlKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17));
            pnlKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15));
            pnlKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17));
            pnlKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17));
            pnlKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 17));

            // Card 1: Total Ventas
            Panel card1 = CrearKpiCard("💰 VENTAS TOTALES", UITheme.PrimaryColor, out lblKpiVentasValor, out lblKpiVentasSub);
            pnlKpis.Controls.Add(card1, 0, 0);

            // Card 2: Ganancia Estimada
            Panel card2 = CrearKpiCard("📈 UTILIDAD BRUTA", UITheme.SuccessColor, out lblKpiGananciaValor, out lblKpiGananciaSub);
            pnlKpis.Controls.Add(card2, 1, 0);

            // Card 3: Ticket Promedio
            Panel card3 = CrearKpiCard("🏷️ TICKET PROM.", Color.FromArgb(59, 130, 246), out lblKpiTicketValor, out lblKpiTicketSub);
            pnlKpis.Controls.Add(card3, 2, 0);

            // Card 4: Mermas del Período
            Panel card4 = CrearKpiCard("📉 MERMAS PERÍODO", UITheme.DangerColor, out lblKpiMermasValor, out lblKpiMermasSub);
            pnlKpis.Controls.Add(card4, 3, 0);

            // Card 5: Descuadre de Caja
            Panel card5 = CrearKpiCard("⚖️ DESCUADRE CAJA", UITheme.WarningColor, out lblKpiDescuadreValor, out lblKpiDescuadreSub);
            pnlKpis.Controls.Add(card5, 4, 0);

            // Card 6: Métodos de Cobro y Anulaciones
            Panel card6 = CrearKpiCardMetodos(out lblKpiMetodosEfec, out lblKpiMetodosTarj, out lblKpiMetodosTrans, out lblKpiAnuladas);
            pnlKpis.Controls.Add(card6, 5, 0);

            // Barra de Alertas Accionables
            Panel pnlAlertaBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = Color.FromArgb(30, 41, 59),
                Padding = new Padding(15, 4, 15, 4)
            };
            lblAlertasKpi = new Label
            {
                Text = "Cargando alertas de stock y vencimientos...",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = UITheme.WarningColor,
                Dock = DockStyle.Left,
                AutoSize = true
            };
            Button btnIrInventario = new Button
            {
                Text = "📦 Ver Detalle en Inventario →",
                Dock = DockStyle.Right,
                Width = 200,
                FlatStyle = FlatStyle.Flat,
                BackColor = UITheme.SurfaceColor,
                ForeColor = UITheme.AccentColor,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnIrInventario.FlatAppearance.BorderColor = UITheme.BorderColor;
            btnIrInventario.Click += (s, e) => { using (var inv = new InventarioForm()) inv.ShowDialog(this); CargarAlertasAccionables(); };
            pnlAlertaBar.Controls.Add(lblAlertasKpi);
            pnlAlertaBar.Controls.Add(btnIrInventario);

            pnlTopContainer.Controls.Add(pnlAlertaBar);
            pnlTopContainer.Controls.Add(pnlKpis);

            // ══════════════════════════════════════════════
            // 3. BARRA DE FILTROS Y ACCIONES
            // ══════════════════════════════════════════════
            Panel panelFiltros = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(15, 8, 15, 8)
            };

            // Fila 1: Botones de acceso rápido por período
            Label lblAtajos = new Label
            {
                Text = "PERÍODO:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(15, 10),
                AutoSize = true
            };
            panelFiltros.Controls.Add(lblAtajos);

            Button btnHoy = CrearBotonPeriodo("Hoy", (s, e) => EstablecerFiltroHoy());
            btnHoy.Location = new Point(78, 6);
            btnHoy.Width = 52;
            panelFiltros.Controls.Add(btnHoy);

            Button btnAyer = CrearBotonPeriodo("Ayer", (s, e) => EstablecerFiltroAyer());
            btnAyer.Location = new Point(134, 6);
            btnAyer.Width = 54;
            panelFiltros.Controls.Add(btnAyer);

            Button btnSemana = CrearBotonPeriodo("7 días", (s, e) => EstablecerFiltroUltimos7Dias());
            btnSemana.Location = new Point(192, 6);
            btnSemana.Width = 65;
            panelFiltros.Controls.Add(btnSemana);

            Button btnMes = CrearBotonPeriodo("Este Mes", (s, e) => EstablecerFiltroMesActual());
            btnMes.Location = new Point(261, 6);
            btnMes.Width = 75;
            panelFiltros.Controls.Add(btnMes);

            Button btnTodo = CrearBotonPeriodo("Todo", (s, e) => CargarTodoHistorial());
            btnTodo.Location = new Point(340, 6);
            btnTodo.Width = 60;
            panelFiltros.Controls.Add(btnTodo);

            // Selectores de fecha DESDE y HASTA
            Label lblDesde = new Label
            {
                Text = "DESDE:",
                ForeColor = UITheme.TextSecondary,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(480, 10),
                AutoSize = true
            };
            panelFiltros.Controls.Add(lblDesde);

            dtpInicio = new DateTimePicker
            {
                Location = new Point(530, 6),
                Format = DateTimePickerFormat.Short,
                Width = 110,
                Font = UITheme.FontRegular
            };
            UITheme.StyleDateTimePicker(dtpInicio);
            panelFiltros.Controls.Add(dtpInicio);

            Label lblHasta = new Label
            {
                Text = "HASTA:",
                ForeColor = UITheme.TextSecondary,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(650, 10),
                AutoSize = true
            };
            panelFiltros.Controls.Add(lblHasta);

            dtpFin = new DateTimePicker
            {
                Location = new Point(700, 6),
                Format = DateTimePickerFormat.Short,
                Width = 110,
                Font = UITheme.FontRegular
            };
            UITheme.StyleDateTimePicker(dtpFin);
            panelFiltros.Controls.Add(dtpFin);

            chkDetalle = new CheckBox
            {
                Text = "Detalle por venta",
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 9f),
                Location = new Point(825, 8),
                AutoSize = true,
                Checked = true
            };
            chkDetalle.CheckedChanged += (s, e) => BtnGenerar_Click(null, null);
            panelFiltros.Controls.Add(chkDetalle);

            RoundedButton btnGenerar = new RoundedButton
            {
                Text = "🔍 FILTRAR",
                Location = new Point(960, 4),
                Size = new Size(110, 32),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.LightenColor(UITheme.PrimaryColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.PrimaryColor, 15),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnGenerar.Click += BtnGenerar_Click;
            panelFiltros.Controls.Add(btnGenerar);

            // ══════════════════════════════════════════════
            // Fila 2: Buscador en vivo y Botones Operativos
            // ══════════════════════════════════════════════
            Label lblBuscar = new Label
            {
                Text = "BUSCAR:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(15, 52),
                AutoSize = true
            };
            panelFiltros.Controls.Add(lblBuscar);

            txtBuscar = new TextBox
            {
                Location = new Point(78, 48),
                Width = 240,
                Font = new Font("Segoe UI", 9.5f),
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle
            };
            txtBuscar.TextChanged += (s, e) => FiltrarGrillaEnMemoria();
            panelFiltros.Controls.Add(txtBuscar);

            // Botón Ver Detalle
            RoundedButton btnVerDetalle = new RoundedButton
            {
                Text = "👁️ VER DETALLE",
                Location = new Point(335, 45),
                Size = new Size(140, 35),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.LightenColor(UITheme.PrimaryColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.PrimaryColor, 15),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnVerDetalle.Click += (s, e) => AbrirDetalleVentaSeleccionada();
            panelFiltros.Controls.Add(btnVerDetalle);

            // Botón Reimprimir Ticket
            RoundedButton btnReimprimir = new RoundedButton
            {
                Text = "🖨️ REIMPRIMIR TICKET",
                Location = new Point(485, 45),
                Size = new Size(180, 35),
                ButtonColor = Color.FromArgb(16, 185, 129), // Verde Esmeralda
                HoverColor = UITheme.LightenColor(Color.FromArgb(16, 185, 129), 20),
                PressColor = UITheme.DarkenColor(Color.FromArgb(16, 185, 129), 15),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnReimprimir.Click += (s, e) => ReimprimirVentaSeleccionada();
            panelFiltros.Controls.Add(btnReimprimir);

            // Botón Exportar Excel / CSV
            RoundedButton btnExportar = new RoundedButton
            {
                Text = "📊 EXPORTAR A EXCEL",
                Location = new Point(675, 45),
                Size = new Size(175, 35),
                ButtonColor = Color.FromArgb(13, 148, 136), // Teal
                HoverColor = UITheme.LightenColor(Color.FromArgb(13, 148, 136), 20),
                PressColor = UITheme.DarkenColor(Color.FromArgb(13, 148, 136), 15),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnExportar.Click += (s, e) => ExportarAExcelCSV();
            panelFiltros.Controls.Add(btnExportar);

            // Botón Anular Venta
            RoundedButton btnAnular = new RoundedButton
            {
                Text = "❌ ANULAR VENTA",
                Location = new Point(860, 45),
                Size = new Size(150, 35),
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.DangerColor, 15),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnAnular.Click += (s, e) => AnularVentaSeleccionada();
            panelFiltros.Controls.Add(btnAnular);

            pnlTopContainer.Controls.Add(panelFiltros);
            this.Controls.Add(pnlTopContainer);

            // ══════════════════════════════════════════════
            // 4. TABS: VENTAS DEL PERÍODO + ANALÍTICA Y DESGLOSES
            // ══════════════════════════════════════════════
            TabControl tabsReporte = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            TabPage tabVentas = new TabPage("📋 Ventas del Período") { BackColor = UITheme.DarkBackground };
            dgvReporte = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = UITheme.DarkBackground,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                BorderStyle = BorderStyle.None
            };
            UITheme.StyleDataGridView(dgvReporte);
            dgvReporte.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) AbrirDetalleVentaSeleccionada();
            };
            dgvReporte.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    AbrirDetalleVentaSeleccionada();
                }
            };
            tabVentas.Controls.Add(dgvReporte);

            TabPage tabAnalitica = new TabPage("📊 Analítica y Desgloses") { BackColor = UITheme.DarkBackground, Padding = new Padding(10) };
            TableLayoutPanel tblAnalitica = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = UITheme.DarkBackground
            };
            tblAnalitica.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tblAnalitica.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tblAnalitica.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            tblAnalitica.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            tblAnalitica.Controls.Add(CrearPanelDesglose("🏆 TOP 10 MÁS VENDIDOS", out dgvTopVendidos), 0, 0);
            tblAnalitica.Controls.Add(CrearPanelDesglose("📉 TOP PRODUCTOS CON MAYOR MERMA", out dgvTopMermas), 1, 0);
            tblAnalitica.Controls.Add(CrearPanelDesglose("👩‍💼 RENDIMIENTO POR VENDEDOR / PUESTO", out dgvVendedores), 0, 1);
            tblAnalitica.Controls.Add(CrearPanelDesglose("🔐 ÚLTIMOS CIERRES DE CAJA", out dgvUltimosCierres), 1, 1);

            tabAnalitica.Controls.Add(tblAnalitica);

            tabsReporte.TabPages.Add(tabVentas);
            tabsReporte.TabPages.Add(tabAnalitica);

            this.Controls.Add(tabsReporte);
            this.Controls.SetChildIndex(tabsReporte, 0); // Traer al frente para Dock = Fill
        }

        private Panel CrearPanelDesglose(string titulo, out DataGridView dgv)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = UITheme.SurfaceColor, Padding = new Padding(8), Margin = new Padding(6) };
            Label lbl = new Label { Text = titulo, Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = UITheme.AccentColor };
            dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BorderStyle = BorderStyle.None
            };
            UITheme.StyleDataGridView(dgv);
            p.Controls.Add(dgv);
            p.Controls.Add(lbl);
            return p;
        }

        // ==========================================
        // HELPERS PARA CREAR KPI CARDS
        // ==========================================
        private Panel CrearKpiCard(string titulo, Color acento, out Label lblValor, out Label lblSub)
        {
            RoundedPanel card = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.SurfaceColor,
                Radius = 10,
                Padding = new Padding(12, 10, 12, 8)
            };

            Label lblT = new Label
            {
                Text = titulo,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = acento,
                Dock = DockStyle.Top,
                Height = 18
            };
            card.Controls.Add(lblT);

            lblValor = new Label
            {
                Text = "$ 0",
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 28
            };
            card.Controls.Add(lblValor);

            lblSub = new Label
            {
                Text = "0 transacciones",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Bottom,
                Height = 18
            };
            card.Controls.Add(lblSub);

            return card;
        }

        private Panel CrearKpiCardMetodos(out Label lblEfec, out Label lblTarj, out Label lblTrans, out Label lblAnul)
        {
            RoundedPanel card = new RoundedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.SurfaceColor,
                Radius = 10,
                Padding = new Padding(12, 8, 12, 6)
            };

            Label lblT = new Label
            {
                Text = "💳 MÉTODOS DE COBRO",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Dock = DockStyle.Top,
                Height = 18
            };
            card.Controls.Add(lblT);

            lblEfec = new Label
            {
                Text = "💵 Efec: $ 0",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(12, 28),
                AutoSize = true
            };
            card.Controls.Add(lblEfec);

            lblTarj = new Label
            {
                Text = "💳 Tarj: $ 0",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(135, 28),
                AutoSize = true
            };
            card.Controls.Add(lblTarj);

            lblTrans = new Label
            {
                Text = "📱 Transf: $ 0",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(12, 48),
                AutoSize = true
            };
            card.Controls.Add(lblTrans);

            lblAnul = new Label
            {
                Text = "❌ Anuladas: 0 ($0)",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.DangerColor,
                Location = new Point(12, 68),
                AutoSize = true
            };
            card.Controls.Add(lblAnul);

            return card;
        }

        private Button CrearBotonPeriodo(string texto, EventHandler onClick)
        {
            Button btn = new Button
            {
                Text = texto,
                Height = 26,
                Width = 90,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f),
                BackColor = UITheme.SurfaceColor,
                ForeColor = UITheme.TextSecondary,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = UITheme.BorderColor;
            btn.FlatAppearance.BorderSize = 1;
            btn.Click += onClick;
            return btn;
        }

        // ==========================================
        // FILTROS RÁPIDOS
        // ==========================================
        private void EstablecerFiltroHoy()
        {
            dtpInicio.Value = DateTime.Today;
            dtpFin.Value = DateTime.Today;
            BtnGenerar_Click(null, null);
        }

        private void EstablecerFiltroAyer()
        {
            DateTime ayer = DateTime.Today.AddDays(-1);
            dtpInicio.Value = ayer;
            dtpFin.Value = ayer;
            BtnGenerar_Click(null, null);
        }

        private void EstablecerFiltroUltimos7Dias()
        {
            DateTime hoy = DateTime.Today;
            dtpInicio.Value = hoy.AddDays(-6);
            dtpFin.Value = hoy;
            BtnGenerar_Click(null, null);
        }

        private void EstablecerFiltroSemana()
        {
            DateTime hoy = DateTime.Today;
            int diff = (7 + (hoy.DayOfWeek - DayOfWeek.Monday)) % 7;
            dtpInicio.Value = hoy.AddDays(-1 * diff);
            dtpFin.Value = hoy;
            BtnGenerar_Click(null, null);
        }

        private void EstablecerFiltroMesActual()
        {
            DateTime hoy = DateTime.Today;
            dtpInicio.Value = new DateTime(hoy.Year, hoy.Month, 1);
            dtpFin.Value = hoy;
            BtnGenerar_Click(null, null);
        }

        private void CargarTodoHistorial()
        {
            dtpInicio.Value = new DateTime(2020, 1, 1);
            dtpFin.Value = DateTime.Today;
            chkDetalle.Checked = true;
            CargarDatos(null, null);
        }

        // ==========================================
        // CARGA DE DATOS Y ACTUALIZACIÓN DE KPIS
        // ==========================================
        private void BtnGenerar_Click(object sender, EventArgs e)
        {
            CargarDatos(dtpInicio.Value, dtpFin.Value);
        }

        private void CargarDatos(DateTime? inicio, DateTime? fin)
        {
            try
            {
                // 1. Obtener métricas para los KPI cards
                var metricas = VentaService.ObtenerMetricasVentas(inicio, fin);
                lblKpiVentasValor.Text = metricas.TotalVentas.ToString("C0");
                lblKpiVentasSub.Text = string.Format("{0} venta(s) completada(s)", metricas.CantidadVentas);

                lblKpiGananciaValor.Text = metricas.GananciaEstimada.ToString("C0");
                lblKpiGananciaSub.Text = string.Format("Margen: {0}% sobre ventas", metricas.MargenPorcentaje);

                lblKpiTicketValor.Text = metricas.TicketPromedio.ToString("C0");
                lblKpiTicketSub.Text = "Promedio por cliente";

                lblKpiMetodosEfec.Text = string.Format("💵 Efec: {0:C0}", metricas.TotalEfectivo);
                lblKpiMetodosTarj.Text = string.Format("💳 Tarj: {0:C0}", metricas.TotalTarjeta);
                lblKpiMetodosTrans.Text = string.Format("📱 Transf: {0:C0}", metricas.TotalTransferencia);
                lblKpiAnuladas.Text = string.Format("❌ Anuladas: {0} ({1:C0})", metricas.CantidadAnuladas, metricas.TotalAnulado);

                DateTime fIni = inicio ?? new DateTime(2020, 1, 1);
                DateTime fFin = fin ?? DateTime.Today;

                // Mermas y Descuadre de Caja
                int regMermas, unidMermas;
                decimal costoMermas;
                MermaService.ObtenerResumenMermas(fIni, fFin, out regMermas, out unidMermas, out costoMermas);
                decimal porcMerma = metricas.TotalVentas > 0 ? Math.Round((costoMermas / metricas.TotalVentas) * 100m, 1) : 0m;
                lblKpiMermasValor.Text = costoMermas.ToString("C0");
                lblKpiMermasSub.Text = string.Format("{0:N1}% s/ventas ({1} u.)", porcMerma, unidMermas);

                int turnosCerr;
                decimal descAcum, ultDesc;
                KpiService.ObtenerDescuadreCaja(fIni, fFin, out turnosCerr, out descAcum, out ultDesc);
                lblKpiDescuadreValor.Text = descAcum.ToString("C0");
                lblKpiDescuadreValor.ForeColor = descAcum == 0 ? UITheme.SuccessColor : (descAcum < 0 ? UITheme.DangerColor : Color.FromArgb(56, 189, 248));
                lblKpiDescuadreSub.Text = string.Format("{0} cierre(s) | Últ: {1:C0}", turnosCerr, ultDesc);

                CargarAlertasAccionables();

                // Desgloses
                dgvTopVendidos.DataSource = KpiService.ObtenerTopMasVendidos(fIni, fFin, 10);
                if (dgvTopVendidos.Columns.Contains("Total Vendido")) dgvTopVendidos.Columns["Total Vendido"].DefaultCellStyle.Format = "C0";

                dgvTopMermas.DataSource = KpiService.ObtenerTopProductosMerma(fIni, fFin, 10);
                if (dgvTopMermas.Columns.Contains("Costo Perdido")) dgvTopMermas.Columns["Costo Perdido"].DefaultCellStyle.Format = "C0";

                dgvVendedores.DataSource = KpiService.ObtenerRendimientoVendedores(fIni, fFin);
                if (dgvVendedores.Columns.Contains("Total Vendido")) dgvVendedores.Columns["Total Vendido"].DefaultCellStyle.Format = "C0";

                dgvUltimosCierres.DataSource = KpiService.ObtenerUltimosCierres(10);
                foreach (var col in new[] { "Esperado", "Contado", "Descuadre" })
                {
                    if (dgvUltimosCierres.Columns.Contains(col)) dgvUltimosCierres.Columns[col].DefaultCellStyle.Format = "C0";
                }

                // 2. Cargar tabla
                if (chkDetalle.Checked)
                {
                    dtDatosActuales = VentaService.ObtenerVentasDetalladas(inicio, fin);
                }
                else
                {
                    dtDatosActuales = VentaService.ObtenerResumenVentas(inicio.HasValue ? inicio.Value : DateTime.Today, fin.HasValue ? fin.Value : DateTime.Today);
                }

                FiltrarGrillaEnMemoria();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar datos del reporte: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarAlertasAccionables()
        {
            int dUrg = Data.DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaUrgente", 7);
            int dPrev = Data.DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaPreventiva", 15);
            int venc, urg, prev;
            ProductoService.ContarAlertasVencimiento(out venc, out urg, out prev, dUrg, dPrev);
            var bajoStock = ProductoService.ObtenerConBajoStock();
            int agotados = 0;
            foreach (var p in bajoStock) if (p.SinStock()) agotados++;

            lblAlertasKpi.Text = string.Format(
                "ALERTAS ACTIVAS:  🔴 Vencidos: {0}   |   🟠 Por vencer ({1}d): {2}   |   ⚠️ Prev. ({3}d): {4}   |   📦 Stock crítico/agotado: {5} ({6} agotados)",
                venc, dUrg, urg, dPrev, prev, bajoStock.Count, agotados);
            lblAlertasKpi.ForeColor = (venc > 0 || agotados > 0) ? UITheme.DangerColor : (urg > 0 || bajoStock.Count > 0 ? UITheme.WarningColor : UITheme.SuccessColor);
        }

        private void FiltrarGrillaEnMemoria()
        {
            if (dtDatosActuales == null) return;

            string filtro = txtBuscar.Text.Trim().Replace("'", "''");
            if (string.IsNullOrEmpty(filtro) || !chkDetalle.Checked)
            {
                dtDatosActuales.DefaultView.RowFilter = "";
            }
            else
            {
                // Filtrar por Folio, Documento, Cajero, Método, RUT o Razón Social
                string query = string.Format(
                    "CONVERT(Folio, 'System.String') LIKE '%{0}%' OR " +
                    "Documento LIKE '%{0}%' OR " +
                    "Cajero LIKE '%{0}%' OR " +
                    "[Método Pago] LIKE '%{0}%' OR " +
                    "[RUT Cliente] LIKE '%{0}%' OR " +
                    "[Razón Social] LIKE '%{0}%'",
                    filtro
                );
                try
                {
                    dtDatosActuales.DefaultView.RowFilter = query;
                }
                catch
                {
                    dtDatosActuales.DefaultView.RowFilter = "";
                }
            }

            dgvReporte.DataSource = dtDatosActuales.DefaultView;
            FormatearGrid();
        }

        private void FormatearGrid()
        {
            if (dgvReporte.Columns["Total"] != null)
                dgvReporte.Columns["Total"].DefaultCellStyle.Format = "C0";

            if (dgvReporte.Columns["Subtotal"] != null)
                dgvReporte.Columns["Subtotal"].DefaultCellStyle.Format = "C0";

            if (dgvReporte.Columns["IVA"] != null)
            {
                dgvReporte.Columns["IVA"].DefaultCellStyle.Format = "C0";
                if (Data.DatabaseHelper.EsModoControlInterno())
                    dgvReporte.Columns["IVA"].Visible = false;
            }

            if (dgvReporte.Columns["TotalVentas"] != null)
                dgvReporte.Columns["TotalVentas"].DefaultCellStyle.Format = "C0";

            if (dgvReporte.Columns["TotalEfectivo"] != null)
                dgvReporte.Columns["TotalEfectivo"].DefaultCellStyle.Format = "C0";

            if (dgvReporte.Columns["TotalTarjeta"] != null)
                dgvReporte.Columns["TotalTarjeta"].DefaultCellStyle.Format = "C0";

            if (dgvReporte.Columns["TotalTransferencia"] != null)
                dgvReporte.Columns["TotalTransferencia"].DefaultCellStyle.Format = "C0";

            // Destacar ventas anuladas con color rojo suave
            if (dgvReporte.Columns["Estado"] != null)
            {
                foreach (DataGridViewRow row in dgvReporte.Rows)
                {
                    string est = row.Cells["Estado"].Value != null ? row.Cells["Estado"].Value.ToString() : "";
                    if (est == "Anulada")
                    {
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(239, 68, 68);
                        row.DefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Strikeout);
                    }
                }
            }
        }

        // ==========================================
        // ACCIONES OPERATIVAS: DETALLE, REIMPRESIÓN, ANULACIÓN Y EXPORTACIÓN
        // ==========================================
        private int ObtenerFolioSeleccionado()
        {
            if (dgvReporte.SelectedRows.Count == 0)
            {
                MessageBox.Show("Por favor seleccione una venta de la lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return -1;
            }

            if (dgvReporte.Columns["Folio"] == null)
            {
                MessageBox.Show("Esta acción solo está disponible en modo 'Detalle por venta'.", "Modo requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return -1;
            }

            return Convert.ToInt32(dgvReporte.SelectedRows[0].Cells["Folio"].Value);
        }

        private void AbrirDetalleVentaSeleccionada()
        {
            int folio = ObtenerFolioSeleccionado();
            if (folio <= 0) return;

            using (var modal = new DetalleVentaModal(folio))
            {
                modal.ShowDialog(this);
            }
        }

        private void ReimprimirVentaSeleccionada()
        {
            int folio = ObtenerFolioSeleccionado();
            if (folio <= 0) return;

            string tipoComprobante = Data.DatabaseHelper.EsModoControlInterno() ? "comprobante interno" : "comprobante térmico oficial";
            DialogResult res = MessageBox.Show(
                string.Format("¿Desea imprimir el {0} de la Venta #{1}?\n\n• Pulse SÍ para enviar directo a la impresora.\n• Pulse NO para abrir vista previa en pantalla.", tipoComprobante, folio),
                "Reimpresión de Ticket",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question
            );

            if (res == DialogResult.Cancel) return;

            try
            {
                bool vistaPrevia = (res == DialogResult.No);
                TicketPrinterService.ImprimirVenta(folio, esReimpresion: true, mostrarVistaPrevia: vistaPrevia, parent: this);

                if (!vistaPrevia)
                {
                    MessageBox.Show(string.Format("Ticket de la Venta #{0} enviado a la impresora.", folio), "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al imprimir ticket: " + ex.Message, "Error de Impresión", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AnularVentaSeleccionada()
        {
            int folio = ObtenerFolioSeleccionado();
            if (folio <= 0) return;

            var fila = dgvReporte.SelectedRows[0];
            string estado = fila.Cells["Estado"] != null && fila.Cells["Estado"].Value != null ? fila.Cells["Estado"].Value.ToString() : "";
            decimal total = fila.Cells["Total"] != null && fila.Cells["Total"].Value != null ? Convert.ToDecimal(fila.Cells["Total"].Value) : 0;

            if (estado == "Anulada")
            {
                MessageBox.Show(string.Format("La Venta #{0} ya se encuentra anulada.", folio), "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                string.Format("¿Está seguro de que desea ANULAR la Venta #{0} por un total de {1:C0}?\n\nLos productos vendidos serán devueltos automáticamente al inventario.", folio, total),
                "Confirmar Anulación de Venta",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );

            if (confirm != DialogResult.Yes) return;

            try
            {
                int supervisorId = SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.IdUsuario : 1;
                VentaService.AnularVenta(folio, supervisorId, "Anulada desde Reportes");

                MessageBox.Show(string.Format("Venta #{0} anulada con éxito y stock reincorporado al inventario.", folio), "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                BtnGenerar_Click(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al anular venta: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportarAExcelCSV()
        {
            if (dgvReporte.Rows.Count == 0)
            {
                MessageBox.Show("No hay datos en pantalla para exportar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Archivo CSV compatible con Excel (*.csv)|*.csv";
                sfd.FileName = string.Format("Reporte_Ventas_{0:yyyyMMdd_HHmm}.csv", DateTime.Now);
                sfd.Title = "Guardar Reporte de Ventas";

                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    StringBuilder sb = new StringBuilder();

                    // Separador punto y coma estándar para Excel en español
                    char sep = ';';

                    // Encabezados de columnas visibles
                    for (int i = 0; i < dgvReporte.Columns.Count; i++)
                    {
                        if (!dgvReporte.Columns[i].Visible) continue;
                        string colName = dgvReporte.Columns[i].HeaderText.Replace("\"", "\"\"");
                        sb.Append("\"" + colName + "\"");
                        if (i < dgvReporte.Columns.Count - 1) sb.Append(sep);
                    }
                    sb.AppendLine();

                    // Filas de datos
                    foreach (DataGridViewRow row in dgvReporte.Rows)
                    {
                        if (row.IsNewRow) continue;
                        for (int i = 0; i < dgvReporte.Columns.Count; i++)
                        {
                            if (!dgvReporte.Columns[i].Visible) continue;

                            object val = row.Cells[i].Value;
                            string strVal = val != null ? val.ToString() : "";

                            // Si es número con formato de moneda, quitar símbolo para Excel si es necesario o entrecomillar
                            strVal = strVal.Replace("\"", "\"\"");
                            sb.Append("\"" + strVal + "\"");

                            if (i < dgvReporte.Columns.Count - 1) sb.Append(sep);
                        }
                        sb.AppendLine();
                    }

                    // Escribir con codificación UTF-8 con BOM para que Excel respete tildes y caracteres especiales
                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));

                    DialogResult abrir = MessageBox.Show(
                        string.Format("Reporte exportado exitosamente con {0} registros en:\n{1}\n\n¿Desea abrir el archivo en Excel ahora mismo?", dgvReporte.Rows.Count, sfd.FileName),
                        "Exportación Exitosa",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information
                    );

                    if (abrir == DialogResult.Yes)
                    {
                        Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al exportar archivo: " + ex.Message, "Error de Exportación", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
