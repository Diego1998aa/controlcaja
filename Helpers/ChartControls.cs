using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using SistemaPOS.Services;

namespace SistemaPOS.Helpers
{
    public class ChartSlice
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
        public Color Color { get; set; }
    }

    public class BarChartItem
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
        public string SubLabel { get; set; }
        public Color Color { get; set; }
    }

    // =========================================================================
    // TARJETA KPI ANIMADA CON COMPARATIVA ▲▼
    // =========================================================================
    public class AnimatedKpiCard : Panel
    {
        private string _title;
        private Color _accent;
        private decimal _targetValue;
        private decimal _displayValue;
        private bool _isMoney;
        private string _deltaText = "";
        private int _deltaSign = 0; // 1=positivo, -1=negativo, 0=neutro
        private string _subText = "";
        private bool _hovering = false;
        private Timer _animTimer;
        private int _step;
        private decimal _startValue;

        public AnimatedKpiCard(string title, Color accent, bool isMoney = true)
        {
            _title = title;
            _accent = accent;
            _isMoney = isMoney;
            this.Height = 104;
            this.MinimumSize = new Size(190, 104);
            this.BackColor = UITheme.PanelBackground;
            this.Cursor = Cursors.Hand;
            UITheme.SetDoubleBuffered(this, true);

            _animTimer = new Timer { Interval = 16 };
            _animTimer.Tick += (s, e) =>
            {
                _step++;
                double t = Math.Min(1.0, _step / 18.0);
                double ease = 1.0 - Math.Pow(1.0 - t, 3);
                _displayValue = _startValue + (_targetValue - _startValue) * (decimal)ease;
                Invalidate();
                if (t >= 1.0)
                {
                    _displayValue = _targetValue;
                    _animTimer.Stop();
                }
            };

            this.MouseEnter += (s, e) => { _hovering = true; Invalidate(); };
            this.MouseLeave += (s, e) => { _hovering = false; Invalidate(); };
        }

        public void SetData(decimal value, string subText, decimal? previousValue = null, bool invertGood = false)
        {
            _startValue = _displayValue;
            _targetValue = value;
            _subText = subText ?? "";

            if (previousValue.HasValue && previousValue.Value > 0)
            {
                decimal pct = ((value - previousValue.Value) / previousValue.Value) * 100m;
                _deltaText = (pct >= 0 ? "▲ +" : "▼ ") + pct.ToString("0.0") + "%";
                if (pct > 0.5m) _deltaSign = invertGood ? -1 : 1;
                else if (pct < -0.5m) _deltaSign = invertGood ? 1 : -1;
                else _deltaSign = 0;
            }
            else
            {
                _deltaText = "";
                _deltaSign = 0;
            }

            _step = 0;
            _animTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            Color bg = _hovering ? UITheme.LightenColor(UITheme.PanelBackground, ThemeEngine.IsLight ? 0 : 8) : UITheme.PanelBackground;
            if (_hovering && ThemeEngine.IsLight) bg = Color.FromArgb(248, 250, 255);

            using (GraphicsPath path = UITheme.CreateRoundedPath(rect, 12))
            using (SolidBrush br = new SolidBrush(bg))
            using (Pen border = new Pen(_hovering ? _accent : UITheme.BorderColor, _hovering ? 1.5f : 1f))
            {
                g.FillPath(br, path);
                g.DrawPath(border, path);
            }

            // Acento superior izquierdo redondeado
            using (SolidBrush bar = new SolidBrush(_accent))
            using (GraphicsPath barPath = UITheme.CreateRoundedPath(new Rectangle(1, 14, 4, Height - 28), 2))
            {
                g.FillPath(bar, barPath);
            }

            // Título
            using (Font fTit = new Font("Segoe UI", 8.2f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, _title.ToUpper(), fTit, new Rectangle(14, 10, Width - 90, 20),
                    UITheme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            // Badge delta ▲▼
            if (!string.IsNullOrEmpty(_deltaText))
            {
                Color dCol = _deltaSign > 0 ? UITheme.SuccessColor : (_deltaSign < 0 ? UITheme.DangerColor : UITheme.TextMuted);
                Color dBg = Color.FromArgb(28, dCol.R, dCol.G, dCol.B);
                using (Font fDelta = new Font("Segoe UI", 8f, FontStyle.Bold))
                {
                    Size sz = TextRenderer.MeasureText(g, _deltaText, fDelta);
                    Rectangle pill = new Rectangle(Width - sz.Width - 18, 10, sz.Width + 10, 20);
                    using (GraphicsPath p = UITheme.CreateRoundedPath(pill, 6))
                    using (SolidBrush pb = new SolidBrush(dBg))
                        g.FillPath(pb, p);
                    TextRenderer.DrawText(g, _deltaText, fDelta, pill, dCol, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }

            // Valor animado
            string valStr = _isMoney ? "$" + Math.Round(_displayValue, 0).ToString("N0") : Math.Round(_displayValue, 0).ToString("N0");
            using (Font fVal = new Font("Segoe UI", 18.5f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, valStr, fVal, new Rectangle(14, 34, Width - 22, 38),
                    UITheme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            // Subtítulo
            if (!string.IsNullOrEmpty(_subText))
            {
                using (Font fSub = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                {
                    TextRenderer.DrawText(g, _subText, fSub, new Rectangle(14, 74, Width - 22, 20),
                        UITheme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null) _animTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    // =========================================================================
    // BARRA DE PROGRESO META DIARIA ANIMADA
    // =========================================================================
    public class MetaProgressControl : Panel
    {
        private decimal _actual;
        private decimal _meta = 150000m;
        private float _animPct;
        private float _targetPct;
        private Timer _timer;

        public event EventHandler EditarMetaClicked;

        public MetaProgressControl()
        {
            this.Height = 58;
            this.BackColor = UITheme.PanelBackground;
            UITheme.SetDoubleBuffered(this, true);
            this.Cursor = Cursors.Hand;

            _timer = new Timer { Interval = 16 };
            _timer.Tick += (s, e) =>
            {
                _animPct += (_targetPct - _animPct) * 0.18f;
                if (Math.Abs(_targetPct - _animPct) < 0.005f)
                {
                    _animPct = _targetPct;
                    _timer.Stop();
                }
                Invalidate();
            };

            this.Click += (s, e) => { if (EditarMetaClicked != null) EditarMetaClicked(this, EventArgs.Empty); };
        }

        public void SetProgress(decimal actual, decimal meta)
        {
            _actual = actual;
            _meta = meta > 0 ? meta : 1m;
            _targetPct = (float)Math.Min(1.25m, actual / _meta);
            _timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Rectangle card = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath p = UITheme.CreateRoundedPath(card, 10))
            using (SolidBrush br = new SolidBrush(UITheme.PanelBackground))
            using (Pen pen = new Pen(UITheme.BorderColor, 1f))
            {
                g.FillPath(br, p);
                g.DrawPath(pen, p);
            }

            decimal pctReal = _meta > 0 ? Math.Round((_actual / _meta) * 100m, 0) : 0;
            string titulo = string.Format("META DE HOY: ${0:N0} de ${1:N0} ({2}%)", _actual, _meta, pctReal);
            using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold))
                TextRenderer.DrawText(g, titulo, f, new Rectangle(14, 7, Width - 140, 20), UITheme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            using (Font fEdit = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, "Editar meta ✎", fEdit, new Rectangle(Width - 130, 7, 116, 20), UITheme.PrimaryColor, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

            Rectangle track = new Rectangle(14, 33, Math.Max(40, Width - 28), 12);
            using (GraphicsPath tp = UITheme.CreateRoundedPath(track, 6))
            using (SolidBrush tb = new SolidBrush(UITheme.LightPanel))
                g.FillPath(tb, tp);

            int fillW = (int)(track.Width * Math.Min(1f, Math.Max(0f, _animPct)));
            if (fillW > 6)
            {
                Rectangle fill = new Rectangle(track.X, track.Y, fillW, track.Height);
                Color c1 = pctReal >= 100 ? UITheme.SuccessColor : UITheme.PrimaryColor;
                Color c2 = pctReal >= 100 ? Color.FromArgb(52, 211, 153) : UITheme.AccentColor;
                using (GraphicsPath fp = UITheme.CreateRoundedPath(fill, 6))
                using (LinearGradientBrush gb = new LinearGradientBrush(fill, c1, c2, LinearGradientMode.Horizontal))
                    g.FillPath(gb, fp);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null) _timer.Dispose();
            base.Dispose(disposing);
        }
    }

    // =========================================================================
    // GRÁFICO DE TENDENCIA DE VENTAS (ÁREA + COMPARATIVA + TOOLTIP)
    // =========================================================================
    public class SalesTrendChart : Panel
    {
        private List<PuntoSerieVenta> _puntos = new List<PuntoSerieVenta>();
        private float _animProgress = 0f;
        private Timer _animTimer;
        private int _hoverIndex = -1;
        private string _titulo = "Tendencia de Ventas";
        private string _subtitulo = "Período actual vs período anterior";

        public SalesTrendChart()
        {
            this.BackColor = UITheme.PanelBackground;
            UITheme.SetDoubleBuffered(this, true);
            _animTimer = new Timer { Interval = 16 };
            _animTimer.Tick += (s, e) =>
            {
                _animProgress = Math.Min(1f, _animProgress + 0.06f);
                Invalidate();
                if (_animProgress >= 1f) _animTimer.Stop();
            };

            this.MouseMove += (s, e) => UpdateHover(e.Location);
            this.MouseLeave += (s, e) => { _hoverIndex = -1; Invalidate(); };
        }

        public void SetData(List<PuntoSerieVenta> puntos, string titulo = null)
        {
            _puntos = puntos ?? new List<PuntoSerieVenta>();
            if (!string.IsNullOrEmpty(titulo)) _titulo = titulo;
            _hoverIndex = -1;
            _animProgress = 0.05f;
            _animTimer.Start();
        }

        private Rectangle PlotArea
        {
            get { return new Rectangle(58, 52, Math.Max(60, Width - 78), Math.Max(60, Height - 92)); }
        }

        private void UpdateHover(Point pt)
        {
            if (_puntos.Count == 0) return;
            Rectangle area = PlotArea;
            if (!area.Contains(pt))
            {
                if (_hoverIndex != -1) { _hoverIndex = -1; Invalidate(); }
                return;
            }
            int idx = _puntos.Count == 1
                ? 0
                : (int)Math.Round(((pt.X - area.X) / (double)area.Width) * (_puntos.Count - 1));
            idx = Math.Max(0, Math.Min(_puntos.Count - 1, idx));
            if (idx != _hoverIndex) { _hoverIndex = idx; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // Contenedor tarjeta
            using (GraphicsPath card = UITheme.CreateRoundedPath(new Rectangle(1, 1, Width - 3, Height - 3), 12))
            using (SolidBrush br = new SolidBrush(UITheme.PanelBackground))
            using (Pen pen = new Pen(UITheme.BorderColor, 1f))
            {
                g.FillPath(br, card);
                g.DrawPath(pen, card);
            }

            // Cabecera
            using (Font ft = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, _titulo, ft, new Rectangle(16, 10, Width - 220, 22), UITheme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            using (Font fl = new Font("Segoe UI", 8f, FontStyle.Regular))
            {
                // Leyenda derecha
                int lx = Width - 210;
                using (SolidBrush b1 = new SolidBrush(UITheme.PrimaryColor)) g.FillEllipse(b1, lx, 16, 8, 8);
                TextRenderer.DrawText(g, "Actual", fl, new Rectangle(lx + 11, 11, 50, 18), UITheme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                using (SolidBrush b2 = new SolidBrush(UITheme.TextMuted)) g.FillEllipse(b2, lx + 68, 16, 8, 8);
                TextRenderer.DrawText(g, "Período anterior", fl, new Rectangle(lx + 79, 11, 110, 18), UITheme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                TextRenderer.DrawText(g, _subtitulo, fl, new Rectangle(16, 30, Width - 40, 16), UITheme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.Top);
            }

            Rectangle area = PlotArea;
            if (_puntos.Count == 0 || _puntos.All(p => p.Actual == 0 && p.Anterior == 0))
            {
                using (Font fe = new Font("Segoe UI", 10f))
                    TextRenderer.DrawText(g, "Sin ventas registradas en este rango", fe, area, UITheme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            decimal maxVal = Math.Max(1m, _puntos.Max(p => Math.Max(p.Actual, p.Anterior)));
            maxVal = maxVal * 1.15m;

            // Líneas guía horizontales
            using (Pen gridPen = new Pen(Color.FromArgb(40, UITheme.TextMuted), 1f))
            using (Font fAxis = new Font("Segoe UI", 7.8f))
            {
                gridPen.DashStyle = DashStyle.Dot;
                for (int i = 0; i <= 4; i++)
                {
                    int y = area.Bottom - (int)(area.Height * (i / 4.0));
                    g.DrawLine(gridPen, area.Left, y, area.Right, y);
                    decimal v = maxVal * (i / 4.0m);
                    string lbl = v >= 1000000m ? "$" + (v / 1000000m).ToString("0.#") + "M"
                               : v >= 1000m ? "$" + Math.Round(v / 1000m, 0) + "k"
                               : "$" + Math.Round(v, 0);
                    TextRenderer.DrawText(g, lbl, fAxis, new Rectangle(4, y - 9, 50, 18), UITheme.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }
            }

            // Puntos
            PointF[] ptsAct = new PointF[_puntos.Count];
            PointF[] ptsPrev = new PointF[_puntos.Count];
            for (int i = 0; i < _puntos.Count; i++)
            {
                float x = _puntos.Count == 1 ? area.Left + area.Width / 2f : area.Left + (float)(area.Width * (i / (double)(_puntos.Count - 1)));
                float yAct = area.Bottom - (float)((double)(_puntos[i].Actual / maxVal) * area.Height * _animProgress);
                float yPrev = area.Bottom - (float)((double)(_puntos[i].Anterior / maxVal) * area.Height * _animProgress);
                ptsAct[i] = new PointF(x, yAct);
                ptsPrev[i] = new PointF(x, yPrev);
            }

            // Línea período anterior (punteada)
            if (ptsPrev.Length >= 2)
            {
                using (Pen prevPen = new Pen(Color.FromArgb(140, UITheme.TextMuted), 1.6f))
                {
                    prevPen.DashStyle = DashStyle.Dash;
                    g.DrawCurve(prevPen, ptsPrev, 0.35f);
                }
            }

            // Área degradada actual
            if (ptsAct.Length >= 2)
            {
                using (GraphicsPath areaPath = new GraphicsPath())
                {
                    areaPath.AddCurve(ptsAct, 0.35f);
                    areaPath.AddLine(ptsAct[ptsAct.Length - 1].X, area.Bottom, ptsAct[0].X, area.Bottom);
                    areaPath.CloseFigure();
                    using (LinearGradientBrush fill = new LinearGradientBrush(area,
                        Color.FromArgb(85, UITheme.PrimaryColor),
                        Color.FromArgb(5, UITheme.AccentColor), LinearGradientMode.Vertical))
                    {
                        g.FillPath(fill, areaPath);
                    }
                }
                using (Pen linePen = new Pen(UITheme.PrimaryColor, 2.6f))
                    g.DrawCurve(linePen, ptsAct, 0.35f);
            }

            // Puntos y etiquetas eje X
            int stepX = Math.Max(1, _puntos.Count / 8);
            using (Font fx = new Font("Segoe UI", 7.8f))
            {
                for (int i = 0; i < _puntos.Count; i++)
                {
                    if (i % stepX == 0 || i == _puntos.Count - 1)
                    {
                        TextRenderer.DrawText(g, _puntos[i].Etiqueta, fx,
                            new Rectangle((int)ptsAct[i].X - 28, area.Bottom + 6, 56, 18),
                            UITheme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
                    }
                    if (_puntos.Count <= 18 || i == _hoverIndex)
                    {
                        float r = i == _hoverIndex ? 5.5f : 3.2f;
                        using (SolidBrush db = new SolidBrush(UITheme.PrimaryColor))
                            g.FillEllipse(db, ptsAct[i].X - r, ptsAct[i].Y - r, r * 2, r * 2);
                        using (Pen wp = new Pen(UITheme.PanelBackground, 1.5f))
                            g.DrawEllipse(wp, ptsAct[i].X - r, ptsAct[i].Y - r, r * 2, r * 2);
                    }
                }
            }

            // Tooltip en hover
            if (_hoverIndex >= 0 && _hoverIndex < _puntos.Count)
            {
                var p = _puntos[_hoverIndex];
                using (Pen guide = new Pen(Color.FromArgb(90, UITheme.PrimaryColor), 1f))
                    g.DrawLine(guide, ptsAct[_hoverIndex].X, area.Top, ptsAct[_hoverIndex].X, area.Bottom);

                string tip = string.Format("{0}\nActual: ${1:N0} ({2} tx)\nAnterior: ${3:N0}",
                    p.Etiqueta, p.Actual, p.Transacciones, p.Anterior);
                using (Font ft = new Font("Segoe UI", 8.2f, FontStyle.Bold))
                {
                    Size sz = TextRenderer.MeasureText(g, tip, ft);
                    int tx = (int)ptsAct[_hoverIndex].X + 12;
                    if (tx + sz.Width + 16 > Width) tx = (int)ptsAct[_hoverIndex].X - sz.Width - 28;
                    int ty = Math.Max(area.Top, Math.Min(area.Bottom - sz.Height - 14, (int)ptsAct[_hoverIndex].Y - sz.Height / 2));
                    Rectangle box = new Rectangle(tx, ty, sz.Width + 16, sz.Height + 12);
                    Color tipBg = ThemeEngine.IsLight ? Color.FromArgb(245, 15, 23, 42) : Color.FromArgb(245, 30, 41, 59);
                    using (GraphicsPath bp = UITheme.CreateRoundedPath(box, 8))
                    using (SolidBrush bb = new SolidBrush(tipBg))
                        g.FillPath(bb, bp);
                    TextRenderer.DrawText(g, tip, ft, new Rectangle(box.X + 8, box.Y + 6, box.Width - 12, box.Height - 10), Color.White);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null) _animTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    // =========================================================================
    // DONA MÉTODOS DE PAGO ANIMADA
    // =========================================================================
    public class DonutChartControl : Panel
    {
        private List<ChartSlice> _slices = new List<ChartSlice>();
        private float _anim = 0f;
        private Timer _timer;
        private string _titulo = "Métodos de Cobro";

        public DonutChartControl()
        {
            this.BackColor = UITheme.PanelBackground;
            UITheme.SetDoubleBuffered(this, true);
            _timer = new Timer { Interval = 16 };
            _timer.Tick += (s, e) =>
            {
                _anim = Math.Min(1f, _anim + 0.06f);
                Invalidate();
                if (_anim >= 1f) _timer.Stop();
            };
        }

        public void SetData(List<ChartSlice> slices, string titulo = null)
        {
            _slices = (slices ?? new List<ChartSlice>()).Where(s => s.Value > 0).ToList();
            if (!string.IsNullOrEmpty(titulo)) _titulo = titulo;
            _anim = 0.05f;
            _timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath card = UITheme.CreateRoundedPath(new Rectangle(1, 1, Width - 3, Height - 3), 12))
            using (SolidBrush br = new SolidBrush(UITheme.PanelBackground))
            using (Pen pen = new Pen(UITheme.BorderColor, 1f))
            {
                g.FillPath(br, card);
                g.DrawPath(pen, card);
            }

            using (Font ft = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, _titulo, ft, new Rectangle(16, 10, Width - 32, 22), UITheme.TextPrimary);

            decimal total = _slices.Sum(s => s.Value);
            if (total <= 0)
            {
                using (Font fe = new Font("Segoe UI", 9.5f))
                    TextRenderer.DrawText(g, "Sin datos en este período", fe, ClientRectangle, UITheme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            int d = Math.Min(Height - 70, Width / 2 - 16);
            d = Math.Max(90, d);
            Rectangle pieRect = new Rectangle(22, 48 + (Height - 60 - d) / 2, d, d);

            float start = -90f;
            foreach (var sl in _slices)
            {
                float sweep = (float)((double)(sl.Value / total) * 360.0 * _anim);
                if (sweep > 0.5f)
                {
                    using (SolidBrush sb = new SolidBrush(sl.Color))
                        g.FillPie(sb, pieRect, start, sweep);
                }
                start += sweep;
            }

            // Hueco central
            int hole = (int)(d * 0.58f);
            Rectangle holeRect = new Rectangle(pieRect.X + (d - hole) / 2, pieRect.Y + (d - hole) / 2, hole, hole);
            using (SolidBrush hb = new SolidBrush(UITheme.PanelBackground))
                g.FillEllipse(hb, holeRect);

            using (Font fTot = new Font("Segoe UI", 9f, FontStyle.Bold))
                TextRenderer.DrawText(g, "$" + total.ToString("N0"), fTot, holeRect, UITheme.TextPrimary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            // Leyenda derecha
            int lx = pieRect.Right + 20;
            int ly = 54;
            using (Font fl = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (Font fs = new Font("Segoe UI", 8.2f))
            {
                foreach (var sl in _slices)
                {
                    if (ly + 34 > Height) break;
                    decimal pct = Math.Round((sl.Value / total) * 100m, 1);
                    using (SolidBrush dot = new SolidBrush(sl.Color))
                        g.FillEllipse(dot, lx, ly + 4, 10, 10);
                    TextRenderer.DrawText(g, sl.Label + " (" + pct + "%)", fl, new Rectangle(lx + 16, ly, Width - lx - 24, 18), UITheme.TextPrimary, TextFormatFlags.EndEllipsis);
                    TextRenderer.DrawText(g, "$" + sl.Value.ToString("N0"), fs, new Rectangle(lx + 16, ly + 17, Width - lx - 24, 16), UITheme.TextSecondary);
                    ly += 40;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null) _timer.Dispose();
            base.Dispose(disposing);
        }
    }

    // =========================================================================
    // MAPA DE CALOR DÍA × HORA
    // =========================================================================
    public class HeatmapChartControl : Panel
    {
        private List<CeldaHeatmap> _celdas = new List<CeldaHeatmap>();
        private readonly string[] _dias = { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" };
        private int _hoverDia = -1, _hoverHora = -1;
        private const int HoraIni = 8;
        private const int HoraFin = 22;

        public HeatmapChartControl()
        {
            this.BackColor = UITheme.PanelBackground;
            UITheme.SetDoubleBuffered(this, true);
            this.MouseMove += (s, e) => UpdateHover(e.Location);
            this.MouseLeave += (s, e) => { _hoverDia = -1; _hoverHora = -1; Invalidate(); };
        }

        public void SetData(List<CeldaHeatmap> celdas)
        {
            _celdas = celdas ?? new List<CeldaHeatmap>();
            Invalidate();
        }

        private Rectangle GridArea
        {
            get { return new Rectangle(46, 48, Math.Max(100, Width - 64), Math.Max(80, Height - 74)); }
        }

        private void UpdateHover(Point pt)
        {
            Rectangle area = GridArea;
            if (!area.Contains(pt)) { _hoverDia = -1; _hoverHora = -1; Invalidate(); return; }
            int cols = HoraFin - HoraIni + 1;
            int col = (int)((pt.X - area.X) / (double)(area.Width / (double)cols));
            int row = (int)((pt.Y - area.Y) / (double)(area.Height / 7.0));
            col = Math.Max(0, Math.Min(cols - 1, col));
            row = Math.Max(0, Math.Min(6, row));
            int hora = HoraIni + col;
            if (row != _hoverDia || hora != _hoverHora) { _hoverDia = row; _hoverHora = hora; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath card = UITheme.CreateRoundedPath(new Rectangle(1, 1, Width - 3, Height - 3), 12))
            using (SolidBrush br = new SolidBrush(UITheme.PanelBackground))
            using (Pen pen = new Pen(UITheme.BorderColor, 1f))
            {
                g.FillPath(br, card);
                g.DrawPath(pen, card);
            }

            using (Font ft = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, "Mapa de Calor: Horas y Días de Mayor Venta", ft, new Rectangle(16, 10, Width - 32, 22), UITheme.TextPrimary);

            using (Font fs = new Font("Segoe UI", 8f))
                TextRenderer.DrawText(g, "Identifica bloques fuertes para reforzar personal y bloques flojos para lanzar promociones", fs, new Rectangle(16, 29, Width - 32, 16), UITheme.TextSecondary);

            Rectangle area = GridArea;
            int cols = HoraFin - HoraIni + 1;
            float cw = area.Width / (float)cols;
            float ch = area.Height / 7f;

            decimal maxVal = _celdas.Count > 0 ? Math.Max(1m, _celdas.Max(c => c.Total)) : 1m;
            var map = _celdas.ToDictionary(c => c.DiaSemana * 100 + c.Hora, c => c);

            using (Font fLbl = new Font("Segoe UI", 7.8f, FontStyle.Bold))
            {
                for (int r = 0; r < 7; r++)
                {
                    TextRenderer.DrawText(g, _dias[r], fLbl,
                        new Rectangle(8, (int)(area.Y + r * ch), 34, (int)ch),
                        UITheme.TextSecondary, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

                    for (int c = 0; c < cols; c++)
                    {
                        int h = HoraIni + c;
                        CeldaHeatmap cell;
                        map.TryGetValue(r * 100 + h, out cell);
                        decimal val = cell != null ? cell.Total : 0m;
                        double ratio = (double)(val / maxVal);

                        Color cellColor;
                        if (val <= 0)
                            cellColor = ThemeEngine.IsLight ? Color.FromArgb(241, 245, 249) : Color.FromArgb(30, 41, 59);
                        else
                        {
                            int alpha = 55 + (int)(200 * ratio);
                            cellColor = Color.FromArgb(Math.Min(255, alpha), UITheme.PrimaryColor);
                        }

                        Rectangle cr = new Rectangle((int)(area.X + c * cw) + 2, (int)(area.Y + r * ch) + 2,
                            Math.Max(4, (int)cw - 4), Math.Max(4, (int)ch - 4));
                        using (GraphicsPath cp = UITheme.CreateRoundedPath(cr, 4))
                        using (SolidBrush cb = new SolidBrush(cellColor))
                            g.FillPath(cb, cp);

                        if (r == _hoverDia && h == _hoverHora)
                        {
                            using (GraphicsPath cp = UITheme.CreateRoundedPath(cr, 4))
                            using (Pen hp = new Pen(UITheme.AccentColor, 1.8f))
                                g.DrawPath(hp, cp);
                        }

                        if (r == 6 && c % 2 == 0)
                        {
                            TextRenderer.DrawText(g, h.ToString("00") + "h", fLbl,
                                new Rectangle((int)(area.X + c * cw) - 4, area.Bottom + 3, (int)cw + 8, 16),
                                UITheme.TextMuted, TextFormatFlags.HorizontalCenter);
                        }
                    }
                }
            }

            if (_hoverDia >= 0 && _hoverHora >= HoraIni)
            {
                CeldaHeatmap cell;
                map.TryGetValue(_hoverDia * 100 + _hoverHora, out cell);
                decimal v = cell != null ? cell.Total : 0m;
                int cnt = cell != null ? cell.Cantidad : 0;
                string txt = string.Format("{0} {1:00}:00 → ${2:N0} ({3} ventas)", _dias[_hoverDia], _hoverHora, v, cnt);
                using (Font ft = new Font("Segoe UI", 8.2f, FontStyle.Bold))
                {
                    Size sz = TextRenderer.MeasureText(g, txt, ft);
                    Rectangle box = new Rectangle(Width - sz.Width - 26, 10, sz.Width + 14, 22);
                    Color tipBg = ThemeEngine.IsLight ? Color.FromArgb(15, 23, 42) : Color.FromArgb(30, 41, 59);
                    using (GraphicsPath bp = UITheme.CreateRoundedPath(box, 6))
                    using (SolidBrush bb = new SolidBrush(tipBg))
                        g.FillPath(bb, bp);
                    TextRenderer.DrawText(g, txt, ft, box, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }
    }

    // =========================================================================
    // BARRAS HORIZONTALES ANIMADAS (TOP PRODUCTOS / CATEGORÍAS)
    // =========================================================================
    public class HorizontalBarChartControl : Panel
    {
        private List<BarChartItem> _items = new List<BarChartItem>();
        private float _anim = 0f;
        private Timer _timer;
        private string _titulo = "Top Productos";

        public HorizontalBarChartControl()
        {
            this.BackColor = UITheme.PanelBackground;
            UITheme.SetDoubleBuffered(this, true);
            _timer = new Timer { Interval = 16 };
            _timer.Tick += (s, e) =>
            {
                _anim = Math.Min(1f, _anim + 0.07f);
                Invalidate();
                if (_anim >= 1f) _timer.Stop();
            };
        }

        public void SetData(List<BarChartItem> items, string titulo = null)
        {
            _items = items ?? new List<BarChartItem>();
            if (!string.IsNullOrEmpty(titulo)) _titulo = titulo;
            _anim = 0.05f;
            _timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath card = UITheme.CreateRoundedPath(new Rectangle(1, 1, Width - 3, Height - 3), 12))
            using (SolidBrush br = new SolidBrush(UITheme.PanelBackground))
            using (Pen pen = new Pen(UITheme.BorderColor, 1f))
            {
                g.FillPath(br, card);
                g.DrawPath(pen, card);
            }

            using (Font ft = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, _titulo, ft, new Rectangle(16, 10, Width - 32, 22), UITheme.TextPrimary);

            if (_items.Count == 0)
            {
                using (Font fe = new Font("Segoe UI", 9.5f))
                    TextRenderer.DrawText(g, "Sin datos en este período", fe, ClientRectangle, UITheme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            decimal max = Math.Max(1m, _items.Max(i => i.Value));
            int y = 42;
            int rowH = Math.Min(38, Math.Max(28, (Height - 52) / Math.Max(1, _items.Count)));
            int barW = Math.Max(60, Width - 36);

            using (Font fName = new Font("Segoe UI", 8.6f, FontStyle.Bold))
            using (Font fVal = new Font("Segoe UI", 8.4f, FontStyle.Regular))
            {
                foreach (var it in _items)
                {
                    if (y + rowH > Height - 6) break;
                    TextRenderer.DrawText(g, it.Label, fName, new Rectangle(16, y, barW - 95, 17), UITheme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                    string valTxt = "$" + it.Value.ToString("N0");
                    TextRenderer.DrawText(g, valTxt, fName, new Rectangle(Width - 110, y, 94, 17), UITheme.TextPrimary, TextFormatFlags.Right);

                    Rectangle track = new Rectangle(16, y + 19, barW, 8);
                    using (GraphicsPath tp = UITheme.CreateRoundedPath(track, 4))
                    using (SolidBrush tb = new SolidBrush(UITheme.LightPanel))
                        g.FillPath(tb, tp);

                    int w = (int)(barW * (double)(it.Value / max) * _anim);
                    if (w > 4)
                    {
                        Rectangle fill = new Rectangle(track.X, track.Y, w, track.Height);
                        Color c = it.Color == Color.Empty ? UITheme.PrimaryColor : it.Color;
                        using (GraphicsPath fp = UITheme.CreateRoundedPath(fill, 4))
                        using (LinearGradientBrush gb = new LinearGradientBrush(fill, c, UITheme.AccentColor, LinearGradientMode.Horizontal))
                            g.FillPath(gb, fp);
                    }
                    y += rowH;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
