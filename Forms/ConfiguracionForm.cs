using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO.Ports;
using System.Linq;
using System.Windows.Forms;
using SistemaPOS.Data;
using SistemaPOS.Helpers;
using SistemaPOS.Services;

namespace SistemaPOS.Forms
{
    public partial class ConfiguracionForm : Form
    {
        // Campos Negocio
        private TextBox txtNombreEmpresa;
        private TextBox txtRUT;
        private TextBox txtDireccion;
        private TextBox txtTelefono;
        private TextBox txtGiro;
        private Label lblTelefono;

        // Campos Impresora y Gaveta
        private ComboBox cboImpresora;
        private CheckBox chkImpresionDirecta;
        private ComboBox cboAnchoTicket;
        private TextBox txtPieDePagina;
        private CheckBox chkGavetaAutoAbrir;
        private ComboBox cboGavetaPin;
        private RoundedButton btnProbarGaveta;
        private RoundedButton btnTestImpresora;

        // Campos Transbank POS
        private CheckBox chkTransbankHabilitado;
        private ComboBox cboTransbankPuerto;
        private ComboBox cboTransbankBaud;
        private Label lblTBBaud;
        private CheckBox chkTransbankDemo;
        private RoundedButton btnDetectarPuertos;
        private RoundedButton btnProbarPos;

        // Campos Backup
        private Label lblUltimoBackup;
        private TextBox txtCarpetaBackup;
        private RoundedButton btnBackupAhora;
        private RoundedButton btnAbrirCarpetaBackup;

        // Campos Operación y Escalabilidad
        private TextBox txtSucursalNombre;
        private TextBox txtCajaNombre;
        private NumericUpDown numIVA;
        private CheckBox chkPermitirStockNegativo;
        private NumericUpDown numPuertoTablets;
        private TextBox txtTabletsPin;
        private NumericUpDown numInactividadTablets;
        private NumericUpDown numDiasVencUrgente;
        private NumericUpDown numDiasVencPreventivo;
        private TextBox txtBalanzaPrefijos;
        private ComboBox cboBalanzaModo;
        private CheckBox chkArqueoCiego;
        private CheckBox chkAuthEliminarItem;
        private CheckBox chkAuthDescuentoManual;
        private CheckBox chkAuthAnularPedido;
        private CheckBox chkModoControlInterno;

        // Estructura de pestañas / categorías laterales
        private Panel pnlSidebar;
        private Panel pnlContentContainer;
        private readonly List<NavCategoryItem> navItems = new List<NavCategoryItem>();
        private readonly Dictionary<string, Panel> tabPanels = new Dictionary<string, Panel>();
        private string activeTabKey = "negocio";

        private class NavCategoryItem
        {
            public string Key;
            public Panel ItemPanel;
            public Label Indicator;
            public Label LblIcon;
            public Label LblTitle;
            public Label LblSubtitle;
        }

        public ConfiguracionForm()
        {
            InitializeComponent();
            CargarDatos();
        }

