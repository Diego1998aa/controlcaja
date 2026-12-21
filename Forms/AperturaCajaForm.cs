using System;
using System.Drawing;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class AperturaCajaForm : Form
    {
        private TextBox txtMontoInicial;
        private TextBox txtObservaciones;
        public int IdTurnoCreado { get; private set; }

        public AperturaCajaForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Apertura de Caja | ZyncPOS";
            this.Size = new Size(540, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;

            // Header Bar
            Panel header = UITheme.CrearHeaderBar(
                "💵  Apertura de Turno de Caja",
                "Ingrese el fondo de sencillo / efectivo inicial para comenzar a operar"
            );

            Panel pnlContenido = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(25, 15, 25, 15),
                BackColor = Color.Transparent
            };

            // Info del Cajero
            string nombreCajero = SesionActual.UsuarioActivo != null
                ? (!string.IsNullOrWhiteSpace(SesionActual.UsuarioActivo.NombreCompleto) ? SesionActual.UsuarioActivo.NombreCompleto : SesionActual.UsuarioActivo.NombreUsuario)
                : "Cajero";

            Panel pnlInfo = new Panel
            {
                Dock = DockStyle.Top,
                Height = 65,
                BackColor = UITheme.SurfaceColor,
                Padding = new Padding(15, 10, 15, 10)
            };

            Label lblCajero = new Label
            {
                Text = "👤  Cajero(a) a cargo: " + nombreCajero,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 22
            };

            Label lblFecha = new Label
            {
                Text = "🕒  Fecha y hora: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                Font = new Font("Segoe UI", 9),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 20
            };

            pnlInfo.Controls.Add(lblFecha);
            pnlInfo.Controls.Add(lblCajero);
            pnlContenido.Controls.Add(pnlInfo);

            Panel sep1 = new Panel { Dock = DockStyle.Top, Height = 15 };
            pnlContenido.Controls.Add(sep1);

            // Monto Inicial
            Label lblMonto = new Label
            {
                Text = "MONTO INICIAL EN EFECTIVO (FONDO DE CAJA):",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Dock = DockStyle.Top,
                Height = 24
            };
            pnlContenido.Controls.Add(lblMonto);

            txtMontoInicial = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 44,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Right,
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = UITheme.SuccessColor,
                Text = "50000"
            };
            txtMontoInicial.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    BtnAbrir_Click(s, e);
                    e.SuppressKeyPress = true;
                }
            };
            pnlContenido.Controls.Add(txtMontoInicial);

            Panel sep2 = new Panel { Dock = DockStyle.Top, Height = 10 };
            pnlContenido.Controls.Add(sep2);

            // Botones de montos sugeridos comunes en Chile
            Label lblSugeridos = new Label
            {
                Text = "Fondos rápidos sugeridos:",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 20
            };
            pnlContenido.Controls.Add(lblSugeridos);

            FlowLayoutPanel pnlPresets = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            int[] montos = { 20000, 30000, 50000, 100000 };
            foreach (int m in montos)
            {
                Button btnPreset = new Button
                {
                    Text = string.Format("${0:N0}", m),
                    Size = new Size(110, 32),
                    Cursor = Cursors.Hand,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold)
                };
                UITheme.StyleButton(btnPreset, UITheme.SecondaryColor);
                int val = m;
                btnPreset.Click += (s, e) =>
                {
                    txtMontoInicial.Text = val.ToString();
                    txtMontoInicial.Focus();
                    txtMontoInicial.SelectAll();
                };
                pnlPresets.Controls.Add(btnPreset);
            }
            pnlContenido.Controls.Add(pnlPresets);

            Panel sep3 = new Panel { Dock = DockStyle.Top, Height = 15 };
            pnlContenido.Controls.Add(sep3);

            // Observaciones
            Label lblObs = new Label
            {
                Text = "OBSERVACIONES / COMENTARIO (OPCIONAL):",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 22
            };
            pnlContenido.Controls.Add(lblObs);

            txtObservaciones = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 30,
                Font = new Font("Segoe UI", 10),
                BackColor = Color.FromArgb(55, 65, 81),
                ForeColor = UITheme.TextPrimary
            };
            pnlContenido.Controls.Add(txtObservaciones);

            // Panel de Botones inferior
            Panel pnlBotones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 55,
                BackColor = Color.Transparent
            };

            RoundedButton btnAbrir = new RoundedButton
            {
                Text = "✔ ABRIR CAJA",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Size = new Size(220, 48),
                Radius = 8,
                Cursor = Cursors.Hand
            };
            btnAbrir.Click += BtnAbrir_Click;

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
                int startX = (pnlBotones.ClientSize.Width - (btnAbrir.Width + gap + btnCancelar.Width)) / 2;
                if (startX < 0) startX = 0;
                int by = (pnlBotones.ClientSize.Height - btnAbrir.Height) / 2;
                btnAbrir.Location = new Point(startX, by);
                btnCancelar.Location = new Point(startX + btnAbrir.Width + gap, by);
            };

            pnlBotones.Controls.Add(btnAbrir);
            pnlBotones.Controls.Add(btnCancelar);
            pnlContenido.Controls.Add(pnlBotones);

            this.Controls.Add(pnlContenido);
            this.Controls.Add(header);
            this.AcceptButton = btnAbrir;
            this.CancelButton = btnCancelar;
        }

        private void BtnAbrir_Click(object sender, EventArgs e)
        {
            decimal monto;
            string textoLimpio = txtMontoInicial.Text.Replace("$", "").Replace(".", "").Trim();
            if (!decimal.TryParse(textoLimpio, out monto) || monto < 0)
            {
                MessageBox.Show("Por favor ingrese un monto inicial válido (mayor o igual a $0).", "Monto inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtMontoInicial.Focus();
                return;
            }

            try
            {
                int idUsuario = SesionActual.UsuarioActivo != null ? SesionActual.UsuarioActivo.IdUsuario : 1;
                IdTurnoCreado = CajaService.AbrirTurno(idUsuario, monto, txtObservaciones.Text.Trim());

                MessageBox.Show(
                    string.Format("¡Caja abierta exitosamente!\n\nTurno Nº: {0}\nFondo inicial: {1:C0}\n\nYa puede comenzar a procesar cobros.", IdTurnoCreado, monto),
                    "Apertura de Caja Exitosa",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al abrir caja: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
