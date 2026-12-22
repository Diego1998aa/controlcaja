using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using SistemaPOS.Helpers;
using SistemaPOS.Models;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class UsuariosForm : Form
    {
        private enum FiltroUsuario
        {
            Todos,
            Activos,
            Inactivos,
            Supervisores
        }

        private DataGridView dgvUsuarios;
        private TextBox txtBuscar;
        private Button btnLimpiarBusqueda;
        private Label lblConteo;

        private Button pillTodos;
        private Button pillActivos;
        private Button pillInactivos;
        private Button pillSupervisores;
        private FiltroUsuario filtroActivo = FiltroUsuario.Todos;

        // Panel lateral de detalle
        private Panel pnlDetalle;
        private Panel pnlDetEmpty;
        private Panel pnlDetBody;
        private Panel pnlAvatar;
        private Label lblDetRol;
        private Label lblDetEstado;
        private Label lblDetNombre;
        private Label lblDetUsuario;
        private Label lblDetPin;
        private Label lblDetCredencial;
        private Label lblDetCreado;
        private Label lblDetAcceso;
        private Button btnDetEditar;
        private Button btnDetPassword;
        private Button btnDesactivarReactivar;

        private List<Usuario> _usuariosCache = new List<Usuario>();
        private Usuario _usuarioSeleccionado;

        public UsuariosForm()
        {
            if (!SesionActual.TienePermiso(Permiso.VerUsuarios))
            {
                MessageBox.Show("No tiene permisos para acceder a este módulo", "Acceso Denegado",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.DialogResult = DialogResult.Cancel;
                return;
            }

            InitializeComponent();
            CargarUsuarios();
        }

        private void InitializeComponent()
        {
            this.Text = "Administración de Personal | ZyncPOS";
            this.Size = new Size(1160, 680);
            this.MinimumSize = new Size(940, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = UITheme.DarkBackground;
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.F5) CargarUsuarios(); };
            UITheme.AplicarIcono(this);

            // HEADER BAR
            var header = UITheme.CrearHeaderBar(
                "Administración de Personal",
                "Gestión de usuarios, roles, credenciales y accesos  •  F5 para actualizar");

            // ══════════════════════════════════════════
            // TOOLBAR SUPERIOR
            // ══════════════════════════════════════════
            Panel pnlToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 98,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(16, 10, 16, 8)
            };
            pnlToolbar.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(p, 0, pnlToolbar.Height - 1, pnlToolbar.Width, pnlToolbar.Height - 1);
            };

            // Buscador
            Panel pnlSearch = new Panel
            {
                Location = new Point(16, 12),
                Size = new Size(320, 34),
                BackColor = UITheme.InputBackground
            };
            pnlSearch.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, pnlSearch.Width - 1, pnlSearch.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 7))
                using (Pen p = new Pen(UITheme.BorderLight, 1))
                    e.Graphics.DrawPath(p, path);
            };

            Label lblIconSearch = new Label
            {
                Text = "🔍",
                Font = UITheme.CreateIconGlyphFont("🔍", 10f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(8, 7),
                Size = new Size(22, 20),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };

            txtBuscar = new TextBox
            {
                Location = new Point(34, 8),
                Width = 254,
                Font = new Font("Segoe UI", 9.75f),
                BorderStyle = BorderStyle.None,
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary
            };

            Label lblPlaceholder = new Label
            {
                Text = "Buscar por usuario, nombre o rol...",
                Font = new Font("Segoe UI", 9.25f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(34, 8),
                AutoSize = true,
                BackColor = Color.Transparent,
                Cursor = Cursors.IBeam
            };

            btnLimpiarBusqueda = new Button
            {
                Text = "✕",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                BackColor = UITheme.InputBackground,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(292, 4),
                Size = new Size(24, 26),
                Cursor = Cursors.Hand,
                Visible = false
            };
            btnLimpiarBusqueda.FlatAppearance.BorderSize = 0;
            btnLimpiarBusqueda.Click += (s, e) => { txtBuscar.Text = ""; txtBuscar.Focus(); };

            lblPlaceholder.Click += (s, e) => txtBuscar.Focus();
            lblIconSearch.Click += (s, e) => txtBuscar.Focus();

            Action actualizarPlaceholder = () =>
            {
                bool vacio = string.IsNullOrEmpty(txtBuscar.Text);
                lblPlaceholder.Visible = vacio;
                btnLimpiarBusqueda.Visible = !vacio;
            };

            txtBuscar.TextChanged += (s, e) =>
            {
                actualizarPlaceholder();
                CargarUsuarios();
            };
            txtBuscar.GotFocus += (s, e) => { if (!string.IsNullOrEmpty(txtBuscar.Text)) lblPlaceholder.Visible = false; };
            txtBuscar.LostFocus += (s, e) => actualizarPlaceholder();

            pnlSearch.Controls.Add(lblPlaceholder);
            pnlSearch.Controls.Add(txtBuscar);
            pnlSearch.Controls.Add(lblIconSearch);
            pnlSearch.Controls.Add(btnLimpiarBusqueda);

            // Botones superiores alineados a la derecha
            int rightX = pnlToolbar.Width - 16;

            Button btnNuevo = new Button
            {
                Text = "+ Nuevo Usuario",
                Size = new Size(150, 34),
                Location = new Point(rightX - 150, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            UITheme.StyleButton(btnNuevo, UITheme.PrimaryColor);
            btnNuevo.Click += BtnNuevoUsuario_Click;
            pnlToolbar.Controls.Add(btnNuevo);
            rightX -= 158;

            Button btnActualizar = CrearBotonSecundario("⟳ Refrescar", new Size(110, 34));
            btnActualizar.Location = new Point(rightX - 110, 12);
            btnActualizar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnActualizar.Click += (s, e) => CargarUsuarios();
            pnlToolbar.Controls.Add(btnActualizar);

            // Fila 2: Pills de filtro
            pillTodos = CrearPillFiltro("Todos (0)", FiltroUsuario.Todos, 108);
            pillTodos.Location = new Point(16, 56);

            pillActivos = CrearPillFiltro("Activos (0)", FiltroUsuario.Activos, 114);
            pillActivos.Location = new Point(132, 56);

            pillInactivos = CrearPillFiltro("Inactivos (0)", FiltroUsuario.Inactivos, 122);
            pillInactivos.Location = new Point(254, 56);

            pillSupervisores = CrearPillFiltro("Supervisores (0)", FiltroUsuario.Supervisores, 140);
            pillSupervisores.Location = new Point(384, 56);

            lblConteo = new Label
            {
                Text = "Cargando...",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UITheme.TextMuted,
                AutoSize = false,
                Size = new Size(280, 26),
                Location = new Point(pnlToolbar.Width - 296, 58),
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent
            };

            pnlToolbar.Controls.AddRange(new Control[]
            {
                pnlSearch, pillTodos, pillActivos, pillInactivos, pillSupervisores, lblConteo
            });

            // ══════════════════════════════════════════
            // FOOTER MINIMALISTA
            // ══════════════════════════════════════════
            Panel pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(16, 0, 16, 0)
            };
            pnlFooter.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(p, 0, 0, pnlFooter.Width, 0);
            };

            Label lblTip = new Label
            {
                Text = "Doble clic en un usuario para editar  •  F5 para actualizar",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Left,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.Transparent
            };

            Label lblEmpresa = new Label
            {
                Text = "Desarrollado por Urbanzync SpA",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Right,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.Transparent
            };

            pnlFooter.Controls.Add(lblTip);
            pnlFooter.Controls.Add(lblEmpresa);

            // ══════════════════════════════════════════
            // PANEL LATERAL DERECHO: DETALLE DE USUARIO
            // ══════════════════════════════════════════
            pnlDetalle = ConstruirPanelDetalle();

            // ══════════════════════════════════════════
            // DATAGRIDVIEW DE USUARIOS
            // ══════════════════════════════════════════
            Panel pnlGridWrap = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.DarkBackground,
                Padding = new Padding(14, 12, 14, 12)
            };

            dgvUsuarios = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false
            };
            UITheme.StyleDataGridView(dgvUsuarios);
            dgvUsuarios.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvUsuarios.ColumnHeadersHeight = 42;
            dgvUsuarios.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvUsuarios.RowTemplate.Height = 42;
            dgvUsuarios.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
            dgvUsuarios.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 4, 8, 4);

            ConfigurarColumnasGrid();
            dgvUsuarios.CellPainting += DgvUsuarios_CellPainting;
            dgvUsuarios.DoubleClick += DgvUsuarios_DoubleClick;
            dgvUsuarios.SelectionChanged += (s, e) => ActualizarDetalle();

            pnlGridWrap.Controls.Add(dgvUsuarios);

            this.Controls.Add(pnlGridWrap);
            this.Controls.Add(pnlDetalle);
            this.Controls.Add(pnlFooter);
            this.Controls.Add(pnlToolbar);
            this.Controls.Add(header);

            ActualizarEstilosPills();
            ActualizarDetalle();
        }

        private Button CrearBotonSecundario(string texto, Size size)
        {
            var btn = new Button
            {
                Text = texto,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;

            bool hover = false;
            btn.MouseEnter += (s, e) => { hover = true; btn.Invalidate(); };
            btn.MouseLeave += (s, e) => { hover = false; btn.Invalidate(); };
            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                Color bg = hover ? UITheme.LightPanel : UITheme.InputBackground;
                Rectangle rect = new Rectangle(0, 0, btn.Width - 1, btn.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 7))
                {
                    using (SolidBrush br = new SolidBrush(bg))
                        e.Graphics.FillPath(br, path);
                    using (Pen pen = new Pen(UITheme.BorderLight, 1))
                        e.Graphics.DrawPath(pen, path);
                }
                TextRenderer.DrawText(e.Graphics, btn.Text, btn.Font,
                    new Rectangle(0, 0, btn.Width, btn.Height),
                    btn.Enabled ? UITheme.TextPrimary : UITheme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            return btn;
        }

        private Button CrearPillFiltro(string texto, FiltroUsuario tipo, int width)
        {
            var btn = new Button
            {
                Text = texto,
                Size = new Size(width, 28),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Tag = tipo
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) =>
            {
                filtroActivo = tipo;
                ActualizarEstilosPills();
                CargarUsuarios();
            };
            btn.Paint += PillFiltro_Paint;
            return btn;
        }

        private void PillFiltro_Paint(object sender, PaintEventArgs e)
        {
            var btn = (Button)sender;
            var tipo = (FiltroUsuario)btn.Tag;
            bool activo = (filtroActivo == tipo);

            Color accent;
            switch (tipo)
            {
                case FiltroUsuario.Activos: accent = UITheme.SuccessColor; break;
                case FiltroUsuario.Inactivos: accent = UITheme.SecondaryColor; break;
                case FiltroUsuario.Supervisores: accent = UITheme.WarningColor; break;
                default: accent = UITheme.PrimaryColor; break;
            }

            Color bg = activo
                ? accent
                : ThemeEngine.Pick(Color.FromArgb(241, 245, 249), Color.FromArgb(30, 41, 59));
            Color fg = activo ? Color.White : UITheme.TextSecondary;
            Color border = activo ? accent : UITheme.BorderColor;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Rectangle rect = new Rectangle(0, 0, btn.Width - 1, btn.Height - 1);
            using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 13))
            {
                using (SolidBrush br = new SolidBrush(bg))
                    e.Graphics.FillPath(br, path);
                using (Pen pen = new Pen(border, 1))
                    e.Graphics.DrawPath(pen, path);
            }
            TextRenderer.DrawText(e.Graphics, btn.Text, btn.Font,
                new Rectangle(0, 0, btn.Width, btn.Height),
                fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void ActualizarEstilosPills()
        {
            pillTodos?.Invalidate();
            pillActivos?.Invalidate();
            pillInactivos?.Invalidate();
            pillSupervisores?.Invalidate();
        }

        private Panel ConstruirPanelDetalle()
        {
            Panel panel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 285,
                BackColor = UITheme.PanelBackground,
                Padding = new Padding(16)
            };
            panel.Paint += (s, e) =>
            {
                using (Pen p = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(p, 0, 0, 0, panel.Height);
            };

            pnlDetEmpty = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
            Label lblEmpty = new Label
            {
                Text = "Seleccione un usuario de la tabla para ver su perfil y acciones.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            pnlDetEmpty.Controls.Add(lblEmpty);

            pnlDetBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

            Label lblSeccion = new Label
            {
                Text = "USUARIO SELECCIONADO",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(0, 0),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            pnlAvatar = new Panel
            {
                Location = new Point(0, 24),
                Size = new Size(48, 48),
                BackColor = Color.Transparent
            };
            pnlAvatar.Paint += PnlAvatar_Paint;

            lblDetRol = new Label
            {
                Text = "Vendedor",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = UITheme.PrimaryColor,
                BackColor = UITheme.WithAlpha(UITheme.PrimaryColor, 22),
                Padding = new Padding(6, 2, 6, 2),
                AutoSize = true,
                Location = new Point(58, 26)
            };

            lblDetEstado = new Label
            {
                Text = "Activo",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = UITheme.SuccessColor,
                BackColor = UITheme.WithAlpha(UITheme.SuccessColor, 22),
                Padding = new Padding(6, 2, 6, 2),
                AutoSize = true,
                Location = new Point(58, 50)
            };

            lblDetNombre = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(0, 82),
                Size = new Size(252, 42),
                BackColor = Color.Transparent
            };

            lblDetUsuario = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(0, 126),
                Size = new Size(252, 22),
                BackColor = Color.Transparent
            };

            // Tarjeta de Credenciales y Acceso
            Panel cardInfo = new Panel
            {
                Location = new Point(0, 158),
                Size = new Size(252, 134),
                BackColor = UITheme.InputBackground
            };
            cardInfo.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, cardInfo.Width - 1, cardInfo.Height - 1);
                using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 8))
                using (Pen p = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawPath(p, path);
            };

            Label lblTitAcc = new Label
            {
                Text = "ACCESO Y CREDENCIALES",
                Font = new Font("Segoe UI", 7.25f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(12, 10),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            lblDetPin = new Label
            {
                Text = "PIN Tablet: —",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(12, 32),
                Size = new Size(228, 20),
                BackColor = Color.Transparent
            };

            lblDetCredencial = new Label
            {
                Text = "Credencial: —",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(12, 54),
                Size = new Size(228, 20),
                BackColor = Color.Transparent
            };

            lblDetCreado = new Label
            {
                Text = "Creado: —",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(12, 82),
                Size = new Size(228, 18),
                BackColor = Color.Transparent
            };

            lblDetAcceso = new Label
            {
                Text = "Último acceso: —",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(12, 102),
                Size = new Size(228, 18),
                BackColor = Color.Transparent
            };

            cardInfo.Controls.AddRange(new Control[]
            {
                lblTitAcc, lblDetPin, lblDetCredencial, lblDetCreado, lblDetAcceso
            });

            // Acciones contextuales
            Panel pnlAcciones = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 132,
                BackColor = Color.Transparent
            };

            btnDetEditar = new Button
            {
                Text = "Editar Usuario",
                Location = new Point(0, 0),
                Size = new Size(252, 36)
            };
            UITheme.StyleButton(btnDetEditar, UITheme.PrimaryColor);
            btnDetEditar.Click += BtnEditar_Click;

            btnDetPassword = CrearBotonSecundario("Cambiar Clave", new Size(252, 36));
            btnDetPassword.Location = new Point(0, 44);
            btnDetPassword.Click += BtnCambiarPassword_Click;

            btnDesactivarReactivar = new Button
            {
                Text = "Desactivar",
                Location = new Point(0, 88),
                Size = new Size(252, 36)
            };
            UITheme.StyleButton(btnDesactivarReactivar, UITheme.DangerColor);
            btnDesactivarReactivar.Click += BtnDesactivarReactivar_Click;

            pnlAcciones.Controls.AddRange(new Control[] { btnDetEditar, btnDetPassword, btnDesactivarReactivar });

            pnlDetBody.Controls.AddRange(new Control[]
            {
                lblSeccion, pnlAvatar, lblDetRol, lblDetEstado,
                lblDetNombre, lblDetUsuario, cardInfo, pnlAcciones
            });

            panel.Controls.Add(pnlDetBody);
            panel.Controls.Add(pnlDetEmpty);
            return panel;
        }

        private void PnlAvatar_Paint(object sender, PaintEventArgs e)
        {
            if (_usuarioSeleccionado == null) return;
            var p = (Panel)sender;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            bool esSup = _usuarioSeleccionado.Rol == RolesPermisos.Supervisor;
            Color bg = esSup ? UITheme.WarningColor : UITheme.PrimaryColor;
            using (SolidBrush br = new SolidBrush(bg))
                e.Graphics.FillEllipse(br, 1, 1, p.Width - 3, p.Height - 3);

            string src = !string.IsNullOrWhiteSpace(_usuarioSeleccionado.NombreCompleto)
                ? _usuarioSeleccionado.NombreCompleto.Trim()
                : (_usuarioSeleccionado.NombreUsuario ?? "U");
            string iniciales = src.Length >= 2 ? src.Substring(0, 2).ToUpper() : src.ToUpper();

            using (Font f = new Font("Segoe UI", 13f, FontStyle.Bold))
            {
                TextRenderer.DrawText(e.Graphics, iniciales, f,
                    new Rectangle(0, 0, p.Width, p.Height),
                    Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        private void ConfigurarColumnasGrid()
        {
            dgvUsuarios.Columns.Clear();
            dgvUsuarios.Columns.Add("IdUsuario", "ID");
            dgvUsuarios.Columns.Add("Usuario", "Usuario");
            dgvUsuarios.Columns.Add("NombreCompleto", "Nombre Completo");
            dgvUsuarios.Columns.Add("Rol", "Rol");
            dgvUsuarios.Columns.Add("Pin", "PIN Tablet");
            dgvUsuarios.Columns.Add("Credencial", "Credencial");
            dgvUsuarios.Columns.Add("FechaCreacion", "Creación");
            dgvUsuarios.Columns.Add("UltimoAcceso", "Último Acceso");
            dgvUsuarios.Columns.Add("Estado", "Estado");

            dgvUsuarios.Columns["IdUsuario"].Visible = false;

            dgvUsuarios.Columns["Usuario"].FillWeight = 16;
            dgvUsuarios.Columns["NombreCompleto"].FillWeight = 23;
            dgvUsuarios.Columns["Rol"].FillWeight = 12;
            dgvUsuarios.Columns["Pin"].FillWeight = 9;
            dgvUsuarios.Columns["Credencial"].FillWeight = 11;
            dgvUsuarios.Columns["FechaCreacion"].FillWeight = 10;
            dgvUsuarios.Columns["UltimoAcceso"].FillWeight = 14;
            dgvUsuarios.Columns["Estado"].FillWeight = 10;

            dgvUsuarios.Columns["Usuario"].MinimumWidth = 110;
            dgvUsuarios.Columns["NombreCompleto"].MinimumWidth = 140;
            dgvUsuarios.Columns["Rol"].MinimumWidth = 88;
            dgvUsuarios.Columns["Pin"].MinimumWidth = 70;
            dgvUsuarios.Columns["Credencial"].MinimumWidth = 80;
            dgvUsuarios.Columns["FechaCreacion"].MinimumWidth = 84;
            dgvUsuarios.Columns["UltimoAcceso"].MinimumWidth = 110;
            dgvUsuarios.Columns["Estado"].MinimumWidth = 72;

            dgvUsuarios.Columns["Rol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvUsuarios.Columns["Pin"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvUsuarios.Columns["Credencial"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvUsuarios.Columns["FechaCreacion"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvUsuarios.Columns["UltimoAcceso"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvUsuarios.Columns["Estado"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        private void DgvUsuarios_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string colName = dgvUsuarios.Columns[e.ColumnIndex].Name;
            if (colName != "Rol" && colName != "Estado") return;

            int id = Convert.ToInt32(dgvUsuarios.Rows[e.RowIndex].Cells["IdUsuario"].Value);
            Usuario usr = _usuariosCache.FirstOrDefault(u => u.IdUsuario == id);
            if (usr == null) return;

            bool selected = (e.State & DataGridViewElementStates.Selected) != 0;
            e.PaintBackground(e.CellBounds, true);

            string texto = e.FormattedValue != null ? e.FormattedValue.ToString() : "";
            Color pillBg;
            Color pillFg;

            if (colName == "Rol")
            {
                bool esSup = usr.Rol == RolesPermisos.Supervisor;
                if (esSup)
                {
                    pillBg = selected ? Color.FromArgb(180, 83, 9) : ThemeEngine.Pick(Color.FromArgb(254, 243, 199), Color.FromArgb(120, 53, 15));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(180, 83, 9), Color.FromArgb(253, 230, 138));
                }
                else
                {
                    pillBg = selected ? UITheme.PrimaryDark : ThemeEngine.Pick(Color.FromArgb(224, 231, 255), Color.FromArgb(30, 58, 138));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(67, 56, 202), Color.FromArgb(191, 219, 254));
                }
            }
            else
            {
                if (usr.Activo)
                {
                    pillBg = selected ? Color.FromArgb(4, 120, 87) : ThemeEngine.Pick(Color.FromArgb(220, 252, 231), Color.FromArgb(20, 83, 45));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(21, 128, 61), Color.FromArgb(134, 239, 172));
                }
                else
                {
                    pillBg = selected ? Color.FromArgb(185, 28, 28) : ThemeEngine.Pick(Color.FromArgb(254, 226, 226), Color.FromArgb(127, 29, 29));
                    pillFg = selected ? Color.White : ThemeEngine.Pick(Color.FromArgb(185, 28, 28), Color.FromArgb(254, 202, 202));
                }
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int pillH = 24;
            int pillW = Math.Max(54, Math.Min(e.CellBounds.Width - 10, TextRenderer.MeasureText(texto, e.CellStyle.Font).Width + 16));
            Rectangle pillRect = new Rectangle(
                e.CellBounds.X + (e.CellBounds.Width - pillW) / 2,
                e.CellBounds.Y + (e.CellBounds.Height - pillH) / 2,
                pillW, pillH);

            using (GraphicsPath path = UITheme.CreateRoundedPath(pillRect, 11))
            using (SolidBrush br = new SolidBrush(pillBg))
                e.Graphics.FillPath(br, path);

            using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            {
                TextRenderer.DrawText(e.Graphics, texto, f, e.CellBounds, pillFg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            e.Handled = true;
        }

        private void CargarUsuarios()
        {
            var todos = UsuarioService.ObtenerTodosLosUsuarios();
            _usuariosCache = todos;

            int totalTodos = todos.Count;
            int totalActivos = todos.Count(u => u.Activo);
            int totalInactivos = todos.Count(u => !u.Activo);
            int totalSupervisores = todos.Count(u => u.Rol == RolesPermisos.Supervisor);

            pillTodos.Text = string.Format("Todos ({0})", totalTodos);
            pillActivos.Text = string.Format("Activos ({0})", totalActivos);
            pillInactivos.Text = string.Format("Inactivos ({0})", totalInactivos);
            pillSupervisores.Text = string.Format("Supervisores ({0})", totalSupervisores);
            ActualizarEstilosPills();

            string busqueda = txtBuscar.Text.Trim().ToLower();
            var filtrados = todos.AsEnumerable();

            if (!string.IsNullOrEmpty(busqueda))
            {
                filtrados = filtrados.Where(u =>
                    (u.NombreUsuario ?? "").ToLower().Contains(busqueda) ||
                    (u.NombreCompleto ?? "").ToLower().Contains(busqueda) ||
                    (u.Rol ?? "").ToLower().Contains(busqueda));
            }

            switch (filtroActivo)
            {
                case FiltroUsuario.Activos:
                    filtrados = filtrados.Where(u => u.Activo);
                    break;
                case FiltroUsuario.Inactivos:
                    filtrados = filtrados.Where(u => !u.Activo);
                    break;
                case FiltroUsuario.Supervisores:
                    filtrados = filtrados.Where(u => u.Rol == RolesPermisos.Supervisor);
                    break;
            }

            var lista = filtrados.ToList();
            dgvUsuarios.Rows.Clear();

            foreach (var u in lista)
            {
                string ultimoAcceso = u.UltimoAcceso.HasValue
                    ? u.UltimoAcceso.Value.ToString("dd/MM/yy HH:mm")
                    : "Nunca";

                bool esUsuarioActual = SesionActual.UsuarioActivo != null && u.IdUsuario == SesionActual.UsuarioActivo.IdUsuario;
                string usuarioDisplay = esUsuarioActual ? u.NombreUsuario + " (tú)" : u.NombreUsuario;

                dgvUsuarios.Rows.Add(
                    u.IdUsuario,
                    usuarioDisplay,
                    u.NombreCompleto,
                    u.Rol,
                    string.IsNullOrEmpty(u.Pin) ? "—" : "••••",
                    string.IsNullOrEmpty(u.CodigoCredencial) ? "—" : u.CodigoCredencial,
                    u.FechaCreacion.ToString("dd/MM/yyyy"),
                    ultimoAcceso,
                    u.Activo ? "Activo" : "Inactivo"
                );
            }

            lblConteo.Text = string.Format("Mostrando {0} de {1} usuarios", lista.Count, totalTodos);
            ActualizarDetalle();
        }

        private void BtnNuevoUsuario_Click(object sender, EventArgs e)
        {
            if (!SesionActual.TienePermiso(Permiso.CrearUsuarios))
            {
                MessageBox.Show("No tiene permisos para crear usuarios", "Acceso Denegado",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UsuarioEditForm editForm = new UsuarioEditForm();
            if (editForm.ShowDialog() == DialogResult.OK)
            {
                CargarUsuarios();
                MessageBox.Show("Usuario creado exitosamente.", "Éxito",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnEditar_Click(object sender, EventArgs e)
        {
            if (_usuarioSeleccionado == null)
            {
                MessageBox.Show("Seleccione un usuario.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UsuarioEditForm editForm = new UsuarioEditForm(_usuarioSeleccionado.IdUsuario);
            if (editForm.ShowDialog() == DialogResult.OK)
            {
                CargarUsuarios();
                MessageBox.Show("Usuario actualizado exitosamente.", "Éxito",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnCambiarPassword_Click(object sender, EventArgs e)
        {
            if (_usuarioSeleccionado == null)
            {
                MessageBox.Show("Seleccione un usuario.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int idUsuario = _usuarioSeleccionado.IdUsuario;
            bool esPropioUsuario = SesionActual.UsuarioActivo != null && idUsuario == SesionActual.UsuarioActivo.IdUsuario;

            if (esPropioUsuario && !SesionActual.TienePermiso(Permiso.CambiarPropiaContraseña))
            {
                MessageBox.Show("No tiene permisos para cambiar contraseñas", "Acceso Denegado",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!esPropioUsuario && !SesionActual.TienePermiso(Permiso.CambiarContraseñas))
            {
                MessageBox.Show("No tiene permisos para cambiar contraseñas de otros usuarios", "Acceso Denegado",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string nombreDisplay = !string.IsNullOrWhiteSpace(_usuarioSeleccionado.NombreCompleto)
                ? _usuarioSeleccionado.NombreCompleto
                : _usuarioSeleccionado.NombreUsuario;

            CambiarPasswordForm passwordForm = new CambiarPasswordForm(idUsuario, nombreDisplay);
            if (passwordForm.ShowDialog() == DialogResult.OK)
            {
                MessageBox.Show("Contraseña cambiada exitosamente.", "Éxito",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void DgvUsuarios_DoubleClick(object sender, EventArgs e)
        {
            if (_usuarioSeleccionado != null)
                BtnEditar_Click(sender, e);
        }

        private void ActualizarDetalle()
        {
            if (dgvUsuarios.SelectedRows.Count == 0 || dgvUsuarios.SelectedRows[0].Cells["IdUsuario"].Value == null)
            {
                _usuarioSeleccionado = null;
                pnlDetBody.Visible = false;
                pnlDetEmpty.Visible = true;
                return;
            }

            int idUsuario = Convert.ToInt32(dgvUsuarios.SelectedRows[0].Cells["IdUsuario"].Value);
            _usuarioSeleccionado = _usuariosCache.FirstOrDefault(usr => usr.IdUsuario == idUsuario);

            if (_usuarioSeleccionado == null)
            {
                pnlDetBody.Visible = false;
                pnlDetEmpty.Visible = true;
                return;
            }

            pnlDetEmpty.Visible = false;
            pnlDetBody.Visible = true;

            var u = _usuarioSeleccionado;
            pnlAvatar.Invalidate();

            bool esSup = u.Rol == RolesPermisos.Supervisor;
            lblDetRol.Text = u.Rol ?? "—";
            lblDetRol.ForeColor = esSup ? UITheme.WarningColor : UITheme.PrimaryColor;
            lblDetRol.BackColor = UITheme.WithAlpha(esSup ? UITheme.WarningColor : UITheme.PrimaryColor, 24);

            lblDetEstado.Text = u.Activo ? "Activo" : "Inactivo";
            lblDetEstado.ForeColor = u.Activo ? UITheme.SuccessColor : UITheme.DangerColor;
            lblDetEstado.BackColor = UITheme.WithAlpha(u.Activo ? UITheme.SuccessColor : UITheme.DangerColor, 24);

            lblDetNombre.Text = string.IsNullOrWhiteSpace(u.NombreCompleto) ? u.NombreUsuario : u.NombreCompleto;
            lblDetUsuario.Text = "@" + u.NombreUsuario;
            lblDetPin.Text = "PIN Tablet: " + (string.IsNullOrEmpty(u.Pin) ? "Sin configurar" : "•••• (Configurado)");
            lblDetCredencial.Text = "Credencial: " + (string.IsNullOrEmpty(u.CodigoCredencial) ? "Sin asignar" : u.CodigoCredencial);
            lblDetCreado.Text = "Creado: " + u.FechaCreacion.ToString("dd/MM/yyyy");
            lblDetAcceso.Text = "Último acceso: " + (u.UltimoAcceso.HasValue ? u.UltimoAcceso.Value.ToString("dd/MM/yy HH:mm") : "Nunca");

            bool esUsuarioActual = SesionActual.UsuarioActivo != null && u.IdUsuario == SesionActual.UsuarioActivo.IdUsuario;
            if (u.Activo)
            {
                btnDesactivarReactivar.Text = "Desactivar Usuario";
                btnDesactivarReactivar.BackColor = UITheme.DangerColor;
                btnDesactivarReactivar.Enabled = !esUsuarioActual;
                UITheme.StyleButton(btnDesactivarReactivar, UITheme.DangerColor);
            }
            else
            {
                btnDesactivarReactivar.Text = "Reactivar Usuario";
                btnDesactivarReactivar.BackColor = UITheme.SuccessColor;
                btnDesactivarReactivar.Enabled = true;
                UITheme.StyleButton(btnDesactivarReactivar, UITheme.SuccessColor);
            }
        }

        private void BtnDesactivarReactivar_Click(object sender, EventArgs e)
        {
            if (_usuarioSeleccionado == null)
            {
                MessageBox.Show("Seleccione un usuario.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int idUsuario = _usuarioSeleccionado.IdUsuario;
            bool activo = _usuarioSeleccionado.Activo;

            if (activo)
            {
                if (SesionActual.UsuarioActivo != null && idUsuario == SesionActual.UsuarioActivo.IdUsuario)
                {
                    MessageBox.Show("No puede desactivar su propio usuario.", "Operación no permitida",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult result = MessageBox.Show(
                    string.Format("¿Desactivar al usuario '{0}'? No podrá iniciar sesión.", _usuarioSeleccionado.NombreUsuario),
                    "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result != DialogResult.Yes) return;
                try
                {
                    if (UsuarioService.EliminarUsuario(idUsuario))
                    {
                        CargarUsuarios();
                        MessageBox.Show("Usuario desactivado correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                        MessageBox.Show("Error al desactivar.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                try
                {
                    UsuarioService.ActualizarUsuario(idUsuario, _usuarioSeleccionado.NombreCompleto, _usuarioSeleccionado.Rol, true);
                    CargarUsuarios();
                    MessageBox.Show("Usuario reactivado correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    // Formulario para crear/editar usuarios
    public partial class UsuarioEditForm : Form
    {
        private const int MinLongitudUsuario = 3;
        private const int MaxLongitudUsuario = 50;
        private const int MinLongitudPassword = 6;

        private int? idUsuario;
        private TextBox txtUsuario, txtNombreCompleto, txtPassword, txtConfirmarPassword, txtPinTablet, txtCodigoCredencial;
        private ComboBox cboRol;
        private CheckBox chkActivo;
        private Label lblFechaCreacion, lblUltimoAcceso;

        public UsuarioEditForm(int? idUsuario = null)
        {
            this.idUsuario = idUsuario;
            InitializeComponent();

            if (idUsuario.HasValue)
            {
                CargarUsuario();
            }
        }

        private void InitializeComponent()
        {
            this.Text = idUsuario.HasValue ? "Editar Usuario" : "Nuevo Usuario";
            this.Size = new Size(560, idUsuario.HasValue ? 650 : 620);
            this.MinimumSize = new Size(540, 560);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            UITheme.ApplyTheme(this);

            // HEADER BAR
            var header = UITheme.CrearHeaderBar(
                idUsuario.HasValue ? "Editar Usuario" : "Nuevo Usuario",
                idUsuario.HasValue ? "Modificar información del usuario" : "Crear nuevo usuario del sistema"
            );

            // Panel con scroll (Dock.Fill)
            Panel panelContenido = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.DarkBackground,
                Padding = new Padding(24, 14, 24, 14),
                AutoScroll = true
            };

            int y = 12;
            int fullW = 480;

            // SECCIÓN: DATOS DE CUENTA
            Label lblSeccionCuenta = new Label
            {
                Text = "— DATOS DE CUENTA",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(24, y),
                AutoSize = true
            };
            panelContenido.Controls.Add(lblSeccionCuenta);
            y += 28;

            panelContenido.Controls.Add(CrearLabel("Usuario (inicio de sesión):", 24, y));
            txtUsuario = CrearTextBox(24, y + 22, fullW);
            txtUsuario.Enabled = true;
            txtUsuario.MaxLength = MaxLongitudUsuario;
            panelContenido.Controls.Add(txtUsuario);
            y += 58;

            if (!idUsuario.HasValue)
            {
                panelContenido.Controls.Add(CrearLabel(string.Format("Contraseña (mínimo {0} caracteres):", MinLongitudPassword), 24, y));
                txtPassword = CrearTextBox(24, y + 22, fullW);
                txtPassword.UseSystemPasswordChar = true;
                panelContenido.Controls.Add(txtPassword);
                y += 58;

                panelContenido.Controls.Add(CrearLabel("Confirmar contraseña:", 24, y));
                txtConfirmarPassword = CrearTextBox(24, y + 22, fullW);
                txtConfirmarPassword.UseSystemPasswordChar = true;
                panelContenido.Controls.Add(txtConfirmarPassword);
                y += 58;
            }

            y += 8;

            // SECCIÓN: DATOS PERSONALES
            Label lblSeccionPersonal = new Label
            {
                Text = "— DATOS PERSONALES Y ROL",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(24, y),
                AutoSize = true
            };
            panelContenido.Controls.Add(lblSeccionPersonal);
            y += 28;

            panelContenido.Controls.Add(CrearLabel("Nombre completo:", 24, y));
            txtNombreCompleto = CrearTextBox(24, y + 22, fullW);
            panelContenido.Controls.Add(txtNombreCompleto);
            y += 58;

            panelContenido.Controls.Add(CrearLabel("Rol:", 24, y));
            cboRol = new ComboBox
            {
                Font = UITheme.FontRegular,
                Location = new Point(24, y + 22),
                Size = new Size(fullW, 28),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            UITheme.StyleComboBox(cboRol);
            cboRol.Items.AddRange(RolesPermisos.ObtenerRolesDisponibles().ToArray());
            cboRol.SelectedIndex = 0;
            panelContenido.Controls.Add(cboRol);
            y += 58;

            panelContenido.Controls.Add(CrearLabel("PIN Tablet (4 dígitos, opcional):", 24, y));
            txtPinTablet = CrearTextBox(24, y + 22, 225);
            txtPinTablet.MaxLength = 8;
            txtPinTablet.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
            panelContenido.Controls.Add(txtPinTablet);

            panelContenido.Controls.Add(CrearLabel("Credencial Barra (opcional):", 274, y));
            txtCodigoCredencial = CrearTextBox(274, y + 22, 230);
            txtCodigoCredencial.MaxLength = 40;
            panelContenido.Controls.Add(txtCodigoCredencial);
            y += 64;

            if (idUsuario.HasValue)
            {
                chkActivo = new CheckBox
                {
                    Text = "Usuario activo",
                    Font = UITheme.FontRegular,
                    ForeColor = UITheme.TextPrimary,
                    Location = new Point(24, y),
                    AutoSize = true,
                    Checked = true
                };
                panelContenido.Controls.Add(chkActivo);
                y += 34;

                lblFechaCreacion = new Label
                {
                    Font = UITheme.FontSmall,
                    ForeColor = UITheme.TextMuted,
                    Location = new Point(24, y),
                    AutoSize = true
                };
                panelContenido.Controls.Add(lblFechaCreacion);
                y += 22;

                lblUltimoAcceso = new Label
                {
                    Font = UITheme.FontSmall,
                    ForeColor = UITheme.TextMuted,
                    Location = new Point(24, y),
                    AutoSize = true
                };
                panelContenido.Controls.Add(lblUltimoAcceso);
                y += 32;

                RoundedButton btnCambiarPass = new RoundedButton
                {
                    Text = "CAMBIAR CLAVE",
                    Location = new Point(24, y),
                    Size = new Size(220, 36),
                    BackColor = UITheme.InfoColor
                };
                btnCambiarPass.Click += BtnCambiarPasswordEnEditor_Click;
                panelContenido.Controls.Add(btnCambiarPass);
                y += 46;
            }

            panelContenido.Controls.Add(new Panel { Location = new Point(0, y), Size = new Size(10, 10) });

            Panel pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 64,
                BackColor = UITheme.PanelBackground
            };
            pnlFooter.Paint += (s, e) =>
            {
                using (var pen = new Pen(UITheme.BorderColor, 1))
                    e.Graphics.DrawLine(pen, 0, 0, pnlFooter.Width, 0);
            };

            RoundedButton btnGuardar = new RoundedButton
            {
                Text = "✔ GUARDAR",
                Location = new Point(260, 11),
                Size = new Size(132, 42),
                BackColor = UITheme.SuccessColor
            };
            btnGuardar.Click += BtnGuardar_Click;
            pnlFooter.Controls.Add(btnGuardar);

            RoundedButton btnCancelar = new RoundedButton
            {
                Text = "✕ CANCELAR",
                Location = new Point(402, 11),
                Size = new Size(132, 42),
                BackColor = UITheme.ErrorColor
            };
            btnCancelar.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            pnlFooter.Controls.Add(btnCancelar);

            this.Controls.Add(panelContenido);
            this.Controls.Add(pnlFooter);
            this.Controls.Add(header);

            this.AcceptButton = btnGuardar;
            this.CancelButton = btnCancelar;
        }

        private Label CrearLabel(string texto, int x, int y)
        {
            return new Label
            {
                Text = texto,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(x, y),
                AutoSize = true
            };
        }

        private TextBox CrearTextBox(int x, int y, int width)
        {
            var txt = new TextBox
            {
                Font = new Font("Segoe UI", 11),
                Location = new Point(x, y),
                Size = new Size(width, 28)
            };
            UITheme.StyleTextBox(txt);
            return txt;
        }

        private void CargarUsuario()
        {
            var usuarios = UsuarioService.ObtenerTodosLosUsuarios();
            var usuario = usuarios.Find(u => u.IdUsuario == idUsuario.Value);

            if (usuario != null)
            {
                txtUsuario.Text = usuario.NombreUsuario;
                txtNombreCompleto.Text = usuario.NombreCompleto;
                var idx = cboRol.Items.IndexOf(usuario.Rol);
                cboRol.SelectedIndex = idx >= 0 ? idx : 0;
                if (txtPinTablet != null) txtPinTablet.Text = usuario.Pin ?? "";
                if (txtCodigoCredencial != null) txtCodigoCredencial.Text = usuario.CodigoCredencial ?? "";
                if (chkActivo != null)
                    chkActivo.Checked = usuario.Activo;
                if (lblFechaCreacion != null)
                    lblFechaCreacion.Text = "Creado: " + usuario.FechaCreacion.ToString("dd/MM/yyyy HH:mm");
                if (lblUltimoAcceso != null)
                    lblUltimoAcceso.Text = "Último acceso: " + (usuario.UltimoAcceso.HasValue ? usuario.UltimoAcceso.Value.ToString("dd/MM/yyyy HH:mm") : "Nunca");
            }
        }

        private void BtnCambiarPasswordEnEditor_Click(object sender, EventArgs e)
        {
            if (!idUsuario.HasValue) return;
            bool esPropio = SesionActual.UsuarioActivo != null && SesionActual.UsuarioActivo.IdUsuario == idUsuario.Value;
            if (esPropio && !SesionActual.TienePermiso(Permiso.CambiarPropiaContraseña))
            {
                MessageBox.Show("No tiene permisos para cambiar su contraseña.", "Acceso denegado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!esPropio && !SesionActual.TienePermiso(Permiso.CambiarContraseñas))
            {
                MessageBox.Show("No tiene permisos para cambiar contraseñas de otros usuarios.", "Acceso denegado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string nombreDisplay = txtNombreCompleto.Text.Trim();
            if (string.IsNullOrEmpty(nombreDisplay)) nombreDisplay = txtUsuario.Text;
            var frm = new CambiarPasswordForm(idUsuario.Value, nombreDisplay);
            if (frm.ShowDialog() == DialogResult.OK)
                MessageBox.Show("Contraseña actualizada correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            string usuario = txtUsuario.Text.Trim();
            string nombreCompleto = txtNombreCompleto.Text.Trim();

            if (string.IsNullOrWhiteSpace(usuario))
            {
                MessageBox.Show("El nombre de usuario es obligatorio.", "Campo requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUsuario.Focus();
                return;
            }
            if (usuario.Length < MinLongitudUsuario)
            {
                MessageBox.Show(string.Format("El usuario debe tener al menos {0} caracteres.", MinLongitudUsuario), "Datos inválidos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUsuario.Focus();
                return;
            }
            if (usuario.Contains(" "))
            {
                MessageBox.Show("El nombre de usuario no puede contener espacios.", "Datos inválidos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUsuario.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(nombreCompleto))
            {
                MessageBox.Show("El nombre completo es obligatorio.", "Campo requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtNombreCompleto.Focus();
                return;
            }

            if (!idUsuario.HasValue)
            {
                if (string.IsNullOrWhiteSpace(txtPassword.Text))
                {
                    MessageBox.Show("La contraseña es obligatoria.", "Campo requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPassword.Focus();
                    return;
                }
                if (txtPassword.Text.Length < MinLongitudPassword)
                {
                    MessageBox.Show(string.Format("La contraseña debe tener al menos {0} caracteres.", MinLongitudPassword), "Datos inválidos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPassword.Focus();
                    return;
                }
                if (txtPassword.Text != txtConfirmarPassword.Text)
                {
                    MessageBox.Show("Las contraseñas no coinciden.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtConfirmarPassword.Focus();
                    return;
                }

                try
                {
                    bool exito = UsuarioService.CrearUsuario(usuario, txtPassword.Text, nombreCompleto, cboRol.SelectedItem.ToString());
                    if (exito)
                    {
                        var creado = UsuarioService.ObtenerTodosLosUsuarios().Find(u => u.NombreUsuario == usuario);
                        if (creado != null)
                        {
                            UsuarioService.ActualizarCredencialesTablet(creado.IdUsuario, txtPinTablet.Text, txtCodigoCredencial.Text);
                        }
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("No se pudo crear el usuario. El nombre de usuario podría estar en uso.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            try
            {
                bool exito = UsuarioService.ActualizarUsuario(idUsuario.Value, nombreCompleto, cboRol.SelectedItem.ToString(), chkActivo.Checked, usuario);
                if (exito)
                {
                    UsuarioService.ActualizarCredencialesTablet(idUsuario.Value, txtPinTablet.Text, txtCodigoCredencial.Text);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("No se pudo actualizar el usuario.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    // Formulario para cambiar contraseña
    public partial class CambiarPasswordForm : Form
    {
        private int idUsuario;
        private TextBox txtNuevaPassword, txtConfirmarPassword;

        public CambiarPasswordForm(int idUsuario, string nombreUsuario)
        {
            this.idUsuario = idUsuario;
            InitializeComponent(nombreUsuario);
        }

        private void InitializeComponent(string nombreUsuario)
        {
            this.Text = "Cambiar Contraseña";
            this.Size = new Size(500, 380);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            UITheme.ApplyTheme(this);

            // HEADER BAR
            var header = UITheme.CrearHeaderBar("Cambiar Contraseña", nombreUsuario);
            this.Controls.Add(header);

            RoundedPanel panel = new RoundedPanel
            {
                Location = new Point(30, 100),
                Size = new Size(420, 200),
                BackColor = UITheme.PanelBackground,
                Radius = 12
            };

            int y = 20;

            Label lblNueva = new Label
            {
                Text = "NUEVA CONTRASEÑA",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, y),
                AutoSize = true
            };
            panel.Controls.Add(lblNueva);

            txtNuevaPassword = new TextBox
            {
                Font = new Font("Segoe UI", 11),
                Location = new Point(20, y + 22),
                Size = new Size(380, 28),
                UseSystemPasswordChar = true
            };
            UITheme.StyleTextBox(txtNuevaPassword);
            panel.Controls.Add(txtNuevaPassword);
            y += 70;

            Label lblConfirmar = new Label
            {
                Text = "CONFIRMAR CONTRASEÑA",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, y),
                AutoSize = true
            };
            panel.Controls.Add(lblConfirmar);

            txtConfirmarPassword = new TextBox
            {
                Font = new Font("Segoe UI", 11),
                Location = new Point(20, y + 22),
                Size = new Size(380, 28),
                UseSystemPasswordChar = true
            };
            UITheme.StyleTextBox(txtConfirmarPassword);
            panel.Controls.Add(txtConfirmarPassword);

            this.Controls.Add(panel);

            // Botones
            RoundedButton btnGuardar = new RoundedButton
            {
                Text = "✔ CAMBIAR",
                Location = new Point(100, 320),
                Size = new Size(140, 42),
                BackColor = UITheme.SuccessColor
            };
            btnGuardar.Click += BtnGuardar_Click;
            this.Controls.Add(btnGuardar);

            RoundedButton btnCancelar = new RoundedButton
            {
                Text = "✕ CANCELAR",
                Location = new Point(255, 320),
                Size = new Size(130, 42),
                BackColor = UITheme.ErrorColor
            };
            btnCancelar.Click += (s, e) => this.DialogResult = DialogResult.Cancel;
            this.Controls.Add(btnCancelar);

            this.AcceptButton = btnGuardar;
            this.CancelButton = btnCancelar;
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNuevaPassword.Text))
            {
                MessageBox.Show("Ingrese la nueva contraseña.", "Campo Requerido",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (txtNuevaPassword.Text != txtConfirmarPassword.Text)
            {
                MessageBox.Show("Las contraseñas no coinciden.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (UsuarioService.ResetearContraseña(idUsuario, txtNuevaPassword.Text))
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                MessageBox.Show("Error al cambiar la contraseña.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