        private void InitializeComponent()
        {
            this.Text = "Configuración de ZyncPOS";
            this.Size = new Size(980, 580);
            this.MinimumSize = new Size(860, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;

            UITheme.ApplyTheme(this);

            // 1. HEADER BAR SUPERIOR MODERNO (DOCK TOP)
            var header = UITheme.CrearHeaderBar("Configuración del Sistema", "Personalización del negocio, periféricos, pasarela de pago y copias de seguridad", 65);
            header.Dock = DockStyle.Top;

            // 2. FOOTER INFERIOR CON ACCIONES (DOCK BOTTOM)
            Panel pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 65,
                BackColor = Color.FromArgb(20, 24, 33)
            };
            pnlFooter.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(45, 55, 72), 1))
                {
                    e.Graphics.DrawLine(pen, 0, 0, pnlFooter.Width, 0);
                }
            };

            Label lblFooterTip = new Label
            {
                Text = "💡 Los cambios guardados se aplican de inmediato en todas las ventas y boletas.",
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(20, 22),
                AutoSize = true,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            pnlFooter.Controls.Add(lblFooterTip);

            RoundedButton btnCancelar = new RoundedButton
            {
                Text = "✕ CANCELAR",
                Size = new Size(135, 42),
                ButtonColor = Color.FromArgb(64, 75, 92),
                HoverColor = Color.FromArgb(78, 92, 112),
                PressColor = Color.FromArgb(50, 60, 75),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Radius = 8,
                DialogResult = DialogResult.Cancel,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            btnCancelar.Click += (s, e) => this.Close();
            pnlFooter.Controls.Add(btnCancelar);

            RoundedButton btnGuardar = new RoundedButton
            {
                Text = "✔ GUARDAR CONFIGURACIÓN",
                Size = new Size(225, 42),
                ButtonColor = UITheme.SuccessColor,
                HoverColor = UITheme.LightenColor(UITheme.SuccessColor, 15),
                PressColor = UITheme.DarkenColor(UITheme.SuccessColor, 15),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Radius = 8,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            btnGuardar.Click += BtnGuardar_Click;
            pnlFooter.Controls.Add(btnGuardar);

            pnlFooter.Resize += (s, e) =>
            {
                btnGuardar.Location = new Point(pnlFooter.ClientSize.Width - btnGuardar.Width - 20, 12);
                btnCancelar.Location = new Point(btnGuardar.Location.X - btnCancelar.Width - 15, 12);
            };

            // 3. SIDEBAR DE CATEGORÍAS (DOCK LEFT)
            pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 240,
                BackColor = Color.FromArgb(20, 24, 33),
                AutoScroll = true
            };
            pnlSidebar.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(45, 55, 72), 1))
                {
                    e.Graphics.DrawLine(pen, pnlSidebar.Width - 1, 0, pnlSidebar.Width - 1, pnlSidebar.Height);
                }
            };

            // 4. CONTENEDOR DE PESTAÑAS (DOCK FILL)
            pnlContentContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.DarkBackground
            };

            // Agregar a la forma respetando el orden de acoplamiento de WinForms
            this.Controls.Add(pnlContentContainer);
            this.Controls.Add(pnlSidebar);
            this.Controls.Add(pnlFooter);
            this.Controls.Add(header);

            this.AcceptButton = btnGuardar;
            this.CancelButton = btnCancelar;

            // Construir las pestañas y las opciones del menú lateral
            ConstruirTabNegocio();
            ConstruirTabImpresora();
            ConstruirTabTransbank();
            ConstruirTabRespaldos();
            ConstruirTabOperacion();

            // Agregar items al sidebar
            AgregarItemSidebar("negocio", "🏢", "Datos del Negocio", "RUT, razón social y datos fiscales", 10);
            AgregarItemSidebar("impresora", "🖨️", "Impresora y Gaveta", "Tickets térmicos y apertura RJ11", 75);
            AgregarItemSidebar("transbank", "💳", "Transbank POS", "Terminal de tarjeta y puerto COM", 140);
            AgregarItemSidebar("respaldos", "💾", "Respaldos y BD", "Copias de seguridad SQLite", 205);
            AgregarItemSidebar("operacion", "⚙️", "Operación y Red", "Sucursal, IVA, stock y tablets", 270);

            // Activar la primera pestaña
            SeleccionarTab("negocio");

            // Forzar actualización inicial de posiciones de botones en el footer
            pnlFooter.PerformLayout();
            btnGuardar.Location = new Point(pnlFooter.ClientSize.Width - btnGuardar.Width - 20, 12);
            btnCancelar.Location = new Point(btnGuardar.Location.X - btnCancelar.Width - 15, 12);
        }

        // ==========================================
        // SIDEBAR Y NAVEGACIÓN
        // ==========================================
        private void AgregarItemSidebar(string key, string icono, string titulo, string subtitulo, int y)
        {
            Panel itemPnl = new Panel
            {
                Location = new Point(0, y),
                Size = new Size(240, 60),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };

            // Indicador de selección lateral (barra de acento)
            Label ind = new Label
            {
                Location = new Point(0, 0),
                Size = new Size(4, 60),
                BackColor = Color.Transparent
            };
            itemPnl.Controls.Add(ind);

            // Ícono aislado con tipografía adecuada
            Label lblIco = new Label
            {
                Text = icono,
                Font = UITheme.CreateIconGlyphFont(icono, 13f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(14, 16),
                Size = new Size(28, 28),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            itemPnl.Controls.Add(lblIco);

            // Título
            Label lblTit = new Label
            {
                Text = titulo,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(48, 12),
                Size = new Size(185, 18),
                BackColor = Color.Transparent
            };
            itemPnl.Controls.Add(lblTit);

            // Subtítulo
            Label lblSub = new Label
            {
                Text = subtitulo,
                Font = new Font("Segoe UI", 7.8f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(48, 31),
                Size = new Size(185, 16),
                BackColor = Color.Transparent
            };
            itemPnl.Controls.Add(lblSub);

            NavCategoryItem navItem = new NavCategoryItem
            {
                Key = key,
                ItemPanel = itemPnl,
                Indicator = ind,
                LblIcon = lblIco,
                LblTitle = lblTit,
                LblSubtitle = lblSub
            };
            navItems.Add(navItem);

            Action clickAction = () => SeleccionarTab(key);
            itemPnl.Click += (s, e) => clickAction();
            lblIco.Click += (s, e) => clickAction();
            lblTit.Click += (s, e) => clickAction();
            lblSub.Click += (s, e) => clickAction();

            Action<bool> setHover = (hover) =>
            {
                if (activeTabKey != key)
                {
                    itemPnl.BackColor = hover ? Color.FromArgb(32, 38, 52) : Color.Transparent;
                }
            };
            itemPnl.MouseEnter += (s, e) => setHover(true);
            lblIco.MouseEnter += (s, e) => setHover(true);
            lblTit.MouseEnter += (s, e) => setHover(true);
            lblSub.MouseEnter += (s, e) => setHover(true);

            itemPnl.MouseLeave += (s, e) => setHover(false);
            lblIco.MouseLeave += (s, e) => setHover(false);
            lblTit.MouseLeave += (s, e) => setHover(false);
            lblSub.MouseLeave += (s, e) => setHover(false);

            pnlSidebar.Controls.Add(itemPnl);
        }

        private void SeleccionarTab(string key)
        {
            activeTabKey = key;

            foreach (var item in navItems)
            {
                bool isActive = (item.Key == key);
                item.Indicator.BackColor = isActive ? UITheme.AccentColor : Color.Transparent;
                item.ItemPanel.BackColor = isActive ? Color.FromArgb(35, 45, 62) : Color.Transparent;
                item.LblTitle.ForeColor = isActive ? UITheme.AccentColor : UITheme.TextPrimary;
                item.LblIcon.ForeColor = isActive ? UITheme.AccentColor : UITheme.TextSecondary;
            }

            foreach (var kvp in tabPanels)
            {
                kvp.Value.Visible = (kvp.Key == key);
            }
        }

        // ==========================================
        // PESTAÑA 1: DATOS DEL NEGOCIO
        // ==========================================
        private void ConstruirTabNegocio()
        {
            Panel pnl = CrearPanelContenidoBase();

            CrearTituloSeccion(pnl, "🏢", "Datos de la Empresa y Facturación", 
                "Información fiscal y comercial que aparecerá en el encabezado de boletas, facturas y comprobantes.");

            RoundedPanel card = new RoundedPanel
            {
                Location = new Point(15, 75),
                Size = new Size(pnl.ClientSize.Width - 30, 310),
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            txtNombreEmpresa = CrearCampoEnPanel(card, "Razón Social / Nombre de Fantasía:", "Ej: Minimarket El Roble SpA", 18, 20, card.ClientSize.Width - 40);
            txtNombreEmpresa.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            int colW = Math.Max(150, (card.ClientSize.Width - 55) / 2);
            txtRUT = CrearCampoEnPanel(card, "RUT / Identificación Tributaria:", "Ej: 76.123.456-7", 88, 20, colW);

            lblTelefono = new Label
            {
                Text = "Teléfono de Contacto:",
                Location = new Point(20 + colW + 15, 88),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary
            };
            card.Controls.Add(lblTelefono);

            txtTelefono = new TextBox
            {
                Location = new Point(20 + colW + 15, 108),
                Size = new Size(colW, 28),
                Font = new Font("Segoe UI", 9.8f)
            };
            UITheme.StyleTextBox(txtTelefono);
            card.Controls.Add(txtTelefono);

            txtGiro = CrearCampoEnPanel(card, "Giro Comercial:", "Ej: Venta al por menor de alimentos y abarrotes", 158, 20, card.ClientSize.Width - 40);
            txtGiro.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            txtDireccion = CrearCampoEnPanel(card, "Dirección del Local / Sucursal:", "Ej: Av. Las Condes #1234, Local 5, Santiago", 228, 20, card.ClientSize.Width - 40);
            txtDireccion.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            card.Resize += (s, e) =>
            {
                int available = card.ClientSize.Width - 55;
                int cw = Math.Max(150, available / 2);
                txtRUT.Width = cw;
                lblTelefono.Location = new Point(20 + cw + 15, 88);
                txtTelefono.Location = new Point(20 + cw + 15, 108);
                txtTelefono.Width = cw;
            };

            pnl.Controls.Add(card);

            RoundedPanel infoCard = new RoundedPanel
            {
                Location = new Point(15, 400),
                Size = new Size(pnl.ClientSize.Width - 30, 75),
                BackColor = Color.FromArgb(30, 42, 60),
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblInfoIcon = new Label
            {
                Text = "ℹ️",
                Font = UITheme.CreateIconGlyphFont("ℹ️", 14f),
                ForeColor = UITheme.AccentColor,
                Location = new Point(15, 18),
                Size = new Size(30, 30),
                BackColor = Color.Transparent
            };
            infoCard.Controls.Add(lblInfoIcon);

            Label lblInfoText = new Label
            {
                Text = "Estos datos se sincronizan con las boletas térmicas de 58mm y 80mm, arqueos de caja y los módulos de vendedores en tablet.",
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = Color.FromArgb(200, 215, 235),
                Location = new Point(50, 16),
                Size = new Size(infoCard.ClientSize.Width - 65, 42),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            infoCard.Controls.Add(lblInfoText);

            pnl.Controls.Add(infoCard);

            tabPanels["negocio"] = pnl;
            pnlContentContainer.Controls.Add(pnl);
        }

        // ==========================================
        // PESTAÑA 2: IMPRESORA Y GAVETA
        // ==========================================
        private void ConstruirTabImpresora()
        {
            Panel pnl = CrearPanelContenidoBase();

            CrearTituloSeccion(pnl, "🖨️", "Impresora Térmica de Boletas y Gaveta", 
                "Configure la salida física de tickets, corte de papel y la apertura electrónica de la gaveta de dinero.");

            RoundedPanel cardImp = new RoundedPanel
            {
                Location = new Point(15, 75),
                Size = new Size(pnl.ClientSize.Width - 30, 225),
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblImp = new Label
            {
                Text = "Impresora de Boletas / Tickets:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 15),
                AutoSize = true
            };
            cardImp.Controls.Add(lblImp);

            btnTestImpresora = new RoundedButton
            {
                Text = "🖨️ Probar Ticket",
                Location = new Point(cardImp.ClientSize.Width - 185, 33),
                Size = new Size(165, 34),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.PrimaryLight,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Radius = 6,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnTestImpresora.Click += BtnTest_Click;
            cardImp.Controls.Add(btnTestImpresora);

            cboImpresora = new ComboBox
            {
                Location = new Point(20, 36),
                Size = new Size(cardImp.ClientSize.Width - 215, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            UITheme.StyleComboBox(cboImpresora);
            cardImp.Controls.Add(cboImpresora);

            Label lblAncho = new Label
            {
                Text = "Ancho del Papel Térmico:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 75),
                AutoSize = true
            };
            cardImp.Controls.Add(lblAncho);

            cboAnchoTicket = new ComboBox
            {
                Location = new Point(20, 96),
                Size = new Size(220, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            cboAnchoTicket.Items.Add("58 mm (Estándar POS)");
            cboAnchoTicket.Items.Add("80 mm (Grande / Restaurante)");
            UITheme.StyleComboBox(cboAnchoTicket);
            cboAnchoTicket.SelectedIndex = 0;
            cardImp.Controls.Add(cboAnchoTicket);

            Label lblPie = new Label
            {
                Text = "Mensaje en Pie de Ticket (ej: '¡Gracias por su preferencia!'):",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(260, 75),
                AutoSize = true
            };
            cardImp.Controls.Add(lblPie);

            txtPieDePagina = new TextBox
            {
                Location = new Point(260, 96),
                Size = new Size(cardImp.ClientSize.Width - 280, 26),
                Font = new Font("Segoe UI", 9.5f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            UITheme.StyleTextBox(txtPieDePagina);
            cardImp.Controls.Add(txtPieDePagina);

            chkImpresionDirecta = new CheckBox
            {
                Text = "⚡ Impresión rápida silenciosa (imprimir al instante sin abrir diálogo de Windows)",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = Color.FromArgb(52, 211, 153),
                Location = new Point(20, 145),
                Size = new Size(cardImp.ClientSize.Width - 40, 24),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cardImp.Controls.Add(chkImpresionDirecta);

            Label lblDirectaHint = new Label
            {
                Text = "Agiliza la atención en caja enviando el ticket directamente al driver de la impresora térmica seleccionada.",
                Font = new Font("Segoe UI", 8f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(40, 172),
                Size = new Size(cardImp.ClientSize.Width - 60, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cardImp.Controls.Add(lblDirectaHint);

            pnl.Controls.Add(cardImp);

            // Tarjeta 2: Gaveta de Dinero RJ11
            RoundedPanel cardGaveta = new RoundedPanel
            {
                Location = new Point(15, 312),
                Size = new Size(pnl.ClientSize.Width - 30, 170),
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblGavetaTit = new Label
            {
                Text = "GAVETA DE DINERO ELECTRÓNICA (CONEXIÓN RJ11 A LA IMPRESORA)",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 14),
                AutoSize = true
            };
            cardGaveta.Controls.Add(lblGavetaTit);

            chkGavetaAutoAbrir = new CheckBox
            {
                Text = "Abrir gaveta automáticamente al registrar ventas en Efectivo o Mixtas",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = Color.FromArgb(96, 165, 250),
                Location = new Point(20, 38),
                AutoSize = true
            };
            cardGaveta.Controls.Add(chkGavetaAutoAbrir);

            Label lblPin = new Label
            {
                Text = "Pin / Señal ESC/POS:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextMuted,
                Location = new Point(20, 80),
                AutoSize = true
            };
            cardGaveta.Controls.Add(lblPin);

            cboGavetaPin = new ComboBox
            {
                Location = new Point(20, 102),
                Size = new Size(230, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f)
            };
            cboGavetaPin.Items.Add("Pin 2 (Estándar Epson / POS)");
            cboGavetaPin.Items.Add("Pin 5 (Alternativo / Star)");
            cboGavetaPin.SelectedIndex = 0;
            UITheme.StyleComboBox(cboGavetaPin);
            cardGaveta.Controls.Add(cboGavetaPin);

            btnProbarGaveta = new RoundedButton
            {
                Text = "⚡ Probar Apertura Gaveta",
                Location = new Point(270, 98),
                Size = new Size(230, 34),
                ButtonColor = Color.FromArgb(79, 70, 229),
                HoverColor = Color.FromArgb(99, 102, 241),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Radius = 6
            };
            btnProbarGaveta.Click += BtnProbarGaveta_Click;
            cardGaveta.Controls.Add(btnProbarGaveta);

            Label lblGavetaHint = new Label
            {
                Text = "💡 Requiere que la gaveta esté conectada mediante el cable RJ11 a la toma DK de la impresora térmica.",
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                ForeColor = UITheme.TextMuted,
                Location = new Point(20, 140),
                Size = new Size(cardGaveta.ClientSize.Width - 40, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cardGaveta.Controls.Add(lblGavetaHint);

            pnl.Controls.Add(cardGaveta);

            tabPanels["impresora"] = pnl;
            pnlContentContainer.Controls.Add(pnl);
        }

        // ==========================================
        // PESTAÑA 3: TRANSBANK POS
        // ==========================================
        private void ConstruirTabTransbank()
        {
            Panel pnl = CrearPanelContenidoBase();

            CrearTituloSeccion(pnl, "💳", "Integración con Terminal POS Transbank", 
                "Conecte su equipo POS físico por puerto serial o USB para automatizar los cobros con tarjeta.");

            RoundedPanel cardTB = new RoundedPanel
            {
                Location = new Point(15, 75),
                Size = new Size(pnl.ClientSize.Width - 30, 225),
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            chkTransbankHabilitado = new CheckBox
            {
                Text = "Habilitar conexión con Terminal POS Transbank Integrado",
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ForeColor = Color.FromArgb(96, 165, 250),
                Location = new Point(20, 18),
                AutoSize = true
            };
            cardTB.Controls.Add(chkTransbankHabilitado);

            Label lblTBPort = new Label
            {
                Text = "Puerto Serial (USB/COM):",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 58),
                AutoSize = true
            };
            cardTB.Controls.Add(lblTBPort);

            cboTransbankPuerto = new ComboBox
            {
                Location = new Point(20, 79),
                Size = new Size(180, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            UITheme.StyleComboBox(cboTransbankPuerto);
            cardTB.Controls.Add(cboTransbankPuerto);

            btnDetectarPuertos = new RoundedButton
            {
                Text = "🔄 Detectar Puertos",
                Location = new Point(210, 76),
                Size = new Size(150, 33),
                ButtonColor = Color.FromArgb(55, 65, 81),
                HoverColor = Color.FromArgb(75, 85, 99),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Radius = 6
            };
            btnDetectarPuertos.Click += (s, e) => CargarPuertosSeriales();
            cardTB.Controls.Add(btnDetectarPuertos);

            lblTBBaud = new Label
            {
                Text = "Velocidad (Baudrate):",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(380, 58),
                AutoSize = true
            };
            cardTB.Controls.Add(lblTBBaud);

            cboTransbankBaud = new ComboBox
            {
                Location = new Point(380, 79),
                Size = new Size(130, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            cboTransbankBaud.Items.AddRange(new string[] { "115200", "9600", "19200", "38400", "57600" });
            cboTransbankBaud.SelectedIndex = 0;
            UITheme.StyleComboBox(cboTransbankBaud);
            cardTB.Controls.Add(cboTransbankBaud);

            btnProbarPos = new RoundedButton
            {
                Text = "⚡ Probar POS",
                Location = new Point(525, 76),
                Size = new Size(135, 33),
                ButtonColor = Color.FromArgb(16, 185, 129),
                HoverColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Radius = 6,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnProbarPos.Click += BtnProbarPos_Click;
            cardTB.Controls.Add(btnProbarPos);

            chkTransbankDemo = new CheckBox
            {
                Text = "Modo Simulación / Pruebas (permite probar cobros con tarjeta sin hardware enchufado)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(234, 179, 8),
                Location = new Point(20, 135),
                AutoSize = true,
                Checked = true
            };
            cardTB.Controls.Add(chkTransbankDemo);

            Label lblDemoHint = new Label
            {
                Text = "Cuando el modo simulación está activo, el sistema autoriza inmediatamente el pago simulado para capacitación del personal.",
                Font = new Font("Segoe UI", 8f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(40, 162),
                Size = new Size(cardTB.ClientSize.Width - 60, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cardTB.Controls.Add(lblDemoHint);

            pnl.Controls.Add(cardTB);

            RoundedPanel cardConsejos = new RoundedPanel
            {
                Location = new Point(15, 312),
                Size = new Size(pnl.ClientSize.Width - 30, 160),
                BackColor = Color.FromArgb(30, 42, 60),
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblTBAyudaTit = new Label
            {
                Text = "💡 GUÍA DE INSTALACIÓN DEL TÉCNICO DE TRANSBANK:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor,
                Location = new Point(20, 15),
                AutoSize = true
            };
            cardConsejos.Controls.Add(lblTBAyudaTit);

            Label lblTBAyuda = new Label
            {
                Text = "1. Conecte el cable USB provisto por Transbank entre el POS y la computadora del punto de venta.\n" +
                       "2. Verifique en el Administrador de Dispositivos de Windows qué puerto COM fue asignado (ej: COM3 o COM4).\n" +
                       "3. Haga clic en 'Detectar Puertos', elija el puerto COM detectado y presione 'Probar POS'.\n" +
                       "4. Desmarque la casilla 'Modo Simulación' una vez que la prueba de comunicación responda exitosamente.",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(200, 215, 235),
                Location = new Point(20, 42),
                Size = new Size(cardConsejos.ClientSize.Width - 40, 100),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cardConsejos.Controls.Add(lblTBAyuda);

            pnl.Controls.Add(cardConsejos);

            tabPanels["transbank"] = pnl;
            pnlContentContainer.Controls.Add(pnl);
        }

        // ==========================================
        // PESTAÑA 4: RESPALDOS Y BASE DE DATOS
        // ==========================================
        private void ConstruirTabRespaldos()
        {
            Panel pnl = CrearPanelContenidoBase();

            CrearTituloSeccion(pnl, "💾", "Copias de Seguridad y Base de Datos", 
                "Gestione respaldos locales de la base de datos para resguardar sus productos, ventas e inventario.");

            RoundedPanel cardEstado = new RoundedPanel
            {
                Location = new Point(15, 75),
                Size = new Size(pnl.ClientSize.Width - 30, 185),
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblBDTit = new Label
            {
                Text = "ESTADO DE LA BASE DE DATOS (SQLITE)",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 16),
                AutoSize = true
            };
            cardEstado.Controls.Add(lblBDTit);

            Label lblMotor = new Label
            {
                Text = "• Motor de Datos: SQLite 3 Integrado (Alta velocidad, sin servidor externo requerido)\n" +
                       "• Archivo activo: ZyncPOS / pos_database.db\n" +
                       "• Modo de Integridad: WAL (Write-Ahead Logging) habilitado para máxima protección ante apagones",
                Font = new Font("Segoe UI", 9f),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(20, 42),
                Size = new Size(cardEstado.ClientSize.Width - 40, 60),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cardEstado.Controls.Add(lblMotor);

            Panel sep = new Panel
            {
                Location = new Point(20, 115),
                Size = new Size(cardEstado.ClientSize.Width - 40, 1),
                BackColor = Color.FromArgb(60, 72, 90),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cardEstado.Controls.Add(sep);

            lblUltimoBackup = new Label
            {
                Text = "Último respaldo: Buscando...",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 130),
                Size = new Size(cardEstado.ClientSize.Width - 40, 35),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cardEstado.Controls.Add(lblUltimoBackup);

            pnl.Controls.Add(cardEstado);

            RoundedPanel cardAcciones = new RoundedPanel
            {
                Location = new Point(15, 275),
                Size = new Size(pnl.ClientSize.Width - 30, 270),
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblAccTit = new Label
            {
                Text = "ACCIONES DE COPIA DE SEGURIDAD Y DESTINO EN NUBE",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 16),
                AutoSize = true
            };
            cardAcciones.Controls.Add(lblAccTit);

            Label lblRutaTit = new Label
            {
                Text = "Carpeta de destino (Google Drive / OneDrive / Local):",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(20, 42),
                AutoSize = true
            };
            cardAcciones.Controls.Add(lblRutaTit);

            txtCarpetaBackup = new TextBox
            {
                Location = new Point(20, 62),
                Size = new Size(cardAcciones.ClientSize.Width - 220, 28),
                ReadOnly = true,
                Font = new Font("Segoe UI", 9f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            UITheme.StyleTextBox(txtCarpetaBackup);
            cardAcciones.Controls.Add(txtCarpetaBackup);

            RoundedButton btnElegirCarpeta = new RoundedButton
            {
                Text = "📁 Elegir...",
                Location = new Point(cardAcciones.ClientSize.Width - 190, 60),
                Size = new Size(90, 30),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.PrimaryLight,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Radius = 6,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnElegirCarpeta.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Seleccione la carpeta donde guardar los respaldos (ej. Google Drive o OneDrive)";
                    if (System.IO.Directory.Exists(txtCarpetaBackup.Text)) fbd.SelectedPath = txtCarpetaBackup.Text;
                    if (fbd.ShowDialog(this) == DialogResult.OK)
                    {
                        BackupService.GuardarCarpetaDestino(fbd.SelectedPath);
                        ActualizarInfoBackup();
                    }
                }
            };
            cardAcciones.Controls.Add(btnElegirCarpeta);

            RoundedButton btnLimpiarCarpeta = new RoundedButton
            {
                Text = "Local",
                Location = new Point(cardAcciones.ClientSize.Width - 92, 60),
                Size = new Size(72, 30),
                ButtonColor = Color.FromArgb(75, 85, 99),
                HoverColor = Color.FromArgb(107, 114, 128),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Radius = 6,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnLimpiarCarpeta.Click += (s, e) =>
            {
                BackupService.GuardarCarpetaDestino("");
                ActualizarInfoBackup();
            };
            cardAcciones.Controls.Add(btnLimpiarCarpeta);

            btnBackupAhora = new RoundedButton
            {
                Text = "💾 Crear Respaldo Ahora (Manual)",
                Location = new Point(20, 105),
                Size = new Size(270, 44),
                ButtonColor = Color.FromArgb(79, 70, 229),
                HoverColor = Color.FromArgb(99, 102, 241),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Radius = 8
            };
            btnBackupAhora.Click += BtnBackupAhora_Click;
            cardAcciones.Controls.Add(btnBackupAhora);

            btnAbrirCarpetaBackup = new RoundedButton
            {
                Text = "📂 Abrir Carpeta de Respaldos",
                Location = new Point(310, 105),
                Size = new Size(240, 44),
                ButtonColor = Color.FromArgb(55, 65, 81),
                HoverColor = Color.FromArgb(75, 85, 99),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Radius = 8
            };
            btnAbrirCarpetaBackup.Click += (s, e) => BackupService.AbrirCarpetaRespaldos();
            cardAcciones.Controls.Add(btnAbrirCarpetaBackup);

            Label lblAutoBackup = new Label
            {
                Text = "ℹ️ Respaldos Automáticos en Caliente (WAL-Safe):\n" +
                       "El sistema usa el respaldo nativo de SQLite sin bloquear ventas ni tablets, y genera copia automática al Cierre de Caja.\n" +
                       "Seleccione una carpeta sincronizada con Google Drive o OneDrive para respaldo automático en la nube.",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextMuted,
                Location = new Point(20, 165),
                Size = new Size(cardAcciones.ClientSize.Width - 40, 80),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            cardAcciones.Controls.Add(lblAutoBackup);

            pnl.Controls.Add(cardAcciones);

            tabPanels["respaldos"] = pnl;
            pnlContentContainer.Controls.Add(pnl);
        }

        private void ConstruirTabOperacion()
        {
            Panel pnl = CrearPanelContenidoBase();
            CrearTituloSeccion(pnl, "⚙️", "Operación, Sucursal y Red", "Parámetros adaptables para múltiples cajas, sucursales y control de tablets");

            RoundedPanel card1 = new RoundedPanel
            {
                Location = new Point(15, 75),
                Size = new Size(655, 165),
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            txtSucursalNombre = CrearCampoEnPanel(card1, "Nombre de Sucursal", "Casa Matriz", 18, 20, 300);
            txtCajaNombre = CrearCampoEnPanel(card1, "Identificador de Caja", "Caja 1", 18, 340, 290);

            Label lblIva = new Label
            {
                Text = "Impuesto IVA (%)",
                Location = new Point(20, 82),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary
            };
            card1.Controls.Add(lblIva);

            numIVA = new NumericUpDown
            {
                Location = new Point(20, 102),
                Size = new Size(120, 28),
                Minimum = 0,
                Maximum = 50,
                DecimalPlaces = 0,
                Value = 19,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary
            };
            card1.Controls.Add(numIVA);

            chkPermitirStockNegativo = new CheckBox
            {
                Text = "Permitir vender productos con stock en 0 (ej. servicios o cocina)",
                Location = new Point(165, 104),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = UITheme.TextPrimary
            };
            card1.Controls.Add(chkPermitirStockNegativo);

            pnl.Controls.Add(card1);

            RoundedPanel card2 = new RoundedPanel
            {
                Location = new Point(15, 255),
                Size = new Size(655, 150),
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblRed = new Label
            {
                Text = "RED Y SEGURIDAD DE TABLETS",
                Location = new Point(20, 15),
                AutoSize = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor
            };
            card2.Controls.Add(lblRed);

            Label lblPuerto = new Label
            {
                Text = "Puerto HTTP del Servidor (requiere reiniciar)",
                Location = new Point(20, 46),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary
            };
            card2.Controls.Add(lblPuerto);

            numPuertoTablets = new NumericUpDown
            {
                Location = new Point(20, 68),
                Size = new Size(140, 28),
                Minimum = 1024,
                Maximum = 65535,
                Value = 5000,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = UITheme.InputBackground,
                ForeColor = UITheme.TextPrimary
            };
            card2.Controls.Add(numPuertoTablets);

            txtTabletsPin = CrearCampoEnPanel(card2, "PIN de Seguridad para Tablets (opcional)", "", 46, 200, 180);

            Label lblInact = new Label { Text = "Auto-bloqueo Inactividad (seg):", Location = new Point(400, 46), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = UITheme.TextSecondary };
            card2.Controls.Add(lblInact);
            numInactividadTablets = new NumericUpDown { Location = new Point(400, 68), Size = new Size(100, 28), Minimum = 0, Maximum = 3600, Value = 120, Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = UITheme.InputBackground, ForeColor = UITheme.TextPrimary };
            card2.Controls.Add(numInactividadTablets);

            RoundedButton btnQrTablets = new RoundedButton
            {
                Text = "📱 Tablets / Red",
                Location = new Point(510, 65),
                Size = new Size(128, 32),
                ButtonColor = UITheme.PrimaryColor,
                HoverColor = UITheme.PrimaryLight,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Radius = 6
            };
            btnQrTablets.Click += (s, e) => { using (var f = new ConectarTabletsForm()) f.ShowDialog(this); };
            card2.Controls.Add(btnQrTablets);

            Label lblPinTip = new Label
            {
                Text = "💡 Si defines un PIN, las tablets deberán ingresarlo para enviar pedidos. Déjalo vacío para acceso directo en Wi-Fi privada.",
                Location = new Point(20, 108),
                Size = new Size(610, 32),
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = UITheme.TextMuted
            };
            card2.Controls.Add(lblPinTip);

            pnl.Controls.Add(card2);

            RoundedPanel card3 = new RoundedPanel
            {
                Location = new Point(15, 420),
                Size = new Size(655, 255),
                BackColor = UITheme.PanelBackground,
                Radius = 10,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblControlTit = new Label
            {
                Text = "VENCIMIENTOS, BALANZA EAN-13 Y SEGURIDAD ANTIFRAUDE",
                Location = new Point(20, 14),
                AutoSize = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UITheme.AccentColor
            };
            card3.Controls.Add(lblControlTit);

            Label lblVencU = new Label { Text = "Alerta Urgente (días):", Location = new Point(20, 44), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = UITheme.TextSecondary };
            card3.Controls.Add(lblVencU);
            numDiasVencUrgente = new NumericUpDown { Location = new Point(20, 64), Size = new Size(90, 28), Minimum = 1, Maximum = 90, Value = 7, Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = UITheme.InputBackground, ForeColor = UITheme.TextPrimary };
            card3.Controls.Add(numDiasVencUrgente);

            Label lblVencP = new Label { Text = "Alerta Preventiva (días):", Location = new Point(155, 44), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = UITheme.TextSecondary };
            card3.Controls.Add(lblVencP);
            numDiasVencPreventivo = new NumericUpDown { Location = new Point(155, 64), Size = new Size(90, 28), Minimum = 1, Maximum = 180, Value = 15, Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = UITheme.InputBackground, ForeColor = UITheme.TextPrimary };
            card3.Controls.Add(numDiasVencPreventivo);

            txtBalanzaPrefijos = CrearCampoEnPanel(card3, "Prefijos Balanza EAN-13 (ej. 20,21..29)", "20,21,22,23,24,25,26,27,28,29", 44, 300, 190);

            Label lblModoBal = new Label { Text = "Modo Balanza:", Location = new Point(505, 44), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = UITheme.TextSecondary };
            card3.Controls.Add(lblModoBal);
            cboBalanzaModo = new ComboBox { Location = new Point(505, 64), Size = new Size(130, 28), DropDownStyle = ComboBoxStyle.DropDownList };
            UITheme.StyleComboBox(cboBalanzaModo);
            cboBalanzaModo.Items.AddRange(new object[] { "Peso", "Precio" });
            cboBalanzaModo.SelectedIndex = 0;
            card3.Controls.Add(cboBalanzaModo);

            chkArqueoCiego = new CheckBox { Text = "Arqueo de caja ciego (ocultar esperado hasta cerrar)", Location = new Point(20, 112), AutoSize = true, Font = new Font("Segoe UI", 9f), ForeColor = UITheme.TextPrimary };
            chkAuthEliminarItem = new CheckBox { Text = "Exigir Supervisor al quitar ítems ya escaneados", Location = new Point(20, 138), AutoSize = true, Font = new Font("Segoe UI", 9f), ForeColor = UITheme.TextPrimary };
            chkAuthDescuentoManual = new CheckBox { Text = "Exigir Supervisor al aplicar descuentos manuales", Location = new Point(20, 164), AutoSize = true, Font = new Font("Segoe UI", 9f), ForeColor = UITheme.TextPrimary };
            chkAuthAnularPedido = new CheckBox { Text = "Exigir Supervisor al anular pedidos de la cola", Location = new Point(20, 190), AutoSize = true, Font = new Font("Segoe UI", 9f), ForeColor = UITheme.TextPrimary };
            chkModoControlInterno = new CheckBox { Text = "Modo Control Interno (solo comprobante interno / sin boletas ni SII)", Location = new Point(20, 216), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = UITheme.AccentColor };
            card3.Controls.AddRange(new Control[] { chkArqueoCiego, chkAuthEliminarItem, chkAuthDescuentoManual, chkAuthAnularPedido, chkModoControlInterno });

            pnl.Controls.Add(card3);

            tabPanels["operacion"] = pnl;
            pnlContentContainer.Controls.Add(pnl);
        }

        // ==========================================
        // HELPERS DE INTERFAZ GRÁFICA
        // ==========================================
        private Panel CrearPanelContenidoBase()
        {
            return new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.DarkBackground,
                AutoScroll = true,
                Visible = false
            };
        }

        private void CrearTituloSeccion(Panel parent, string icono, string titulo, string subtitulo)
        {
            Panel headerPnl = new Panel
            {
                Location = new Point(15, 10),
                Size = new Size(parent.ClientSize.Width - 30, 55),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblIco = new Label
            {
                Text = icono,
                Font = UITheme.CreateIconGlyphFont(icono, 15f),
                ForeColor = UITheme.AccentColor,
                Location = new Point(0, 5),
                Size = new Size(34, 34),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(30, 45, 65)
            };
            headerPnl.Controls.Add(lblIco);

            Label lblTit = new Label
            {
                Text = titulo,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                Location = new Point(44, 4),
                Size = new Size(headerPnl.ClientSize.Width - 50, 22),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            headerPnl.Controls.Add(lblTit);

            Label lblSub = new Label
            {
                Text = subtitulo,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UITheme.TextSecondary,
                Location = new Point(44, 28),
                Size = new Size(headerPnl.ClientSize.Width - 50, 18),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            headerPnl.Controls.Add(lblSub);

            parent.Controls.Add(headerPnl);
        }

        private TextBox CrearCampoEnPanel(Panel contenedor, string etiqueta, string placeholder, int y, int x, int width)
        {
            Label lbl = new Label
            {
                Text = etiqueta,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextSecondary
            };
            contenedor.Controls.Add(lbl);

            TextBox txt = new TextBox
            {
                Location = new Point(x, y + 20),
                Size = new Size(width, 28),
                Font = new Font("Segoe UI", 9.8f)
            };
            UITheme.StyleTextBox(txt);
            contenedor.Controls.Add(txt);

            return txt;
        }

        // ==========================================
        // CARGA Y PERSISTENCIA DE DATOS
        // ==========================================
        private void CargarDatos()
        {
            txtNombreEmpresa.Text = DatabaseHelper.GetConfiguracion("NombreEmpresa");
            txtRUT.Text = DatabaseHelper.GetConfiguracion("RUT");
            txtGiro.Text = DatabaseHelper.GetConfiguracion("Giro");
            txtDireccion.Text = DatabaseHelper.GetConfiguracion("Direccion");
            txtTelefono.Text = DatabaseHelper.GetConfiguracion("Telefono");

            cboImpresora.Items.Clear();
            cboImpresora.Items.Add("(Predeterminada de Windows)");

            string impGuardada = DatabaseHelper.GetConfiguracion("Impresora_Nombre");
            int selIdx = 0;

            foreach (string printer in PrinterSettings.InstalledPrinters)
            {
                int idx = cboImpresora.Items.Add(printer);
                if (!string.IsNullOrEmpty(impGuardada) && printer.Equals(impGuardada, StringComparison.OrdinalIgnoreCase))
                {
                    selIdx = idx;
                }
            }
            cboImpresora.SelectedIndex = selIdx;

            string ancho = DatabaseHelper.GetConfiguracion("Impresora_Ancho");
            cboAnchoTicket.SelectedIndex = ancho == "80" ? 1 : 0;

            string directa = DatabaseHelper.GetConfiguracion("Impresora_Directa");
            chkImpresionDirecta.Checked = directa == "1";

            txtPieDePagina.Text = DatabaseHelper.GetConfiguracion("Ticket_PieDePagina");

            string autoAbrir = DatabaseHelper.GetConfiguracion("Gaveta_AutoAbrir");
            chkGavetaAutoAbrir.Checked = string.IsNullOrEmpty(autoAbrir) || autoAbrir == "1";

            string pinGaveta = DatabaseHelper.GetConfiguracion("Gaveta_Pin");
            cboGavetaPin.SelectedIndex = pinGaveta == "5" ? 1 : 0;

            chkTransbankHabilitado.Checked = DatabaseHelper.GetConfiguracion("Transbank_Habilitado") == "1";
            CargarPuertosSeriales();

            string baud = DatabaseHelper.GetConfiguracion("Transbank_Baudrate");
            if (!string.IsNullOrEmpty(baud) && cboTransbankBaud.Items.Contains(baud))
                cboTransbankBaud.SelectedItem = baud;

            string demo = DatabaseHelper.GetConfiguracion("Transbank_ModoDemo");
            chkTransbankDemo.Checked = string.IsNullOrEmpty(demo) || demo == "1";

            ActualizarInfoBackup();

            // Operación y Red
            string suc = DatabaseHelper.GetConfiguracion("Sucursal_Nombre");
            txtSucursalNombre.Text = string.IsNullOrEmpty(suc) ? "Casa Matriz" : suc;
            string cajaNom = DatabaseHelper.GetConfiguracion("Caja_Nombre");
            txtCajaNombre.Text = string.IsNullOrEmpty(cajaNom) ? "Caja 1" : cajaNom;
            numIVA.Value = Math.Max(0, Math.Min(50, DatabaseHelper.GetConfigDecimal("IVA_Porcentaje", 19m)));
            chkPermitirStockNegativo.Checked = DatabaseHelper.GetConfigBool("Stock_PermitirNegativo", false);
            numPuertoTablets.Value = DatabaseHelper.ObtenerPuertoTablets();
            txtTabletsPin.Text = DatabaseHelper.GetConfiguracion("Tablets_Pin");
            numInactividadTablets.Value = Math.Max(0, Math.Min(3600, DatabaseHelper.GetConfigInt("Tablets_InactividadSegundos", 120)));

            numDiasVencUrgente.Value = Math.Max(1, Math.Min(90, DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaUrgente", 7)));
            numDiasVencPreventivo.Value = Math.Max(1, Math.Min(180, DatabaseHelper.GetConfigInt("Vencimiento_DiasAlertaPreventiva", 15)));
            string prefBal = DatabaseHelper.GetConfiguracion("Balanza_PrefijosPesables");
            txtBalanzaPrefijos.Text = string.IsNullOrWhiteSpace(prefBal) ? "20,21,22,23,24,25,26,27,28,29" : prefBal;
            string modoBal = DatabaseHelper.GetConfiguracion("Balanza_Modo");
            cboBalanzaModo.SelectedItem = string.Equals(modoBal, "Precio", StringComparison.OrdinalIgnoreCase) ? "Precio" : "Peso";

            chkArqueoCiego.Checked = DatabaseHelper.GetConfigBool("Seguridad_ArqueoCiego", true);
            chkAuthEliminarItem.Checked = DatabaseHelper.GetConfigBool("Seguridad_AuthEliminarItem", true);
            chkAuthDescuentoManual.Checked = DatabaseHelper.GetConfigBool("Seguridad_AuthDescuentoManual", true);
            chkAuthAnularPedido.Checked = DatabaseHelper.GetConfigBool("Seguridad_AuthAnularPedido", true);
            chkModoControlInterno.Checked = DatabaseHelper.GetConfigBool("ModoControlInterno", true);
        }

        private void CargarPuertosSeriales()
        {
            cboTransbankPuerto.Items.Clear();
            var puertos = TransbankPosService.ObtenerPuertosDisponibles();

            if (puertos.Length == 0)
            {
                cboTransbankPuerto.Items.Add("COM1 (Predeterminado)");
            }
            else
            {
                foreach (var p in puertos)
                {
                    cboTransbankPuerto.Items.Add(p);
                }
            }

            string pGuardado = DatabaseHelper.GetConfiguracion("Transbank_Puerto");
            if (!string.IsNullOrEmpty(pGuardado) && cboTransbankPuerto.Items.Contains(pGuardado))
            {
                cboTransbankPuerto.SelectedItem = pGuardado;
            }
            else
            {
                cboTransbankPuerto.SelectedIndex = 0;
            }
        }

        private void ActualizarInfoBackup()
        {
            if (txtCarpetaBackup != null)
            {
                txtCarpetaBackup.Text = BackupService.ObtenerDirectorioBackups();
            }

            var respaldos = BackupService.ObtenerListaRespaldos();
            if (respaldos.Count > 0)
            {
                var ult = respaldos[0];
                lblUltimoBackup.Text = string.Format("Último respaldo registrado:\n{0:dd/MM/yyyy HH:mm} ({1}) — {2}", 
                    ult.FechaCreacion, ult.TamanoFormateado, ult.NombreArchivo);
                lblUltimoBackup.ForeColor = Color.FromArgb(52, 211, 153);
            }
            else
            {
                lblUltimoBackup.Text = "Último respaldo: Ninguno registrado aún (se genera automáticamente al cerrar caja).";
                lblUltimoBackup.ForeColor = UITheme.TextMuted;
            }
        }

        private void BtnProbarPos_Click(object sender, EventArgs e)
        {
            string puerto = cboTransbankPuerto.SelectedItem != null ? cboTransbankPuerto.SelectedItem.ToString().Split(' ')[0] : "COM1";
            int baud = int.Parse(cboTransbankBaud.SelectedItem != null ? cboTransbankBaud.SelectedItem.ToString() : "115200");

            if (chkTransbankDemo.Checked)
            {
                MessageBox.Show("El POS está configurado en 'Modo Simulación / Pruebas'. El sistema responderá inmediatamente sin requerir hardware físico conectado.", 
                    "Modo Simulación Activo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string mensaje;
            bool ok = TransbankPosService.ProbarConexion(puerto, baud, out mensaje);
            if (ok)
            {
                MessageBox.Show(mensaje, "Conexión Exitosa con POS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(mensaje, "Error de Conexión POS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnBackupAhora_Click(object sender, EventArgs e)
        {
            try
            {
                string ruta = BackupService.CrearRespaldo("Manual");
                ActualizarInfoBackup();
                MessageBox.Show("Copia de seguridad creada con éxito en:\n\n" + ruta, "Respaldo Creado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al crear la copia de seguridad: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnTest_Click(object sender, EventArgs e)
        {
            try
            {
                PrintDocument pd = new PrintDocument();
                if (cboImpresora.SelectedIndex > 0)
                {
                    pd.PrinterSettings.PrinterName = cboImpresora.SelectedItem.ToString();
                }

                pd.PrintPage += (s, ev) =>
                {
                    Graphics g = ev.Graphics;
                    Font fontTitle = new Font("Arial", 10, FontStyle.Bold);
                    Font fontNorm = new Font("Arial", 8);
                    int y = 10;
                    g.DrawString("--- PRUEBA DE IMPRESIÓN ---", fontTitle, Brushes.Black, 10, y); y += 20;
                    g.DrawString(txtNombreEmpresa.Text, fontTitle, Brushes.Black, 10, y); y += 18;
                    g.DrawString("RUT: " + txtRUT.Text, fontNorm, Brushes.Black, 10, y); y += 14;
                    g.DrawString("Fecha: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"), fontNorm, Brushes.Black, 10, y); y += 14;
                    g.DrawString("Impresora configurada correctamente.", fontNorm, Brushes.Black, 10, y); y += 20;
                    g.DrawString("---------------------------", fontNorm, Brushes.Black, 10, y);
                };

                if (chkImpresionDirecta.Checked && pd.PrinterSettings.IsValid)
                {
                    pd.Print();
                    MessageBox.Show("Ticket de prueba enviado a la impresora.", "Prueba de Impresión", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    PrintPreviewDialog ppd = new PrintPreviewDialog
                    {
                        Document = pd,
                        Width = 400,
                        Height = 550,
                        StartPosition = FormStartPosition.CenterParent
                    };
                    ppd.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al probar la impresora: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                DatabaseHelper.SetConfiguracion("NombreEmpresa", txtNombreEmpresa.Text.Trim());
                DatabaseHelper.SetConfiguracion("RUT", txtRUT.Text.Trim());
                DatabaseHelper.SetConfiguracion("Giro", txtGiro.Text.Trim());
                DatabaseHelper.SetConfiguracion("Direccion", txtDireccion.Text.Trim());
                DatabaseHelper.SetConfiguracion("Telefono", txtTelefono.Text.Trim());

                string selectedPrinter = cboImpresora.SelectedIndex > 0 ? cboImpresora.SelectedItem.ToString() : "";
                DatabaseHelper.SetConfiguracion("Impresora_Nombre", selectedPrinter);
                DatabaseHelper.SetConfiguracion("Impresora_Ancho", cboAnchoTicket.SelectedIndex == 1 ? "80" : "58");
                DatabaseHelper.SetConfiguracion("Impresora_Directa", chkImpresionDirecta.Checked ? "1" : "0");
                DatabaseHelper.SetConfiguracion("Ticket_PieDePagina", txtPieDePagina.Text.Trim());

                DatabaseHelper.SetConfiguracion("Gaveta_AutoAbrir", chkGavetaAutoAbrir.Checked ? "1" : "0");
                DatabaseHelper.SetConfiguracion("Gaveta_Pin", cboGavetaPin.SelectedIndex == 1 ? "5" : "2");

                DatabaseHelper.SetConfiguracion("Transbank_Habilitado", chkTransbankHabilitado.Checked ? "1" : "0");
                string puertoSel = cboTransbankPuerto.SelectedItem != null ? cboTransbankPuerto.SelectedItem.ToString().Split(' ')[0] : "COM1";
                DatabaseHelper.SetConfiguracion("Transbank_Puerto", puertoSel);
                DatabaseHelper.SetConfiguracion("Transbank_Baudrate", cboTransbankBaud.SelectedItem != null ? cboTransbankBaud.SelectedItem.ToString() : "115200");
                DatabaseHelper.SetConfiguracion("Transbank_ModoDemo", chkTransbankDemo.Checked ? "1" : "0");

                // Operación y Red
                DatabaseHelper.SetConfiguracion("Sucursal_Nombre", string.IsNullOrWhiteSpace(txtSucursalNombre.Text) ? "Casa Matriz" : txtSucursalNombre.Text.Trim());
                DatabaseHelper.SetConfiguracion("Caja_Nombre", string.IsNullOrWhiteSpace(txtCajaNombre.Text) ? "Caja 1" : txtCajaNombre.Text.Trim());
                DatabaseHelper.SetConfiguracion("IVA_Porcentaje", numIVA.Value.ToString("0"));
                DatabaseHelper.SetConfiguracion("Stock_PermitirNegativo", chkPermitirStockNegativo.Checked ? "1" : "0");
                DatabaseHelper.SetConfiguracion("Tablets_Puerto", ((int)numPuertoTablets.Value).ToString());
                DatabaseHelper.SetConfiguracion("Tablets_Pin", txtTabletsPin.Text.Trim());
                DatabaseHelper.SetConfiguracion("Tablets_InactividadSegundos", ((int)numInactividadTablets.Value).ToString());

                DatabaseHelper.SetConfiguracion("Vencimiento_DiasAlertaUrgente", ((int)numDiasVencUrgente.Value).ToString());
                DatabaseHelper.SetConfiguracion("Vencimiento_DiasAlertaPreventiva", ((int)numDiasVencPreventivo.Value).ToString());
                DatabaseHelper.SetConfiguracion("Balanza_PrefijosPesables", string.IsNullOrWhiteSpace(txtBalanzaPrefijos.Text) ? "20,21,22,23,24,25,26,27,28,29" : txtBalanzaPrefijos.Text.Trim());
                DatabaseHelper.SetConfiguracion("Balanza_Modo", cboBalanzaModo.SelectedItem != null ? cboBalanzaModo.SelectedItem.ToString() : "Peso");
                DatabaseHelper.SetConfiguracion("Seguridad_ArqueoCiego", chkArqueoCiego.Checked ? "1" : "0");
                DatabaseHelper.SetConfiguracion("Seguridad_AuthEliminarItem", chkAuthEliminarItem.Checked ? "1" : "0");
                DatabaseHelper.SetConfiguracion("Seguridad_AuthDescuentoManual", chkAuthDescuentoManual.Checked ? "1" : "0");
                DatabaseHelper.SetConfiguracion("Seguridad_AuthAnularPedido", chkAuthAnularPedido.Checked ? "1" : "0");
                DatabaseHelper.SetConfiguracion("ModoControlInterno", chkModoControlInterno.Checked ? "1" : "0");

                AuditoriaService.Registrar("Actualización de Configuración", "Configuración", "Se actualizaron los parámetros del sistema, datos fiscales, gaveta, Transbank e impresoras.");

                MessageBox.Show("Configuración guardada exitosamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnProbarGaveta_Click(object sender, EventArgs e)
        {
            try
            {
                string selectedPrinter = cboImpresora.SelectedIndex > 0 ? cboImpresora.SelectedItem.ToString() : null;
                int pin = cboGavetaPin.SelectedIndex == 1 ? 5 : 2;

                bool ok = TicketPrinterService.AbrirGaveta(selectedPrinter, pin);
                if (ok)
                {
                    MessageBox.Show("¡Comando ESC/POS enviado exitosamente a la impresora!\n\nSi la gaveta de dinero está conectada por cable RJ11 a la impresora térmica, debió abrirse en este instante.", 
                        "Prueba de Gaveta Exitosa", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("No se pudo enviar el pulso a la impresora.\n\nVerifique que la impresora esté conectada, encendida y seleccionada en la lista.", 
                        "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al probar la apertura de la gaveta: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
