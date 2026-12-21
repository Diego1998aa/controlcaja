using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class HistorialTurnosForm : Form
    {
        private DateTimePicker dtpInicio, dtpFin;
        private DataGridView dgvTurnos;

        public HistorialTurnosForm()
        {
            InitializeComponent();
            this.Load += (s, e) => CargarTurnos();
        }

        private void InitializeComponent()
        {
            this.Size = new Size(1100, 640);
            this.MinimumSize = new Size(950, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;

            // Header Bar
            Panel header = UITheme.CrearHeaderBar(
                "📜  Historial de Turnos y Arqueos de Caja",
                "Consulte aperturas, cierres, cuadraturas de efectivo y reimprima comprobantes"
            );
            this.Controls.Add(header);

            // Panel de Filtros y Acciones
            Panel pnlFiltros = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(15, 12, 15, 12)
            };

            Label lblDesde = new Label
            {
                Text = "DESDE:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(15, 12),
                AutoSize = true
            };

            dtpInicio = new DateTimePicker
            {
                Location = new Point(15, 32),
                Width = 120,
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI", 10),
                Value = DateTime.Now.AddDays(-7)
            };
            UITheme.StyleDateTimePicker(dtpInicio);

            Label lblHasta = new Label
            {
                Text = "HASTA:",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(150, 12),
                AutoSize = true
            };

            dtpFin = new DateTimePicker
            {
                Location = new Point(150, 32),
                Width = 120,
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI", 10),
                Value = DateTime.Now
            };
            UITheme.StyleDateTimePicker(dtpFin);

            Button btnFiltrar = new Button
            {
                Text = "🔍 Filtrar",
                Location = new Point(285, 28),
                Size = new Size(110, 34),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnFiltrar, UITheme.PrimaryColor);
            btnFiltrar.Click += (s, e) => CargarTurnos();

            Button btnVerTodo = new Button
            {
                Text = "📋 Ver Todo",
                Location = new Point(405, 28),
                Size = new Size(115, 34),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnVerTodo, UITheme.SecondaryColor);
            btnVerTodo.Click += (s, e) => CargarTurnos(verTodo: true);

            // Botón Reimprimir Comprobante
            Button btnReimprimir = new Button
            {
                Text = "🖨️ Reimprimir Comprobante",
                Location = new Point(530, 28),
                Size = new Size(210, 34),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnReimprimir, UITheme.AccentColor);
            btnReimprimir.Click += (s, e) => ReimprimirComprobanteSeleccionado();

            // Botón Ver Movimientos Caja Chica
            Button btnMovs = new Button
            {
                Text = "💸 Ver Gastos/Ingresos",
                Location = new Point(750, 28),
                Size = new Size(190, 34),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            UITheme.StyleButton(btnMovs, Color.FromArgb(79, 70, 229));
            btnMovs.Click += (s, e) => VerMovimientosSeleccionados();

            pnlFiltros.Controls.Add(lblDesde);
            pnlFiltros.Controls.Add(dtpInicio);
            pnlFiltros.Controls.Add(lblHasta);
            pnlFiltros.Controls.Add(dtpFin);
            pnlFiltros.Controls.Add(btnFiltrar);
            pnlFiltros.Controls.Add(btnVerTodo);
            pnlFiltros.Controls.Add(btnReimprimir);
            pnlFiltros.Controls.Add(btnMovs);

            this.Controls.Add(pnlFiltros);

            // Grid de Turnos
            dgvTurnos = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                Font = new Font("Segoe UI", 10),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            UITheme.StyleDataGridView(dgvTurnos);
            dgvTurnos.CellDoubleClick += (s, e) => ReimprimirComprobanteSeleccionado();

            this.Controls.Add(dgvTurnos);
        }

        private void CargarTurnos(bool verTodo = false)
        {
            DateTime? ini = verTodo ? (DateTime?)null : dtpInicio.Value.Date;
            DateTime? fin = verTodo ? (DateTime?)null : dtpFin.Value.Date;

            DataTable dt = CajaService.ObtenerHistorialTurnos(ini, fin);
            dgvTurnos.DataSource = dt;

            // Formato de columnas de moneda
            string[] colsMoneda = { "Fondo Inicial", "Ventas Efectivo", "Ventas Tarjeta", "Ventas Transf.", "Ingresos", "Egresos", "Esperado", "Real Contado", "Diferencia" };
            foreach (string col in colsMoneda)
            {
                if (dgvTurnos.Columns[col] != null)
                {
                    dgvTurnos.Columns[col].DefaultCellStyle.Format = "C0";
                    dgvTurnos.Columns[col].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }

            // Destacar estado
            foreach (DataGridViewRow r in dgvTurnos.Rows)
            {
                string estado = r.Cells["Estado"] != null && r.Cells["Estado"].Value != null ? r.Cells["Estado"].Value.ToString() : "";
                if (estado == "ABIERTO")
                {
                    r.DefaultCellStyle.BackColor = Color.FromArgb(20, 83, 45); // Verde oscuro
                    r.DefaultCellStyle.ForeColor = Color.White;
                }
            }
        }

        private void ReimprimirComprobanteSeleccionado()
        {
            if (dgvTurnos.SelectedRows.Count == 0)
            {
                MessageBox.Show("Por favor seleccione un turno de la lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int idTurno = Convert.ToInt32(dgvTurnos.SelectedRows[0].Cells["Turno #"].Value);
            ResumenTurnoCaja resumen = CajaService.ObtenerResumenTurno(idTurno);
            if (resumen != null)
            {
                bool esCierreFinal = resumen.Estado == "CERRADO";
                CajaService.ImprimirTicketArqueo(resumen, esCierreFinal);
            }
        }

        private void VerMovimientosSeleccionados()
        {
            if (dgvTurnos.SelectedRows.Count == 0)
            {
                MessageBox.Show("Por favor seleccione un turno de la lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int idTurno = Convert.ToInt32(dgvTurnos.SelectedRows[0].Cells["Turno #"].Value);
            DataTable dtMovs = CajaService.ObtenerMovimientosTurno(idTurno);

            using (Form dlg = new Form())
            {
                dlg.Text = string.Format("Movimientos de Caja Chica - Turno #{0}", idTurno);
                dlg.Size = new Size(700, 480);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = UITheme.DarkBackground;
                dlg.ForeColor = UITheme.TextPrimary;

                Panel top = UITheme.CrearHeaderBar(string.Format("Movimientos de Caja - Turno #{0}", idTurno), "Detalle de ingresos y egresos registrados");
                dlg.Controls.Add(top);

                DataGridView grid = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    DataSource = dtMovs,
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    RowHeadersVisible = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
                };
                UITheme.StyleDataGridView(grid);

                if (grid.Columns["Monto"] != null)
                {
                    grid.Columns["Monto"].DefaultCellStyle.Format = "C0";
                    grid.Columns["Monto"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                dlg.Controls.Add(grid);

                Panel bot = new Panel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(12) };
                RoundedButton btnCerrar = new RoundedButton { Text = "Cerrar", Dock = DockStyle.Right, Width = 110, ButtonColor = UITheme.SecondaryColor, Radius = 6 };
                btnCerrar.Click += (s, e) => dlg.Close();
                bot.Controls.Add(btnCerrar);
                dlg.Controls.Add(bot);

                dlg.ShowDialog(this);
            }
        }
    }
}
