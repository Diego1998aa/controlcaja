using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public class HistorialMermasForm : Form
    {
        private DateTimePicker dtpInicio, dtpFin;
        private ComboBox cboMotivo;
        private TextBox txtBuscar;
        private DataGridView dgvMermas;
        private Label lblResumen;
        private DataTable dtActual;

        public HistorialMermasForm()
        {
            InitializeComponent();
            CargarMermas();
        }

        private void InitializeComponent()
        {
            this.Text = "Control e Historial de Mermas | ZyncPOS";
            this.Size = new Size(1020, 640);
            this.MinimumSize = new Size(860, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;

            Panel header = UITheme.CrearHeaderBar(
                "📉  Control e Historial de Mermas",
                "Registro de pérdidas de inventario, motivos y costo financiero perdido");
            this.Controls.Add(header);

            Panel pnlFiltros = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(15, 12, 15, 10)
            };

            Label lblDesde = new Label { Text = "Desde:", Location = new Point(15, 20), AutoSize = true, ForeColor = UITheme.TextSecondary, Font = UITheme.FontSmall };
            dtpInicio = new DateTimePicker
            {
                Location = new Point(62, 16),
                Width = 125,
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(-30)
            };

            Label lblHasta = new Label { Text = "Hasta:", Location = new Point(195, 20), AutoSize = true, ForeColor = UITheme.TextSecondary, Font = UITheme.FontSmall };
            dtpFin = new DateTimePicker
            {
                Location = new Point(238, 16),
                Width = 125,
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };

            Label lblMot = new Label { Text = "Motivo:", Location = new Point(372, 20), AutoSize = true, ForeColor = UITheme.TextSecondary, Font = UITheme.FontSmall };
            cboMotivo = new ComboBox
            {
                Location = new Point(422, 16),
                Width = 155,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            UITheme.StyleComboBox(cboMotivo);
            cboMotivo.Items.Add("Todos");
            cboMotivo.Items.AddRange(MermaService.MotivosDisponibles);
            cboMotivo.SelectedIndex = 0;

            txtBuscar = new TextBox
            {
                Location = new Point(588, 16),
                Width = 190
            };
            UITheme.StyleTextBox(txtBuscar);
            txtBuscar.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) CargarMermas(); };

            RoundedButton btnFiltrar = new RoundedButton
            {
                Text = "🔍 Filtrar",
                Location = new Point(788, 14),
                Size = new Size(95, 32),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.PrimaryLight,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnFiltrar.Click += (s, e) => CargarMermas();

            RoundedButton btnExportar = new RoundedButton
            {
                Text = "📄 CSV",
                Location = new Point(892, 14),
                Size = new Size(95, 32),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6
            };
            btnExportar.Click += BtnExportar_Click;

            pnlFiltros.Controls.AddRange(new Control[] {
                lblDesde, dtpInicio, lblHasta, dtpFin, lblMot, cboMotivo, txtBuscar, btnFiltrar, btnExportar
            });

            Panel pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(15, 10, 15, 10)
            };

            lblResumen = new Label
            {
                Text = "Total perdido en período: $0",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = UITheme.DangerColor,
                Dock = DockStyle.Left,
                AutoSize = true
            };
            pnlBottom.Controls.Add(lblResumen);

            RoundedButton btnCerrar = new RoundedButton
            {
                Text = "Cerrar",
                Dock = DockStyle.Right,
                Width = 110,
                ButtonColor = UITheme.SecondaryColor,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Radius = 6
            };
            btnCerrar.Click += (s, e) => this.Close();
            pnlBottom.Controls.Add(btnCerrar);

            dgvMermas = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false
            };
            UITheme.StyleDataGridView(dgvMermas);

            this.Controls.Add(dgvMermas);
            this.Controls.Add(pnlFiltros);
            this.Controls.Add(pnlBottom);
            dgvMermas.BringToFront();
        }

        private void CargarMermas()
        {
            string motivo = cboMotivo.SelectedItem != null ? cboMotivo.SelectedItem.ToString() : "Todos";
            dtActual = MermaService.ObtenerMermas(dtpInicio.Value, dtpFin.Value, motivo, txtBuscar.Text);
            dgvMermas.DataSource = dtActual;

            if (dgvMermas.Columns.Contains("Costo Unit."))
                dgvMermas.Columns["Costo Unit."].DefaultCellStyle.Format = "C0";
            if (dgvMermas.Columns.Contains("Pérdida Total"))
            {
                dgvMermas.Columns["Pérdida Total"].DefaultCellStyle.Format = "C0";
                dgvMermas.Columns["Pérdida Total"].DefaultCellStyle.ForeColor = UITheme.DangerColor;
            }
            if (dgvMermas.Columns.Contains("ID"))
                dgvMermas.Columns["ID"].Width = 50;

            decimal totalPerdida = 0;
            int totalUnidades = 0;
            foreach (DataRow r in dtActual.Rows)
            {
                if (r["Pérdida Total"] != DBNull.Value) totalPerdida += Convert.ToDecimal(r["Pérdida Total"]);
                if (r["Cantidad"] != DBNull.Value) totalUnidades += Convert.ToInt32(r["Cantidad"]);
            }

            lblResumen.Text = string.Format("Registros: {0}  •  Unidades perdidas: {1}  •  Costo total perdido: {2:C0}",
                dtActual.Rows.Count, totalUnidades, totalPerdida);
        }

        private void BtnExportar_Click(object sender, EventArgs e)
        {
            if (dtActual == null || dtActual.Rows.Count == 0)
            {
                MessageBox.Show("No hay mermas para exportar en el filtro actual.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Archivo CSV (*.csv)|*.csv";
                sfd.FileName = string.Format("Mermas_{0:yyyyMMdd}.csv", DateTime.Now);
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    var sb = new StringBuilder();
                    var cols = new string[dtActual.Columns.Count];
                    for (int i = 0; i < dtActual.Columns.Count; i++)
                        cols[i] = dtActual.Columns[i].ColumnName;
                    sb.AppendLine(string.Join(";", cols));

                    foreach (DataRow row in dtActual.Rows)
                    {
                        var vals = new string[dtActual.Columns.Count];
                        for (int i = 0; i < dtActual.Columns.Count; i++)
                        {
                            string v = row[i] != DBNull.Value ? row[i].ToString().Replace(";", ",").Replace("\r", " ").Replace("\n", " ") : "";
                            vals[i] = v;
                        }
                        sb.AppendLine(string.Join(";", vals));
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("Historial de mermas exportado correctamente.", "Exportación", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
    }
}
