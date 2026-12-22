using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.VisualBasic;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class ReportesForm : Form
    {
        private DateTimePicker dtpInicio, dtpFin;
        private CheckBox chkDetalle;
        private TextBox txtBuscar;
        private TabControl tabsPrincipal;
        private TabPage tabResumen, tabProductos, tabVendedores, tabDetalle;

        // Pulso en vivo & Meta
        private Timer timerEnVivo;
        private Button btnEnVivo;
        private bool _enVivoActivo = true;
        private Label lblUltimaAct, lblResumenEjecutivo;
        private MetaProgressControl metaProgress;

        // Botones de período tipo píldora
        private readonly List<Button> _botonesPeriodo = new List<Button>();
        private Button _btnPeriodoActivo;

        // KPIs animados
        private AnimatedKpiCard kpiVentas, kpiUtilidad, kpiTicket, kpiMermas, kpiDescuadre;

        // Gráficos
        private SalesTrendChart chartTendencia;
        private DonutChartControl chartMetodos;
        private HeatmapChartControl chartHeatmap;
        private HorizontalBarChartControl chartTopProductos;

        // Oportunidades
        private FlowLayoutPanel pnlOportunidades;

        // Tab Productos y Estrategia
        private DataGridView dgvRentabilidad, dgvQuiebre, dgvSinRotacion, dgvCombos;

        // Tab Vendedores y Turnos
        private DataGridView dgvVendedores, dgvTopMermas, dgvUltimosCierres;

        // Tab Detalle de Ventas (funcionalidad clásica intacta)
        private DataGridView dgvReporte;
        private DataTable dtDatosActuales;

        public ReportesForm()
        {
            InitializeComponent();
            this.Load += (s, e) =>
            {
                MarcarPildora(_botonesPeriodo.Count > 4 ? _botonesPeriodo[4] : null);
                EstablecerFiltroMesActual();
                IniciarTimerEnVivo();
            };
            this.FormClosing += (s, e) =>
            {
                if (timerEnVivo != null) timerEnVivo.Stop();
            };
        }

        private void InitializeComponent()
        {
            this.Text = "Centro de Inteligencia de Ventas | ZyncPOS";
            this.Size = new Size(1340, 820);
            this.MinimumSize = new Size(1060, 640);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;
            UITheme.AplicarIcono(this);
            ThemeEngine.Apply(this);

            // =====================================================================
            // 1. CABECERA MODERNA CON PULSO EN VIVO
            // =====================================================================
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(20, 0, 20, 0)
            };

            Label lblTitulo = new Label
            {
                Text = "Centro de Inteligencia de Ventas",
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                BackColor = Color.Transparent,
                Location = new Point(20, 8),
                AutoSize = true
            };
            Label lblSub = new Label
            {
                Text = "Pulso en tiempo real, tendencias, rentabilidad y oportunidades de venta",
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(20, 35),
                AutoSize = true
            };
            header.Controls.Add(lblTitulo);
            header.Controls.Add(lblSub);

            Panel hdrRight = new Panel
            {
                Dock = DockStyle.Right,
                Width = 420,
                BackColor = Color.Transparent
            };

            lblUltimaAct = new Label
            {
                Text = "Actualizado: --:--:--",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(10, 22),
                Size = new Size(155, 20),
                TextAlign = ContentAlignment.MiddleRight
            };
            hdrRight.Controls.Add(lblUltimaAct);

            btnEnVivo = new Button
            {
                Text = "● EN VIVO",
                Location = new Point(172, 15),
                Size = new Size(108, 32)
            };
            UITheme.StyleButton(btnEnVivo, UITheme.SuccessColor, 16);
            btnEnVivo.Click += (s, e) => ToggleEnVivo();
            hdrRight.Controls.Add(btnEnVivo);

            Button btnRefrescar = new Button
            {
                Text = "↻ Actualizar",
                Location = new Point(288, 15),
                Size = new Size(116, 32)
            };
            UITheme.StyleButton(btnRefrescar, UITheme.PrimaryColor, 16);
            btnRefrescar.Click += (s, e) => BtnGenerar_Click(s, e);
            hdrRight.Controls.Add(btnRefrescar);

            header.Controls.Add(hdrRight);

            Panel lineaAccent = new Panel { Dock = DockStyle.Bottom, Height = 3, BackColor = UITheme.PrimaryColor };
            lineaAccent.Paint += (s, e) =>
            {
                if (lineaAccent.Width <= 1) return;
                using (LinearGradientBrush gb = new LinearGradientBrush(lineaAccent.ClientRectangle, UITheme.PrimaryColor, UITheme.AccentColor, LinearGradientMode.Horizontal))
                    e.Graphics.FillRectangle(gb, lineaAccent.ClientRectangle);
            };
            header.Controls.Add(lineaAccent);

            // =====================================================================
            // 2. BARRA DE PERÍODO + META DIARIA + RESUMEN EJECUTIVO
            // =====================================================================
            Panel topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 148,
                BackColor = UITheme.DarkBackground,
                Padding = new Padding(18, 10, 18, 6)
            };

            // Fila 1: Píldoras de período + Rango personalizado
            Panel filaFiltros = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38,
                BackColor = Color.Transparent
            };

            int px = 0;
            px = AgregarPildoraPeriodo(filaFiltros, "Hoy", px, (s, e) => { MarcarPildora((Button)s); EstablecerFiltroHoy(); });
            px = AgregarPildoraPeriodo(filaFiltros, "Ayer", px, (s, e) => { MarcarPildora((Button)s); EstablecerFiltroAyer(); });
            px = AgregarPildoraPeriodo(filaFiltros, "7 días", px, (s, e) => { MarcarPildora((Button)s); EstablecerFiltroUltimos7Dias(); });
            px = AgregarPildoraPeriodo(filaFiltros, "Semana", px, (s, e) => { MarcarPildora((Button)s); EstablecerFiltroSemana(); });
            px = AgregarPildoraPeriodo(filaFiltros, "Mes actual", px, (s, e) => { MarcarPildora((Button)s); EstablecerFiltroMesActual(); });
            px = AgregarPildoraPeriodo(filaFiltros, "Todo", px, (s, e) => { MarcarPildora((Button)s); CargarTodoHistorial(); });

            // Por defecto "Mes actual" activo (índice 4)
            if (_botonesPeriodo.Count > 4) MarcarPildora(_botonesPeriodo[4]);

            Label lblDesde = new Label
            {
                Text = "Desde:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(px + 18, 9),
                AutoSize = true
            };
            filaFiltros.Controls.Add(lblDesde);

            dtpInicio = new DateTimePicker
            {
                Location = new Point(px + 68, 5),
                Size = new Size(125, 26),
                Format = DateTimePickerFormat.Short
            };
            UITheme.StyleDateTimePicker(dtpInicio);
            filaFiltros.Controls.Add(dtpInicio);

            Label lblHasta = new Label
            {
                Text = "Hasta:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(px + 202, 9),
                AutoSize = true
            };
            filaFiltros.Controls.Add(lblHasta);

            dtpFin = new DateTimePicker
            {
                Location = new Point(px + 248, 5),
                Size = new Size(125, 26),
                Format = DateTimePickerFormat.Short
            };
            UITheme.StyleDateTimePicker(dtpFin);
            filaFiltros.Controls.Add(dtpFin);

            Button btnFiltrar = new Button
            {
                Text = "Aplicar",
                Location = new Point(px + 382, 4),
                Size = new Size(88, 28)
            };
            UITheme.StyleButton(btnFiltrar, UITheme.PrimaryColor, 14);
            btnFiltrar.Click += (s, e) => { MarcarPildora(null); BtnGenerar_Click(s, e); };
            filaFiltros.Controls.Add(btnFiltrar);

            topBar.Controls.Add(filaFiltros);

            // Fila 2: Meta + Resumen Ejecutivo
            Panel filaPulso = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 2)
            };

            metaProgress = new MetaProgressControl
            {
                Dock = DockStyle.Left,
                Width = 430
            };
            metaProgress.EditarMetaClicked += (s, e) => ConfigurarMetaDiaria();

            Panel pnlResumenTxt = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(14, 8, 14, 8)
            };
            UITheme.SetDoubleBuffered(pnlResumenTxt, true);
            pnlResumenTxt.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(1, 1, pnlResumenTxt.Width - 3, pnlResumenTxt.Height - 3);
                using (GraphicsPath p = UITheme.CreateRoundedPath(r, 10))
                using (SolidBrush br = new SolidBrush(UITheme.PanelBackground))
                using (Pen pen = new Pen(UITheme.BorderColor, 1f))
                {
                    e.Graphics.FillPath(br, p);
                    e.Graphics.DrawPath(pen, p);
                }
            };

            Label lblTagResumen = new Label
            {
                Text = "DIAGNÓSTICO DEL PERÍODO",
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                BackColor = Color.Transparent,
                Dock = DockStyle.Top,
                Height = 16
            };
            lblResumenEjecutivo = new Label
            {
                Text = "Analizando ventas...",
                Font = new Font("Segoe UI", 9.8f, FontStyle.Regular),
                ForeColor = UITheme.TextPrimary,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            pnlResumenTxt.Controls.Add(lblResumenEjecutivo);
            pnlResumenTxt.Controls.Add(lblTagResumen);

            Panel sepPulso = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            filaPulso.Controls.Add(pnlResumenTxt);
            filaPulso.Controls.Add(sepPulso);
            filaPulso.Controls.Add(metaProgress);
            topBar.Controls.Add(filaPulso);
            filaPulso.BringToFront();

            // =====================================================================
            // 3. PESTAÑAS PRINCIPALES
            // =====================================================================
            tabsPrincipal = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Padding = new Point(16, 6)
            };

            tabResumen = new TabPage("Resumen e Inteligencia") { BackColor = UITheme.DarkBackground, AutoScroll = true, Padding = new Padding(16, 10, 16, 20) };
            tabProductos = new TabPage("Productos y Estrategia") { BackColor = UITheme.DarkBackground, Padding = new Padding(16, 12, 16, 16) };
            tabVendedores = new TabPage("Vendedores y Caja") { BackColor = UITheme.DarkBackground, Padding = new Padding(16, 12, 16, 16) };
            tabDetalle = new TabPage("Detalle de Ventas") { BackColor = UITheme.DarkBackground, Padding = new Padding(14, 10, 14, 14) };

            ConstruirTabResumen();
            ConstruirTabProductos();
            ConstruirTabVendedores();
            ConstruirTabDetalle();

            tabsPrincipal.TabPages.Add(tabResumen);
            tabsPrincipal.TabPages.Add(tabProductos);
            tabsPrincipal.TabPages.Add(tabVendedores);
            tabsPrincipal.TabPages.Add(tabDetalle);

            this.Controls.Add(tabsPrincipal);
            this.Controls.Add(topBar);
            this.Controls.Add(header);
            // Orden de docking correcto: header arriba del todo, luego topBar, luego tabsPrincipal Fill
            header.SendToBack();
            tabsPrincipal.BringToFront();
        }

        private int AgregarPildoraPeriodo(Panel parent, string texto, int x, EventHandler onClick)
        {
            Button btn = new Button
            {
                Text = texto,
                Location = new Point(x, 4),
                Size = new Size(Math.Max(64, texto.Length * 9 + 22), 28)
            };
            UITheme.StyleButton(btn, UITheme.LightPanel, 14);
            btn.ForeColor = UITheme.TextPrimary;
            btn.Click += onClick;
            parent.Controls.Add(btn);
            _botonesPeriodo.Add(btn);
            return x + btn.Width + 6;
        }

        private void MarcarPildora(Button activo)
        {
            _btnPeriodoActivo = activo;
            foreach (Button b in _botonesPeriodo)
            {
                bool isAct = (b == activo);
                b.BackColor = isAct ? UITheme.PrimaryColor : UITheme.LightPanel;
                b.ForeColor = isAct ? Color.White : UITheme.TextPrimary;
                UITheme.StyleButton(b, isAct ? UITheme.PrimaryColor : UITheme.LightPanel, 14);
                b.ForeColor = isAct ? Color.White : UITheme.TextPrimary;
            }
        }

        private void SeleccionarPeriodoRapido(int idx)
        {
            if (idx >= 0 && idx < _botonesPeriodo.Count) MarcarPildora(_botonesPeriodo[idx]);
        }

        // =====================================================================
        // TAB 1: RESUMEN E INTELIGENCIA
        // =====================================================================
        private void ConstruirTabResumen()
        {
            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            // Fila 1: 5 KPIs animados
            TableLayoutPanel kpiGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 114,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 10)
            };
            for (int i = 0; i < 5; i++) kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));

            kpiVentas = new AnimatedKpiCard("Ventas Totales", UITheme.PrimaryColor, true) { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
            kpiUtilidad = new AnimatedKpiCard("Utilidad Bruta", UITheme.SuccessColor, true) { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
            kpiTicket = new AnimatedKpiCard("Ticket Promedio", UITheme.AccentColor, true) { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
            kpiMermas = new AnimatedKpiCard("Mermas Período", UITheme.DangerColor, true) { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
            kpiDescuadre = new AnimatedKpiCard("Descuadre Caja", UITheme.WarningColor, true) { Dock = DockStyle.Fill, Margin = new Padding(0) };

            kpiGrid.Controls.Add(kpiVentas, 0, 0);
            kpiGrid.Controls.Add(kpiUtilidad, 1, 0);
            kpiGrid.Controls.Add(kpiTicket, 2, 0);
            kpiGrid.Controls.Add(kpiMermas, 3, 0);
            kpiGrid.Controls.Add(kpiDescuadre, 4, 0);
            layout.Controls.Add(kpiGrid, 0, 0);

            // Fila 2: Tendencia de ventas (65%) + Dona métodos de pago (35%)
            TableLayoutPanel rowCharts1 = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 275,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 12)
            };
            rowCharts1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
            rowCharts1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));

            chartTendencia = new SalesTrendChart { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };
            chartMetodos = new DonutChartControl { Dock = DockStyle.Fill, Margin = new Padding(0) };
            rowCharts1.Controls.Add(chartTendencia, 0, 0);
            rowCharts1.Controls.Add(chartMetodos, 1, 0);
            layout.Controls.Add(rowCharts1, 0, 1);

            // Fila 3: Mapa de calor (55%) + Top Productos Barras (45%)
            TableLayoutPanel rowCharts2 = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 265,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 14)
            };
            rowCharts2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            rowCharts2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));

            chartHeatmap = new HeatmapChartControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };
            chartTopProductos = new HorizontalBarChartControl { Dock = DockStyle.Fill, Margin = new Padding(0) };
            rowCharts2.Controls.Add(chartHeatmap, 0, 0);
            rowCharts2.Controls.Add(chartTopProductos, 1, 0);
            layout.Controls.Add(rowCharts2, 0, 2);

            // Fila 4: Oportunidades y Estrategias
            Panel secOps = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 10)
            };
            Label lblOpsTitulo = new Label
            {
                Text = "Oportunidades y Estrategias para Vender Más",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                BackColor = Color.Transparent,
                Dock = DockStyle.Top,
                Height = 30
            };
            pnlOportunidades = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };
            secOps.Controls.Add(pnlOportunidades);
            secOps.Controls.Add(lblOpsTitulo);
            layout.Controls.Add(secOps, 0, 3);

            tabResumen.Controls.Add(layout);
            Action ajustarAnchoResumen = () =>
            {
                int w = Math.Max(900, tabResumen.ClientSize.Width - 36);
                layout.MaximumSize = new Size(w, 0);
                layout.MinimumSize = new Size(w, 0);
                layout.Width = w;
            };
            tabResumen.Resize += (s, e) => ajustarAnchoResumen();
            this.Shown += (s, e) => ajustarAnchoResumen();
        }

        // =====================================================================
        // TAB 2: PRODUCTOS Y ESTRATEGIA
        // =====================================================================
        private void ConstruirTabProductos()
        {
            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            dgvRentabilidad = CrearCuadranteTabla(grid, 0, 0, "Top Rentabilidad (Utilidad y Margen %)", UITheme.SuccessColor);
            dgvQuiebre = CrearCuadranteTabla(grid, 1, 0, "Riesgo de Quiebre de Stock (<= 10 días restantes)", UITheme.DangerColor);
            dgvSinRotacion = CrearCuadranteTabla(grid, 0, 1, "Sin Rotación en 30 días (Capital Inmovilizado)", UITheme.WarningColor);
            dgvCombos = CrearCuadranteTabla(grid, 1, 1, "Combos Sugeridos (Productos Comprados Juntos)", UITheme.AccentColor);

            tabProductos.Controls.Add(grid);
        }

        // =====================================================================
        // TAB 3: VENDEDORES Y CAJA
        // =====================================================================
        private void ConstruirTabVendedores()
        {
            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            dgvVendedores = CrearCuadranteTabla(grid, 0, 0, "Rendimiento por Vendedor / Puesto", UITheme.PrimaryColor);
            dgvTopMermas = CrearCuadranteTabla(grid, 1, 0, "Productos con Mayor Merma", UITheme.DangerColor);
            dgvUltimosCierres = CrearCuadranteTabla(grid, 0, 1, "Últimos Cierres de Caja y Descuadres", UITheme.WarningColor);

            // Cuarto cuadrante: Acceso rápido a Inventario / Configuración Meta
            Panel cardAccion = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.PanelBackground,
                Margin = new Padding(6),
                Padding = new Padding(18)
            };
            Label lT = new Label
            {
                Text = "Acciones Rápidas de Gestión",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                BackColor = Color.Transparent,
                Dock = DockStyle.Top,
                Height = 28
            };
            Label lD = new Label
            {
                Text = "Ajusta la meta diaria del equipo, revisa inventario crítico o cambia al modo detallado para auditar y reimprimir tickets.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = UITheme.TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(18, 48),
                Size = new Size(420, 46)
            };
            Button btnInv = new Button { Text = "Abrir Inventario", Location = new Point(18, 108), Size = new Size(170, 38) };
            UITheme.StyleButton(btnInv, UITheme.PrimaryColor, 8);
            btnInv.Click += (s, e) => AbrirInventario();

            Button btnMeta = new Button { Text = "Configurar Meta Diaria", Location = new Point(200, 108), Size = new Size(190, 38) };
            UITheme.StyleButton(btnMeta, UITheme.SuccessColor, 8);
            btnMeta.Click += (s, e) => ConfigurarMetaDiaria();

            cardAccion.Controls.Add(btnMeta);
            cardAccion.Controls.Add(btnInv);
            cardAccion.Controls.Add(lD);
            cardAccion.Controls.Add(lT);
            grid.Controls.Add(cardAccion, 1, 1);

            tabVendedores.Controls.Add(grid);
        }

        private DataGridView CrearCuadranteTabla(TableLayoutPanel grid, int col, int row, string titulo, Color accent)
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.PanelBackground,
                Margin = new Padding(6),
                Padding = new Padding(10)
            };
            Panel topBar = new Panel { Dock = DockStyle.Top, Height = 28, BackColor = Color.Transparent };
            Panel dot = new Panel { Location = new Point(2, 7), Size = new Size(4, 14), BackColor = accent };
            Label lbl = new Label
            {
                Text = titulo,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                BackColor = Color.Transparent,
                Location = new Point(12, 3),
                AutoSize = true
            };
            topBar.Controls.Add(dot);
            topBar.Controls.Add(lbl);

            DataGridView dgv = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false };
            UITheme.StyleDataGridView(dgv);
            dgv.RowTemplate.Height = 32;
            dgv.ColumnHeadersHeight = 34;

            card.Controls.Add(dgv);
            card.Controls.Add(topBar);
            grid.Controls.Add(card, col, row);
            return dgv;
        }

        // =====================================================================
        // TAB 4: DETALLE DE VENTAS (PANTALLA ORIGINAL INTACTA)
        // =====================================================================
        private void ConstruirTabDetalle()
        {
            Panel barraAcciones = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(10, 6, 10, 6)
            };

            chkDetalle = new CheckBox
            {
                Text = "Detalle por venta",
                Location = new Point(12, 13),
                AutoSize = true,
                Checked = true,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                BackColor = Color.Transparent
            };
            chkDetalle.CheckedChanged += BtnGenerar_Click;
            barraAcciones.Controls.Add(chkDetalle);

            Label lblBuscar = new Label
            {
                Text = "Buscar:",
                Location = new Point(165, 14),
                AutoSize = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                BackColor = Color.Transparent
            };
            barraAcciones.Controls.Add(lblBuscar);

            txtBuscar = new TextBox
            {
                Location = new Point(222, 10),
                Size = new Size(210, 26),
                Font = new Font("Segoe UI", 10f)
            };
            UITheme.StyleTextBox(txtBuscar);
            txtBuscar.TextChanged += (s, e) => FiltrarGrillaEnMemoria();
            barraAcciones.Controls.Add(txtBuscar);

            Button btnVerDetalle = new Button { Text = "Ver Detalle", Location = new Point(445, 7), Size = new Size(115, 34) };
            UITheme.StyleButton(btnVerDetalle, UITheme.PrimaryColor, 6);
            btnVerDetalle.Click += (s, e) => AbrirDetalleVentaSeleccionada();
            barraAcciones.Controls.Add(btnVerDetalle);

            Button btnReimprimir = new Button { Text = "Reimprimir", Location = new Point(568, 7), Size = new Size(125, 34) };
            UITheme.StyleButton(btnReimprimir, UITheme.AccentColor, 6);
            btnReimprimir.Click += (s, e) => ReimprimirVentaSeleccionada();
            barraAcciones.Controls.Add(btnReimprimir);

            Button btnExportar = new Button { Text = "Exportar Excel", Location = new Point(701, 7), Size = new Size(135, 34) };
            UITheme.StyleButton(btnExportar, UITheme.SuccessColor, 6);
            btnExportar.Click += (s, e) => ExportarAExcelCSV();
            barraAcciones.Controls.Add(btnExportar);

            Button btnAnular = new Button { Text = "Anular Venta", Location = new Point(844, 7), Size = new Size(125, 34) };
            UITheme.StyleButton(btnAnular, UITheme.DangerColor, 6);
            btnAnular.Visible = SesionActual.TienePermiso(Permiso.VerReportes);
            btnAnular.Click += (s, e) => AnularVentaSeleccionada();
            barraAcciones.Controls.Add(btnAnular);

            dgvReporte = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            UITheme.StyleDataGridView(dgvReporte);
            dgvReporte.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && chkDetalle.Checked) AbrirDetalleVentaSeleccionada();
            };

            tabDetalle.Controls.Add(dgvReporte);
            tabDetalle.Controls.Add(barraAcciones);
        }

        // =====================================================================
        // CARGA DE DATOS Y MOTOR DE ESTRATEGIAS
        // =====================================================================
        private void IniciarTimerEnVivo()
        {
            timerEnVivo = new Timer { Interval = 30000 };
            timerEnVivo.Tick += (s, e) =>
            {
                if (_enVivoActivo && this.Visible && this.WindowState != FormWindowState.Minimized)
                    CargarDatos(dtpInicio.Value.Date, dtpFin.Value.Date, true);
            };
            timerEnVivo.Start();
        }

        private void ToggleEnVivo()
        {
            _enVivoActivo = !_enVivoActivo;
            btnEnVivo.Text = _enVivoActivo ? "● EN VIVO" : "❚❚ PAUSADO";
            UITheme.StyleButton(btnEnVivo, _enVivoActivo ? UITheme.SuccessColor : UITheme.SecondaryColor, 16);
        }

        private void EstablecerFiltroHoy()
        {
            dtpInicio.Value = DateTime.Today;
            dtpFin.Value = DateTime.Today;
            CargarDatos(DateTime.Today, DateTime.Today);
        }

        private void EstablecerFiltroAyer()
        {
            DateTime ayer = DateTime.Today.AddDays(-1);
            dtpInicio.Value = ayer;
            dtpFin.Value = ayer;
            CargarDatos(ayer, ayer);
        }

        private void EstablecerFiltroUltimos7Dias()
        {
            DateTime inicio = DateTime.Today.AddDays(-6);
            dtpInicio.Value = inicio;
            dtpFin.Value = DateTime.Today;
            CargarDatos(inicio, DateTime.Today);
        }

        private void EstablecerFiltroSemana()
        {
            int diff = (7 + (DateTime.Today.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime inicio = DateTime.Today.AddDays(-diff);
            dtpInicio.Value = inicio;
            dtpFin.Value = DateTime.Today;
            CargarDatos(inicio, DateTime.Today);
        }

        private void EstablecerFiltroMesActual()
        {
            DateTime inicio = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtpInicio.Value = inicio;
            dtpFin.Value = DateTime.Today;
            CargarDatos(inicio, DateTime.Today);
        }

        private void CargarTodoHistorial()
        {
            DateTime inicio = new DateTime(2020, 1, 1);
            dtpInicio.Value = inicio;
            dtpFin.Value = DateTime.Today;
            CargarDatos(null, null);
        }

        private void BtnGenerar_Click(object sender, EventArgs e)
        {
            CargarDatos(dtpInicio.Value.Date, dtpFin.Value.Date);
        }

        private void CargarDatos(DateTime? inicio, DateTime? fin, bool silencioso = false)
        {
            try
            {
                DateTime kpiIni = inicio ?? new DateTime(2020, 1, 1);
                DateTime kpiFin = fin ?? DateTime.Today;

                // Período anterior equivalente para comparativa ▲▼
                int dias = Math.Max(1, (kpiFin.Date - kpiIni.Date).Days + 1);
                DateTime prevIni = kpiIni.Date.AddDays(-dias);
                DateTime prevFin = kpiIni.Date.AddDays(-1);

                var m = VentaService.ObtenerMetricasVentas(inicio, fin);
                var mPrev = inicio.HasValue ? VentaService.ObtenerMetricasVentas(prevIni, prevFin) : null;

                // Meta de hoy siempre sobre ventas de hoy
                var mHoy = VentaService.ObtenerMetricasVentas(DateTime.Today, DateTime.Today);
                metaProgress.SetProgress(mHoy.TotalVentas, AnaliticaService.ObtenerMetaDiaria());

                // Resumen ejecutivo
                lblResumenEjecutivo.Text = AnaliticaService.GenerarResumenEjecutivo(kpiIni, kpiFin, m, mPrev);

                // Mermas y Descuadres
                int regMermas, unidMermas;
                decimal costoMermas;
                MermaService.ObtenerResumenMermas(kpiIni, kpiFin, out regMermas, out unidMermas, out costoMermas);
                decimal pctMermas = m.TotalVentas > 0 ? Math.Round((costoMermas / m.TotalVentas) * 100m, 1) : 0m;

                int turnosCerrados;
                decimal descAcum, ultDesc;
                KpiService.ObtenerDescuadreCaja(kpiIni, kpiFin, out turnosCerrados, out descAcum, out ultDesc);

                // KPIs animados
                kpiVentas.SetData(m.TotalVentas, string.Format("{0} venta(s) completada(s)", m.CantidadVentas), mPrev != null ? (decimal?)mPrev.TotalVentas : null);
                kpiUtilidad.SetData(m.GananciaEstimada, string.Format("Margen: {0:0.0}% sobre ventas", m.MargenPorcentaje), mPrev != null ? (decimal?)mPrev.GananciaEstimada : null);
                kpiTicket.SetData(m.TicketPromedio, "Promedio por venta", mPrev != null ? (decimal?)mPrev.TicketPromedio : null);
                kpiMermas.SetData(costoMermas, string.Format("{0:0.0}% s/ventas ({1} u.)", pctMermas, unidMermas), null, true);
                kpiDescuadre.SetData(descAcum, string.Format("{0} cierre(s) | Últ: ${1:N0}", turnosCerrados, ultDesc), null, true);

                // Gráfico Tendencia
                var serie = AnaliticaService.ObtenerTendenciaVentas(kpiIni, kpiFin);
                chartTendencia.SetData(serie, dias == 1 ? "Ventas por Hora vs Día Anterior" : "Tendencia de Ventas vs Período Anterior");

                // Dona Métodos de Cobro
                chartMetodos.SetData(new List<ChartSlice>
                {
                    new ChartSlice { Label = "Efectivo", Value = m.TotalEfectivo, Color = UITheme.SuccessColor },
                    new ChartSlice { Label = "Tarjeta", Value = m.TotalTarjeta, Color = UITheme.PrimaryColor },
                    new ChartSlice { Label = "Transferencia", Value = m.TotalTransferencia, Color = UITheme.AccentColor }
                });

                // Mapa de calor Día x Hora
                chartHeatmap.SetData(AnaliticaService.ObtenerHeatmapDiaHora(kpiIni, kpiFin));

                // Top Productos Barras
                DataTable dtTop = KpiService.ObtenerTopMasVendidos(kpiIni, kpiFin, 6);
                var bars = new List<BarChartItem>();
                foreach (DataRow r in dtTop.Rows)
                {
                    bars.Add(new BarChartItem
                    {
                        Label = string.Format("{0} ({1} u.)", r["Producto"], r["Unidades"]),
                        Value = Convert.ToDecimal(r["Total Vendido"]),
                        Color = UITheme.PrimaryColor
                    });
                }
                chartTopProductos.SetData(bars, "Top Productos Más Vendidos");

                // Tarjetas de Oportunidades / Estrategias
                RenderizarOportunidades(AnaliticaService.GenerarOportunidades(kpiIni, kpiFin));

                // Tab Productos y Estrategia
                dgvRentabilidad.DataSource = AnaliticaService.ObtenerTopRentabilidad(kpiIni, kpiFin, 15);
                dgvQuiebre.DataSource = AnaliticaService.ObtenerRiesgoQuiebreStock(14, 15);
                dgvSinRotacion.DataSource = AnaliticaService.ObtenerProductosSinRotacion(30, 15);
                dgvCombos.DataSource = AnaliticaService.ObtenerCombosSugeridos(kpiIni, kpiFin, 10);
                FormatearMiniGrids();

                // Tab Vendedores y Caja
                dgvVendedores.DataSource = KpiService.ObtenerRendimientoVendedores(kpiIni, kpiFin);
                dgvTopMermas.DataSource = KpiService.ObtenerTopProductosMerma(kpiIni, kpiFin, 10);
                dgvUltimosCierres.DataSource = KpiService.ObtenerUltimosCierres(10);
                FormatearMiniGrids();

                // Tab Detalle de Ventas (funcionalidad clásica intacta)
                if (chkDetalle.Checked)
                    dtDatosActuales = VentaService.ObtenerVentasDetalladas(inicio, fin);
                else
                    dtDatosActuales = VentaService.ObtenerResumenVentas(kpiIni, kpiFin);

                FiltrarGrillaEnMemoria();
                lblUltimaAct.Text = "Actualizado: " + DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception ex)
            {
                if (!silencioso)
                    MessageBox.Show("Error al cargar analítica: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RenderizarOportunidades(List<OportunidadVenta> ops)
        {
            pnlOportunidades.SuspendLayout();
            pnlOportunidades.Controls.Clear();

            if (ops.Count == 0)
            {
                pnlOportunidades.Controls.Add(new Label
                {
                    Text = "Sin alertas ni oportunidades pendientes por ahora.",
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = UITheme.TextSecondary,
                    AutoSize = true
                });
                pnlOportunidades.ResumeLayout();
                return;
            }

            foreach (var op in ops)
            {
                Color accent = op.Severidad == 3 ? UITheme.DangerColor
                             : (op.Severidad == 2 ? UITheme.WarningColor : UITheme.PrimaryColor);
                if (op.Categoria == "ESTRELLA" || op.Categoria == "META") accent = UITheme.SuccessColor;
                if (op.Categoria == "COMBO") accent = UITheme.AccentColor;

                Panel card = new Panel
                {
                    Size = new Size(375, 118),
                    BackColor = UITheme.PanelBackground,
                    Margin = new Padding(0, 0, 12, 12),
                    Padding = new Padding(14, 10, 12, 10)
                };
                UITheme.SetDoubleBuffered(card, true);
                card.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Rectangle r = new Rectangle(1, 1, card.Width - 3, card.Height - 3);
                    using (GraphicsPath p = UITheme.CreateRoundedPath(r, 10))
                    using (SolidBrush br = new SolidBrush(UITheme.PanelBackground))
                    using (Pen pen = new Pen(UITheme.BorderColor, 1f))
                    {
                        e.Graphics.FillPath(br, p);
                        e.Graphics.DrawPath(pen, p);
                    }
                    using (SolidBrush bar = new SolidBrush(accent))
                    using (GraphicsPath bp = UITheme.CreateRoundedPath(new Rectangle(1, 12, 4, card.Height - 24), 2))
                        e.Graphics.FillPath(bar, bp);
                };

                Label lTit = new Label
                {
                    Text = op.Titulo,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    ForeColor = UITheme.TextPrimary,
                    BackColor = Color.Transparent,
                    Location = new Point(14, 10),
                    Size = new Size(348, 20),
                    AutoEllipsis = true
                };
                Label lDesc = new Label
                {
                    Text = op.Descripcion,
                    Font = new Font("Segoe UI", 8.5f),
                    ForeColor = UITheme.TextSecondary,
                    BackColor = Color.Transparent,
                    Location = new Point(14, 33),
                    Size = new Size(348, 46)
                };
                card.Controls.Add(lTit);
                card.Controls.Add(lDesc);

                if (!string.IsNullOrEmpty(op.AccionTexto))
                {
                    Button btnAcc = new Button
                    {
                        Text = op.AccionTexto + " →",
                        Location = new Point(14, 83),
                        Size = new Size(140, 26),
                        Font = new Font("Segoe UI", 8.2f, FontStyle.Bold)
                    };
                    UITheme.StyleButton(btnAcc, accent, 6);
                    string clave = op.AccionClave;
                    btnAcc.Click += (s, e) => EjecutarAccionOportunidad(clave);
                    card.Controls.Add(btnAcc);
                }

                pnlOportunidades.Controls.Add(card);
            }
            pnlOportunidades.ResumeLayout();
        }

        private void EjecutarAccionOportunidad(string clave)
        {
            switch (clave)
            {
                case "INVENTARIO":
                    AbrirInventario();
                    break;
                case "PRODUCTOS_TAB":
                    tabsPrincipal.SelectedTab = tabProductos;
                    break;
                case "CONFIG_META":
                    ConfigurarMetaDiaria();
                    break;
            }
        }

        private void AbrirInventario()
        {
            using (var inv = new InventarioForm())
            {
                inv.ShowDialog(this);
            }
            BtnGenerar_Click(null, null);
        }

        private void ConfigurarMetaDiaria()
        {
            decimal actual = AnaliticaService.ObtenerMetaDiaria();
            string resp = Interaction.InputBox(
                "Ingresa la meta de ventas diaria en pesos (CLP):",
                "Configurar Meta Diaria",
                actual.ToString("0"));
            if (string.IsNullOrWhiteSpace(resp)) return;

            decimal nueva;
            if (decimal.TryParse(resp.Replace("$", "").Replace(".", "").Trim(), out nueva) && nueva > 0)
            {
                AnaliticaService.GuardarMetaDiaria(nueva);
                BtnGenerar_Click(null, null);
            }
            else
            {
                MessageBox.Show("Ingresa un monto numérico válido mayor a 0.", "Valor inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void FormatearMiniGrids()
        {
            DataGridView[] grids = { dgvRentabilidad, dgvQuiebre, dgvSinRotacion, dgvCombos, dgvVendedores, dgvTopMermas, dgvUltimosCierres };
            foreach (DataGridView g in grids)
            {
                if (g == null || g.Columns.Count == 0) continue;
                foreach (DataGridViewColumn col in g.Columns)
                {
                    if (col.Name == "Total Vendido" || col.Name == "Ingresos" || col.Name == "Utilidad" ||
                        col.Name == "Precio" || col.Name == "Capital Inmovilizado" || col.Name == "Precio Combo (-10%)" ||
                        col.Name == "Costo Perdido" || col.Name == "Esperado" || col.Name == "Contado" || col.Name == "Descuadre")
                    {
                        col.DefaultCellStyle.Format = "C0";
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    }
                    else if (col.Name == "Unidades" || col.Name == "Ventas" || col.Name == "Stock" || col.Name == "Veces Juntos")
                    {
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    }
                }
            }
        }

        // =====================================================================
        // LÓGICA CLÁSICA DE TABLA DETALLE (INTACTA)
        // =====================================================================
        private void FiltrarGrillaEnMemoria()
        {
            if (dtDatosActuales == null) return;
            string filtro = txtBuscar != null ? txtBuscar.Text.Trim().Replace("'", "''") : "";

            if (string.IsNullOrEmpty(filtro))
            {
                dgvReporte.DataSource = dtDatosActuales;
            }
            else
            {
                DataView dv = dtDatosActuales.DefaultView;
                if (chkDetalle.Checked)
                {
                    dv.RowFilter = string.Format(
                        "CONVERT(Folio, 'System.String') LIKE '%{0}%' OR " +
                        "Cajero LIKE '%{0}%' OR " +
                        "[Método Pago] LIKE '%{0}%' OR " +
                        "[RUT Cliente] LIKE '%{0}%' OR " +
                        "[Razón Social] LIKE '%{0}%' OR " +
                        "Estado LIKE '%{0}%'",
                        filtro);
                }
                else
                {
                    dv.RowFilter = string.Format("Fecha LIKE '%{0}%'", filtro);
                }
                dgvReporte.DataSource = dv.ToTable();
            }
            FormatearGrid();
        }

        private void FormatearGrid()
        {
            if (dgvReporte.Columns.Count == 0) return;

            string[] colsMoneda = { "Total", "TotalVentas", "Efectivo", "Tarjeta", "Transferencia" };
            foreach (string col in colsMoneda)
            {
                if (dgvReporte.Columns.Contains(col))
                {
                    dgvReporte.Columns[col].DefaultCellStyle.Format = "C0";
                    dgvReporte.Columns[col].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }

            if (dgvReporte.Columns.Contains("Folio"))
            {
                dgvReporte.Columns["Folio"].Width = 65;
                dgvReporte.Columns["Folio"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            if (dgvReporte.Columns.Contains("Documento")) dgvReporte.Columns["Documento"].Width = 90;
            if (dgvReporte.Columns.Contains("Turno #")) dgvReporte.Columns["Turno #"].Width = 65;

            if (dgvReporte.Columns.Contains("Estado"))
            {
                foreach (DataGridViewRow row in dgvReporte.Rows)
                {
                    if (row.Cells["Estado"].Value != null && row.Cells["Estado"].Value.ToString() == "Anulada")
                    {
                        row.DefaultCellStyle.ForeColor = UITheme.DangerColor;
                        row.DefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Strikeout);
                    }
                }
            }
        }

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
                    MessageBox.Show(string.Format("Ticket de la Venta #{0} enviado a la impresora.", folio), "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                    char sep = ';';
                    for (int i = 0; i < dgvReporte.Columns.Count; i++)
                    {
                        if (!dgvReporte.Columns[i].Visible) continue;
                        string colName = dgvReporte.Columns[i].HeaderText.Replace("\"", "\"\"");
                        sb.Append("\"" + colName + "\"");
                        if (i < dgvReporte.Columns.Count - 1) sb.Append(sep);
                    }
                    sb.AppendLine();

                    foreach (DataGridViewRow row in dgvReporte.Rows)
                    {
                        if (row.IsNewRow) continue;
                        for (int i = 0; i < dgvReporte.Columns.Count; i++)
                        {
                            if (!dgvReporte.Columns[i].Visible) continue;
                            object val = row.Cells[i].Value;
                            string strVal = (val != null ? val.ToString() : "").Replace("\"", "\"\"");
                            sb.Append("\"" + strVal + "\"");
                            if (i < dgvReporte.Columns.Count - 1) sb.Append(sep);
                        }
                        sb.AppendLine();
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));

                    DialogResult abrir = MessageBox.Show(
                        string.Format("Reporte exportado exitosamente con {0} registros en:\n{1}\n\n¿Desea abrir el archivo en Excel ahora mismo?", dgvReporte.Rows.Count, sfd.FileName),
                        "Exportación Exitosa",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information
                    );
                    if (abrir == DialogResult.Yes)
                        Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al exportar archivo: " + ex.Message, "Error de Exportación", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
