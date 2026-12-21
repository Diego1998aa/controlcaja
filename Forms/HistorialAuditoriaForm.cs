using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class HistorialAuditoriaForm : Form
    {
        private DateTimePicker dtpInicio;
        private DateTimePicker dtpFin;
        private TextBox txtFiltro;
        private DataGridView dgvAuditoria;

        public HistorialAuditoriaForm()
        {
            InitializeComponent();
            this.Load += (s, e) => CargarDatos();
        }

        private void InitializeComponent()
        {
            this.Text = "Registro de Auditoría y Seguridad";
            this.Size = new Size(1000, 620);
            this.MinimumSize = new Size(880, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;

            UITheme.ApplyTheme(this);

            var header = UITheme.CrearHeaderBar("Registro de Auditoría y Trazabilidad", "Historial de acciones críticas realizadas en el sistema");
            this.Controls.Add(header);

            // Panel de filtros
            Panel pnlFiltros = new Panel
            {
                Dock = DockStyle.Top,
                Height = 75,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(20, 10, 20, 10)
            };

            Label lblDesde = new Label { Text = "DESDE:", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = UITheme.TextSecondary, Location = new Point(20, 12), AutoSize = true };
            dtpInicio = new DateTimePicker { Location = new Point(20, 32), Width = 115, Format = DateTimePickerFormat.Short };
            dtpInicio.Value = DateTime.Now.AddDays(-7);
            UITheme.StyleDateTimePicker(dtpInicio);

            Label lblHasta = new Label { Text = "HASTA:", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = UITheme.TextSecondary, Location = new Point(150, 12), AutoSize = true };
            dtpFin = new DateTimePicker { Location = new Point(150, 32), Width = 115, Format = DateTimePickerFormat.Short };
            UITheme.StyleDateTimePicker(dtpFin);

            Label lblBuscar = new Label { Text = "BUSCAR (USUARIO / ACCIÓN / DETALLE):", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = UITheme.TextSecondary, Location = new Point(285, 12), AutoSize = true };
            txtFiltro = new TextBox { Location = new Point(285, 32), Width = 280, Font = new Font("Segoe UI", 10) };
            UITheme.StyleTextBox(txtFiltro);
            txtFiltro.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) CargarDatos(); };

            RoundedButton btnBuscar = new RoundedButton
            {
                Text = "FILTRAR",
                IconText = "🔍",
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.PrimaryLight,
                Location = new Point(585, 27),
                Size = new Size(115, 36),
                Radius = 6,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            btnBuscar.Click += (s, e) => CargarDatos();

            RoundedButton btnTodos = new RoundedButton
            {
                Text = "VER TODO",
                ButtonColor = Color.FromArgb(55, 65, 81),
                HoverColor = Color.FromArgb(75, 85, 99),
                Location = new Point(710, 27),
                Size = new Size(105, 36),
                Radius = 6,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnTodos.Click += (s, e) =>
            {
                txtFiltro.Clear();
                dtpInicio.Value = DateTime.Now.AddDays(-30);
                dtpFin.Value = DateTime.Now;
                CargarDatos();
            };

            pnlFiltros.Controls.Add(lblDesde);
            pnlFiltros.Controls.Add(dtpInicio);
            pnlFiltros.Controls.Add(lblHasta);
            pnlFiltros.Controls.Add(dtpFin);
            pnlFiltros.Controls.Add(lblBuscar);
            pnlFiltros.Controls.Add(txtFiltro);
            pnlFiltros.Controls.Add(btnBuscar);
            pnlFiltros.Controls.Add(btnTodos);

            this.Controls.Add(pnlFiltros);

            // Grilla
            dgvAuditoria = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = UITheme.DarkBackground
            };
            UITheme.StyleDataGridView(dgvAuditoria);

            this.Controls.Add(dgvAuditoria);
            pnlFiltros.BringToFront();
        }

        private void CargarDatos()
        {
            DataTable dt = AuditoriaService.ObtenerHistorial(dtpInicio.Value, dtpFin.Value, txtFiltro.Text);
            dgvAuditoria.DataSource = dt;

            if (dgvAuditoria.Columns["ID"] != null) dgvAuditoria.Columns["ID"].FillWeight = 8;
            if (dgvAuditoria.Columns["Fecha/Hora"] != null) dgvAuditoria.Columns["Fecha/Hora"].FillWeight = 16;
            if (dgvAuditoria.Columns["Usuario"] != null) dgvAuditoria.Columns["Usuario"].FillWeight = 12;
            if (dgvAuditoria.Columns["Módulo"] != null) dgvAuditoria.Columns["Módulo"].FillWeight = 12;
            if (dgvAuditoria.Columns["Acción"] != null) dgvAuditoria.Columns["Acción"].FillWeight = 18;
            if (dgvAuditoria.Columns["Detalle"] != null) dgvAuditoria.Columns["Detalle"].FillWeight = 34;
        }
    }
}
