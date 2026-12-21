using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class BuscarClienteModal : Form
    {
        public Cliente ClienteSeleccionado { get; private set; }

        private TextBox txtBuscar;
        private DataGridView dgvClientes;
        private List<Cliente> clientesActuales = new List<Cliente>();

        public BuscarClienteModal()
        {
            InitializeComponent();
            CargarClientes("");
        }

        private void InitializeComponent()
        {
            this.Text = "Buscar Cliente para Facturación";
            this.Size = new Size(680, 480);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            UITheme.ApplyTheme(this);

            var header = UITheme.CrearHeaderBar("Directorio de Clientes", "Seleccione un cliente registrado para emitir Factura");
            this.Controls.Add(header);

            Panel pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 15, 20, 15),
                BackColor = UITheme.DarkBackground
            };

            // Barra de búsqueda
            Panel pnlSearch = new Panel
            {
                Dock = DockStyle.Top,
                Height = 45
            };

            Label lblBuscar = new Label
            {
                Text = "🔍 Buscar por RUT o Nombre:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(0, 10),
                AutoSize = true
            };

            txtBuscar = new TextBox
            {
                Location = new Point(190, 6),
                Width = 320,
                Font = new Font("Segoe UI", 11)
            };
            UITheme.StyleTextBox(txtBuscar);
            txtBuscar.TextChanged += (s, e) => CargarClientes(txtBuscar.Text);
            txtBuscar.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Down && dgvClientes.Rows.Count > 0)
                {
                    dgvClientes.Focus();
                }
            };

            pnlSearch.Controls.Add(lblBuscar);
            pnlSearch.Controls.Add(txtBuscar);

            // Grilla de clientes
            dgvClientes = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false
            };
            UITheme.StyleDataGridView(dgvClientes);

            dgvClientes.Columns.Add("RUT", "R.U.T.");
            dgvClientes.Columns.Add("RazonSocial", "Razón Social / Empresa");
            dgvClientes.Columns.Add("Giro", "Giro Comercial");
            dgvClientes.Columns.Add("Comuna", "Comuna");

            dgvClientes.Columns["RUT"].FillWeight = 25;
            dgvClientes.Columns["RazonSocial"].FillWeight = 40;
            dgvClientes.Columns["Giro"].FillWeight = 20;
            dgvClientes.Columns["Comuna"].FillWeight = 15;

            dgvClientes.CellDoubleClick += (s, e) => SeleccionarActual();
            dgvClientes.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    SeleccionarActual();
                }
            };

            // Botones inferiores
            Panel pnlBotones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 55,
                Padding = new Padding(0, 10, 0, 0)
            };

            RoundedButton btnSeleccionar = new RoundedButton
            {
                Text = "SELECCIONAR",
                IconText = "✔",
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.LightenColor(UITheme.PrimaryColor, 20),
                Size = new Size(160, 40),
                Location = new Point(pnlMain.ClientSize.Width - 340, 8),
                Radius = 8
            };
            btnSeleccionar.Click += (s, e) => SeleccionarActual();

            RoundedButton btnCancelar = new RoundedButton
            {
                Text = "CANCELAR",
                IconText = "✕",
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 20),
                Size = new Size(130, 40),
                Location = new Point(pnlMain.ClientSize.Width - 160, 8),
                Radius = 8,
                DialogResult = DialogResult.Cancel
            };
            btnCancelar.Click += (s, e) => this.Close();

            pnlBotones.Resize += (s, e) =>
            {
                btnCancelar.Location = new Point(pnlBotones.ClientSize.Width - btnCancelar.Width - 10, 8);
                btnSeleccionar.Location = new Point(btnCancelar.Left - btnSeleccionar.Width - 10, 8);
            };

            pnlBotones.Controls.Add(btnSeleccionar);
            pnlBotones.Controls.Add(btnCancelar);

            pnlMain.Controls.Add(dgvClientes);
            pnlMain.Controls.Add(pnlSearch);
            pnlMain.Controls.Add(pnlBotones);

            this.Controls.Add(pnlMain);
            pnlMain.BringToFront();

            this.Shown += (s, e) => txtBuscar.Focus();
        }

        private void CargarClientes(string filtro)
        {
            dgvClientes.Rows.Clear();
            clientesActuales = ClienteService.Buscar(filtro, 50);

            foreach (var c in clientesActuales)
            {
                dgvClientes.Rows.Add(c.RUT, c.RazonSocial, c.Giro, c.Comuna);
            }
        }

        private void SeleccionarActual()
        {
            if (dgvClientes.SelectedRows.Count > 0)
            {
                int index = dgvClientes.SelectedRows[0].Index;
                if (index >= 0 && index < clientesActuales.Count)
                {
                    this.ClienteSeleccionado = clientesActuales[index];
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            else
            {
                MessageBox.Show("Por favor seleccione un cliente de la lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
