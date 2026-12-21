using System;
using System.Drawing;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class MovimientoCajaForm : Form
    {
        private RadioButton rdoIngreso;
        private RadioButton rdoEgreso;
        private TextBox txtMonto;
        private TextBox txtMotivo;
        private TurnoCaja turnoActivo;

        public MovimientoCajaForm()
        {
            this.turnoActivo = CajaService.ObtenerTurnoActivo();
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Movimiento de Caja Chica | ZyncPOS";
            this.Size = new Size(540, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;

            // Header Bar
            Panel header = UITheme.CrearHeaderBar(
                "💸  Movimiento de Caja Chica",
                turnoActivo != null
                    ? string.Format("Turno activo #{0}  •  Cajero: {1}", turnoActivo.IdTurno, turnoActivo.NombreUsuario)
                    : "No hay turno activo"
            );

            Panel pnlContenido = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(30, 20, 30, 20),
                BackColor = Color.Transparent
            };

            // Selector Tipo de Movimiento
            Label lblTipo = new Label
            {
                Text = "TIPO DE MOVIMIENTO:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 24
            };
            pnlContenido.Controls.Add(lblTipo);

            Panel pnlTipo = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.Transparent
            };

            rdoEgreso = new RadioButton
            {
                Text = "🔴 Salida / Gasto / Retiro",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = UITheme.DangerColor,
                Location = new Point(10, 8),
                Size = new Size(230, 32),
                Checked = true,
                Cursor = Cursors.Hand
            };

            rdoIngreso = new RadioButton
            {
                Text = "🟢 Entrada / Ingreso Extra",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                Location = new Point(245, 8),
                Size = new Size(220, 32),
                Cursor = Cursors.Hand
            };

            pnlTipo.Controls.Add(rdoEgreso);
            pnlTipo.Controls.Add(rdoIngreso);
            pnlContenido.Controls.Add(pnlTipo);

            Panel sep1 = new Panel { Dock = DockStyle.Top, Height = 15 };
            pnlContenido.Controls.Add(sep1);

            // Monto
            Label lblMonto = new Label
            {
                Text = "MONTO EN EFECTIVO ($ CLP):",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Dock = DockStyle.Top,
                Height = 24
            };
            pnlContenido.Controls.Add(lblMonto);

            txtMonto = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 44,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Right,
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = UITheme.TextPrimary
            };
            pnlContenido.Controls.Add(txtMonto);

            Panel sep2 = new Panel { Dock = DockStyle.Top, Height = 15 };
            pnlContenido.Controls.Add(sep2);

            // Motivo
            Label lblMotivo = new Label
            {
                Text = "MOTIVO / DESCRIPCIÓN (OBLIGATORIO):",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 24
            };
            pnlContenido.Controls.Add(lblMotivo);

            txtMotivo = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = UITheme.TextPrimary
            };
            pnlContenido.Controls.Add(txtMotivo);

            // Sugerencias rápidas de motivos
            Label lblSugerencias = new Label
            {
                Text = "Motivos frecuentes (clic para seleccionar):",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 22
            };
            pnlContenido.Controls.Add(lblSugerencias);

            FlowLayoutPanel pnlMotivosRapidos = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 70,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = Color.Transparent
            };

            string[] motivosSugeridos = {
                "Pago a proveedor",
                "Compra artículos aseo",
                "Retiro a caja fuerte",
                "Pago delivery/flete",
                "Sencillo de cambio"
            };

            foreach (string m in motivosSugeridos)
            {
                Button btnMotivo = new Button
                {
                    Text = m,
                    AutoSize = true,
                    Height = 28,
                    Cursor = Cursors.Hand,
                    Font = new Font("Segoe UI", 8.5f)
                };
                UITheme.StyleButton(btnMotivo, UITheme.SecondaryColor);
                string textoMotivo = m;
                btnMotivo.Click += (s, e) =>
                {
                    txtMotivo.Text = textoMotivo;
                    if (textoMotivo.Contains("Sencillo"))
                    {
                        rdoIngreso.Checked = true;
                    }
                    else
                    {
                        rdoEgreso.Checked = true;
                    }
                    txtMonto.Focus();
                };
                pnlMotivosRapidos.Controls.Add(btnMotivo);
            }
            pnlContenido.Controls.Add(pnlMotivosRapidos);

            // Panel de Botones inferior
            Panel pnlBotones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 55,
                BackColor = Color.Transparent
            };

            RoundedButton btnGuardar = new RoundedButton
            {
                Text = "✔ REGISTRAR MOVIMIENTO",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.PrimaryLight,
                PressColor = UITheme.PrimaryDark,
                Size = new Size(240, 48),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnGuardar.Click += BtnGuardar_Click;

            RoundedButton btnCancelar = new RoundedButton
            {
                Text = "✕ CANCELAR",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ButtonColor = UITheme.DangerColor,
                HoverColor = UITheme.LightenColor(UITheme.DangerColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.DangerColor, 15),
                Size = new Size(150, 48),
                Radius = 8,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            btnCancelar.Click += (s, e) => this.Close();

            pnlBotones.Resize += (s, e) =>
            {
                int gap = 16;
                int startX = (pnlBotones.ClientSize.Width - (btnGuardar.Width + gap + btnCancelar.Width)) / 2;
                if (startX < 0) startX = 0;
                int by = (pnlBotones.ClientSize.Height - btnGuardar.Height) / 2;
                btnGuardar.Location = new Point(startX, by);
                btnCancelar.Location = new Point(startX + btnGuardar.Width + gap, by);
            };

            pnlBotones.Controls.Add(btnGuardar);
            pnlBotones.Controls.Add(btnCancelar);
            pnlContenido.Controls.Add(pnlBotones);

            this.Controls.Add(pnlContenido);
            this.Controls.Add(header);
            this.AcceptButton = btnGuardar;
            this.CancelButton = btnCancelar;
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (turnoActivo == null)
            {
                MessageBox.Show("No hay un turno de caja abierto en este momento.", "Caja Cerrada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal monto;
            string textoLimpio = txtMonto.Text.Replace("$", "").Replace(".", "").Trim();
            if (!decimal.TryParse(textoLimpio, out monto) || monto <= 0)
            {
                MessageBox.Show("Por favor ingrese un monto válido mayor a $0.", "Monto inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtMonto.Focus();
                return;
            }

            string motivo = txtMotivo.Text.Trim();
            if (string.IsNullOrWhiteSpace(motivo))
            {
                MessageBox.Show("Debe ingresar un motivo o justificación para el movimiento.", "Motivo requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtMotivo.Focus();
                return;
            }

            string tipo = rdoIngreso.Checked ? "INGRESO" : "EGRESO";

            try
            {
                int idUsuario = SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.IdUsuario : 1;
                CajaService.RegistrarMovimiento(turnoActivo.IdTurno, idUsuario, tipo, monto, motivo);

                string mensaje = string.Format("Movimiento registrado con éxito:\n\nTipo: {0}\nMonto: {1:C0}\nMotivo: {2}",
                    tipo == "INGRESO" ? "Entrada de dinero" : "Salida / Gasto", monto, motivo);

                MessageBox.Show(mensaje, "Movimiento de Caja", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al registrar movimiento: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
