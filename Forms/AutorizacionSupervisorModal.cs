using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public class AutorizacionSupervisorModal : Form
    {
        private ComboBox cboSupervisores;
        private TextBox txtPassword;
        private Label lblError;
        private RoundedButton btnAutorizar;
        private RoundedButton btnCancelar;

        public Usuario SupervisorAutorizado { get; private set; }

        public AutorizacionSupervisorModal(string motivo = "Autorización de operación especial")
        {
            InitializeComponent(motivo);
            CargarSupervisores();
        }

        private void InitializeComponent(string motivo)
        {
            this.Text = "Autorización de Supervisor";
            this.Size = new Size(460, 360);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = UITheme.DarkBackground;
            this.ForeColor = UITheme.TextPrimary;

            // Header Bar
            Panel header = UITheme.CrearHeaderBar("🛡️ Autorización de Supervisor", motivo);
            header.Height = 65;

            Panel pnlContenido = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24, 15, 24, 15),
                BackColor = UITheme.PanelBackground
            };

            Label lblInfo = new Label
            {
                Text = "Esta acción requiere validación de un usuario con rol de Supervisor.",
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextSecondary,
                Dock = DockStyle.Top,
                Height = 24
            };
            pnlContenido.Controls.Add(lblInfo);

            // Supervisor
            Label lblUser = new Label
            {
                Text = "Supervisor:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(24, 45),
                AutoSize = true
            };
            pnlContenido.Controls.Add(lblUser);

            cboSupervisores = new ComboBox
            {
                Location = new Point(24, 68),
                Size = new Size(392, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10f)
            };
            UITheme.StyleComboBox(cboSupervisores);
            pnlContenido.Controls.Add(cboSupervisores);

            // Contraseña
            Label lblPass = new Label
            {
                Text = "Contraseña del Supervisor:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(24, 110),
                AutoSize = true
            };
            pnlContenido.Controls.Add(lblPass);

            txtPassword = new TextBox
            {
                Location = new Point(24, 133),
                Size = new Size(392, 28),
                Font = new Font("Segoe UI", 11f),
                UseSystemPasswordChar = true
            };
            UITheme.StyleTextBox(txtPassword);
            txtPassword.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    ValidarAutorizacion();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            pnlContenido.Controls.Add(txtPassword);

            // Label de Error
            lblError = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.DangerColor,
                Location = new Point(24, 172),
                Size = new Size(392, 20),
                TextAlign = ContentAlignment.MiddleLeft
            };
            pnlContenido.Controls.Add(lblError);

            // Botones
            Panel pnlBotones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 55,
                Padding = new Padding(0, 8, 0, 8)
            };

            btnAutorizar = new RoundedButton
            {
                Text = "✔ AUTORIZAR",
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 20),
                Size = new Size(150, 38),
                Radius = 6,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(110, 8),
                Cursor = Cursors.Hand
            };
            btnAutorizar.Click += (s, e) => ValidarAutorizacion();

            btnCancelar = new RoundedButton
            {
                Text = "✕ Cancelar",
                ButtonColor = Color.FromArgb(75, 85, 99),
                HoverColor = Color.FromArgb(107, 114, 128),
                Size = new Size(110, 38),
                Radius = 6,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(275, 8),
                Cursor = Cursors.Hand
            };
            btnCancelar.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            pnlBotones.Controls.Add(btnAutorizar);
            pnlBotones.Controls.Add(btnCancelar);
            pnlContenido.Controls.Add(pnlBotones);

            this.Controls.Add(pnlContenido);
            this.Controls.Add(header);
            this.Shown += (s, e) => txtPassword.Focus();
        }

        private void CargarSupervisores()
        {
            var usuarios = UsuarioService.ObtenerTodosLosUsuarios();
            var supervisores = usuarios.Where(u => u.Rol == RolesPermisos.Supervisor && u.Activo).ToList();

            cboSupervisores.Items.Clear();
            foreach (var sup in supervisores)
            {
                cboSupervisores.Items.Add(string.Format("{0} ({1})", sup.NombreCompleto, sup.NombreUsuario));
            }

            if (cboSupervisores.Items.Count > 0)
                cboSupervisores.SelectedIndex = 0;
            else
                cboSupervisores.Items.Add("No hay supervisores registrados");
        }

        private void ValidarAutorizacion()
        {
            lblError.Text = "";
            string pass = txtPassword.Text;

            if (string.IsNullOrEmpty(pass))
            {
                lblError.Text = "Ingrese la contraseña del supervisor.";
                txtPassword.Focus();
                return;
            }

            if (cboSupervisores.SelectedItem == null)
            {
                lblError.Text = "Seleccione un supervisor.";
                return;
            }

            string itemText = cboSupervisores.SelectedItem.ToString();
            int startIndex = itemText.IndexOf('(');
            int endIndex = itemText.IndexOf(')');
            if (startIndex == -1 || endIndex == -1)
            {
                lblError.Text = "Error al identificar supervisor.";
                return;
            }

            string username = itemText.Substring(startIndex + 1, endIndex - startIndex - 1).Trim();
            var sup = UsuarioService.Autenticar(username, pass);

            if (sup == null)
            {
                lblError.Text = "Contraseña incorrecta.";
                txtPassword.SelectAll();
                txtPassword.Focus();
                return;
            }

            if (sup.Rol != RolesPermisos.Supervisor)
            {
                lblError.Text = "El usuario validado no tiene privilegios de supervisor.";
                return;
            }

            SupervisorAutorizado = sup;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        /// <summary>
        /// Solicita autorización. Si el usuario activo ya es supervisor, retorna automáticamente sin modal.
        /// </summary>
        public static Usuario Solicitar(string motivo, IWin32Window parent = null)
        {
            if (SesionActual.EsSupervisor())
            {
                return SesionActual.UsuarioActivo;
            }

            using (var modal = new AutorizacionSupervisorModal(motivo))
            {
                if (modal.ShowDialog(parent) == DialogResult.OK)
                {
                    return modal.SupervisorAutorizado;
                }
            }
            return null;
        }
    }
}
