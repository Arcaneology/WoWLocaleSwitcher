using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace WoWLocaleSwitcher
{
    public static class Theme
    {
        public static readonly Color BgWindow     = Color.FromArgb(10, 19, 30);
        public static readonly Color BgCard       = Color.FromArgb(19, 33, 48);
        public static readonly Color BorderCard   = Color.FromArgb(45, 64, 81);
        public static readonly Color TextPrimary  = Color.FromArgb(241, 245, 249);
        public static readonly Color TextMuted    = Color.FromArgb(175, 193, 208);
        public static readonly Color TextDim      = Color.FromArgb(145, 167, 186);

        public static readonly Color AccentBlue   = Color.FromArgb(55, 95, 125);
        public static readonly Color AccentBlueH  = Color.FromArgb(20, 134, 240);
        public static readonly Color AccentBlueP  = Color.FromArgb(0, 96, 186);

        public static readonly Color AccentGreen  = Color.FromArgb(28, 138, 92);
        public static readonly Color AccentGreenH = Color.FromArgb(36, 160, 108);
        public static readonly Color AccentGreenP = Color.FromArgb(22, 114, 76);

        public static readonly Color SoftBtnBg    = Color.FromArgb(33, 51, 70);
        public static readonly Color SoftBtnBgH   = Color.FromArgb(46, 58, 79);
        public static readonly Color SoftBtnBgP   = Color.FromArgb(28, 36, 50);
        public static readonly Color SoftBtnBdr   = Color.FromArgb(54, 68, 92);

        public static readonly Color BadgeOkBg    = Color.FromArgb(23, 61, 61);
        public static readonly Color BadgeOkFg    = Color.FromArgb(118, 222, 190);
        public static readonly Color BadgeWarnBg  = Color.FromArgb(78, 56, 20);
        public static readonly Color BadgeWarnFg  = Color.FromArgb(252, 211, 77);
        public static readonly Color BadgeInfoBg  = Color.FromArgb(32, 57, 81);
        public static readonly Color BadgeInfoFg  = Color.FromArgb(151, 206, 252);
        public static readonly Color BadgeGrayBg  = Color.FromArgb(38, 46, 61);
        public static readonly Color BadgeGrayFg  = Color.FromArgb(156, 168, 188);

        public static GraphicsPath CreateRoundRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class LocaleOptionItem
    {
        public string Code;
        public string Name;
        public bool Installed;

        public LocaleOptionItem(string code, string name, bool installed)
        {
            Code = code;
            Name = name;
            Installed = installed;
        }

        public override string ToString()
        {
            return Installed
                ? string.Format("✓ {0} ({1})", Name, Code)
                : string.Format("↓ {0} ({1}) [自动下载]", Name, Code);
        }
    }

    public class RoundedCardPanel : Panel
    {
        public int CornerRadius = 10;
        public Color FillColor = Theme.BgCard;
        public Color BorderColor = Theme.BorderCard;

        public RoundedCardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgWindow;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.CreateRoundRect(rect, CornerRadius))
            using (SolidBrush br = new SolidBrush(FillColor))
            using (Pen pen = new Pen(BorderColor, 1f))
            {
                e.Graphics.FillPath(br, path);
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    public class ActionCardButton : Control
    {
        public string TitleText = "";
        public string SubText = "";
        public Color BaseColor = Theme.AccentBlue;
        public Color HoverColor = Theme.AccentBlueH;
        public Color PressColor = Theme.AccentBlueP;
        public bool UseCustomDisabledStyle = false;
        public Color DisabledBgColor = Color.FromArgb(44, 52, 66);
        public Color DisabledTitleColor = Color.FromArgb(130, 140, 155);
        public Color DisabledSubColor = Color.FromArgb(105, 115, 130);
        public int CornerRadius = 9;

        private bool _hover = false;
        private bool _pressed = false;

        public ActionCardButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 11.8f, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }
        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color bg = !Enabled
                ? (UseCustomDisabledStyle ? DisabledBgColor : Color.FromArgb(44, 52, 66))
                : (_pressed ? PressColor : (_hover ? HoverColor : BaseColor));

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.CreateRoundRect(rect, CornerRadius))
            using (Brush br = new LinearGradientBrush(rect, Enabled ? ControlPaint.Light(bg, .28f) : bg, bg, 90f))
            {
                e.Graphics.FillPath(br, path);
                if (Enabled && _hover && !_pressed)
                {
                    using (Pen hi = new Pen(Color.FromArgb(75, 255, 255, 255), 1f))
                        e.Graphics.DrawPath(hi, path);
                }
            }

            Color titleColor = Enabled
                ? Theme.BgWindow
                : (UseCustomDisabledStyle ? DisabledTitleColor : Color.FromArgb(130, 140, 155));
            Color subColor = Enabled
                ? Color.FromArgb(71, 49, 26)
                : (UseCustomDisabledStyle ? DisabledSubColor : Color.FromArgb(105, 115, 130));

            int titleH = (int)(Height * 0.56);
            Rectangle titleRect = new Rectangle(10, 5, Width - 20, titleH - 3);
            Rectangle subRect   = new Rectangle(10, titleH - 1, Width - 20, Height - titleH - 4);

            TextRenderer.DrawText(e.Graphics, TitleText, Font, titleRect, titleColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            using (Font subFont = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular))
            {
                TextRenderer.DrawText(e.Graphics, SubText, subFont, subRect, subColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    public class SoftButton : Control
    {
        public int CornerRadius = 6;
        private bool _hover = false;
        private bool _pressed = false;

        public SoftButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Regular);
            ForeColor = Theme.TextPrimary;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = !Enabled
                ? Color.FromArgb(30, 36, 48)
                : (_pressed ? Theme.SoftBtnBgP : (_hover ? Theme.SoftBtnBgH : Theme.SoftBtnBg));
            Color fg = Enabled ? ForeColor : Theme.TextDim;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.CreateRoundRect(rect, CornerRadius))
            using (SolidBrush br = new SolidBrush(bg))
            using (Pen pen = new Pen(Theme.SoftBtnBdr, 1f))
            {
                e.Graphics.FillPath(br, path);
                e.Graphics.DrawPath(pen, path);
            }

            TextRenderer.DrawText(e.Graphics, Text, Font, rect, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public class PresetChip : Control
    {
        public bool Active = false;
        public string PresetText = "";
        public string PresetAudio = "";
        private bool _hover = false;

        public PresetChip(string label, string textLoc, string audioLoc)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Text = label;
            PresetText = textLoc;
            PresetAudio = audioLoc;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 9.3f, FontStyle.Regular);
            BackColor = Theme.BgCard;
            Size = new Size(115, 34);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = Active
                ? Color.FromArgb(66, 53, 36)
                : (_hover ? Theme.SoftBtnBgH : Color.FromArgb(26, 42, 59));
            Color border = Active
                ? Color.FromArgb(239, 191, 107)
                : Theme.SoftBtnBdr;
            Color fg = Active
                ? Color.FromArgb(255, 218, 147)
                : (_hover ? Theme.TextPrimary : Theme.TextMuted);

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.CreateRoundRect(rect, 6))
            using (SolidBrush br = new SolidBrush(bg))
            using (Pen pen = new Pen(border, 1f))
            {
                e.Graphics.FillPath(br, path);
                e.Graphics.DrawPath(pen, path);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, rect, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    public class StatusBadge : Control
    {
        public Color PillBg = Theme.BadgeGrayBg;
        public Color PillFg = Theme.BadgeGrayFg;

        public StatusBadge(string text, Color bg, Color fg)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = text;
            PillBg = bg;
            PillFg = fg;
            Font = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Regular);
            BackColor = Theme.BgCard;
            Margin = new Padding(0, 0, 7, 6);
            RecalcSize();
        }

        public void RecalcSize()
        {
            Size sz = TextRenderer.MeasureText(Text, Font);
            Size = new Size(sz.Width + 14, Math.Max(24, sz.Height + 5));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.CreateRoundRect(rect, 6))
            using (SolidBrush br = new SolidBrush(PillBg))
            {
                e.Graphics.FillPath(br, path);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, rect, PillFg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class NightCombo : ComboBox
    {
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 15 && m.Msg != 792 && m.Msg != 791) return;
            if (Width < 30 || Height < 5) return;
            using (Graphics g = m.Msg == 15 ? CreateGraphics() : Graphics.FromHdc(m.WParam))
            using (var fill = new SolidBrush(BackColor))
            using (var border = new Pen(Focused ? Theme.BadgeInfoFg : Theme.SoftBtnBdr))
            using (var arrow = new Pen(Theme.TextMuted, 1.5f))
            {
                int w = SystemInformation.VerticalScrollBarWidth + 4;
                g.FillRectangle(fill, Width-w,0,w,Height);
                using (var edge = new Pen(BackColor,3))
                    g.DrawRectangle(edge,1,1,Width-3,Height-3);
                g.DrawRectangle(border,0,0,Width-1,Height-1);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int x = Width-w/2-1, y = Height/2;
                g.DrawLines(arrow,new Point[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
            }
        }
    }

    public class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private AppSettings _settings;
        private List<WowClientInfo> _clients = new List<WowClientInfo>();
        private bool _busy = false;
        private bool _suppressLocaleEvent = false;
        private bool _bnetRunning = false;
        private bool _clientRunning = false;
        private int _pollInFlight = 0;

        // 未启动战网时的 10 秒倒数状态
        private System.Windows.Forms.Timer _pollTimer;
        private System.Windows.Forms.Timer _countdownTimer;
        private bool _countingDown = false;
        private int _countdownSec = 0;
        private WowClientInfo _pendingClient = null;
        private string _pendingTextLoc = null;
        private string _pendingAudioLoc = null;
        private bool _pendingEnsureVoice = true;
        private bool _pendingCloseAfter = false;

        private StatusBadge _bnetBadge;
        private ComboBox _cmbClients;
        private Label _lblPath;
        private FlowLayoutPanel _badgeFlow;
        private FlowLayoutPanel _textLocaleFlow;
        private FlowLayoutPanel _speechLocaleFlow;
        private Label _lblWarnHint;
        private LinkLabel _lnkGuide;

        private List<PresetChip> _presetChips = new List<PresetChip>();
        private ComboBox _cmbTextLocale;
        private ComboBox _cmbAudioLocale;
        private Label _lblComboHint;
        private ActionCardButton _btnLaunch;

        private CheckBox _chkVoice;
        private CheckBox _chkAutoClose;
        private SoftButton _btnBrowse;
        private SoftButton _btnRefresh;
        private SoftButton _btnShortcut;
        private SoftButton _btnHelp;
        private Label _lblStatus;
        private ToolTip _tooltip;

        public MainForm()
        {
            _settings = AppSettings.Load();
            InitializeUi();
            InitTimers();
            LoadClients();
            RefreshLiveProcessStatesSync();
        }

        private void InitTimers()
        {
            _pollTimer = new System.Windows.Forms.Timer();
            _pollTimer.Interval = 1500;
            _pollTimer.Tick += delegate { PollLiveStatesAsync(); };
            _pollTimer.Start();

            _countdownTimer = new System.Windows.Forms.Timer();
            _countdownTimer.Interval = 1000;
            _countdownTimer.Tick += delegate { OnCountdownTick(); };
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_pollTimer != null) { _pollTimer.Stop(); _pollTimer.Dispose(); }
            if (_countdownTimer != null) { _countdownTimer.Stop(); _countdownTimer.Dispose(); }
            base.OnFormClosed(e);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
                DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
            }
            catch { }
        }

        private void DrawSky(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Control panel = (Control)sender;
            g.ScaleTransform(panel.Width / 560f, panel.Height / 86f);
            Rectangle r = new Rectangle(0,0,560,86);
            using (var b = new LinearGradientBrush(r, Color.FromArgb(13,28,51), Color.FromArgb(62,119,147), 90f))
                g.FillRectangle(b,r);
            Random rng = new Random(12);
            for (int i=0;i<86;i++)
                g.FillEllipse(Brushes.LightSteelBlue,rng.Next(560),rng.Next(56),1.3f,1.3f);
            for (int i=46;i>14;i--)
                using(var b = new SolidBrush(Color.FromArgb(4,255,219,157)))
                    g.FillEllipse(b,438-i,35-i,i*2,i*2);
            g.FillEllipse(Brushes.BlanchedAlmond,421,18,34,34);
            for(int layer=0;layer<3;layer++)
            {
                using(var b = new SolidBrush(new Color[]{ Color.FromArgb(43,77,103), Color.FromArgb(24,49,72), Theme.BgWindow }[layer]))
                {
                    int y=56;
                    for(int x=0;x<560;x+=40)
                    {
                        int next=layer==2 ? rng.Next(61,85) : rng.Next(23,62)+layer*13;
                        g.FillPolygon(b,new Point[]{new Point(x,y),new Point(x+22,(y+next)/2+(layer==2 ? -1 : 5)),new Point(x+40,next),new Point(x+40,90),new Point(x,90)});
                        if(layer==2)
                            for(int j=0;j<40;j+=3)
                            {
                                int h=rng.Next(5,19), top=y+(next-y)*j/40-h;
                                for(int k=0;k<3;k++){
                                    int w=2+k, t=top+k*h/4;
                                    g.FillPolygon(b,new Point[]{new Point(x+j,t),new Point(x+j-w,t+h/2+2),new Point(x+j+w,t+h/2+2)});
                                }
                            }
                        y=next;
                    }
                }
            }
            using(var b = new LinearGradientBrush(new Rectangle(0,0,350,86),Theme.BgWindow,Color.Transparent,0f))
                g.FillRectangle(b,0,0,349,86);
            using(var f = new Font("Microsoft YaHei UI",22,FontStyle.Bold,GraphicsUnit.Pixel))
                g.DrawString("魔兽世界语言切换器",f,Brushes.BlanchedAlmond,21,15);
            using(var f = new Font("Segoe UI",11,FontStyle.Bold,GraphicsUnit.Pixel))
                g.DrawString("W O W    /    L O C A L E   S W I T C H E R",f,Brushes.LightSteelBlue,24,49);
        }

        private void InitializeUi()
        {
            Text = "魔兽世界语言切换器 v1.2.0";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Theme.BgWindow;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 658);

            try
            {
                Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) Icon = appIcon;
            }
            catch { }

            _tooltip = new ToolTip();
            Panel sky = new Panel();
            sky.Size = new Size(560, 86);
            sky.Paint += DrawSky;
            Controls.Add(sky);
            _bnetBadge = new StatusBadge("● 检测战网中", Theme.BadgeGrayBg, Theme.BadgeGrayFg);
            _bnetBadge.Location = new Point(398, 9);
            _btnHelp = new SoftButton();
            _btnHelp.Text = "使用说明";
            _btnHelp.Size = new Size(80, 32);
            _btnHelp.Location = new Point(458, 582);
            _btnHelp.Click += delegate { ShowHelpDialog(); };
            Controls.Add(_btnHelp);
            RoundedCardPanel cardClient = new RoundedCardPanel();
            cardClient.Location = new Point(22, 86);
            cardClient.Size = new Size(516, 206);
            Controls.Add(cardClient);
            cardClient.Controls.Add(_bnetBadge);
            Label lblSec1 = new Label();
            lblSec1.Text = "游戏客户端";

            lblSec1.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            lblSec1.ForeColor = Color.FromArgb(246, 209, 149);
            lblSec1.BackColor = Theme.BgCard;
            lblSec1.AutoSize = true;
            lblSec1.Location = new Point(16, 12);
            cardClient.Controls.Add(lblSec1);

            _cmbClients = CreateDarkComboBox(new Point(16, 35), new Size(318, 30));
            _cmbClients.DrawItem += delegate(object s, DrawItemEventArgs de)
            {
                if (de.Index < 0) return;
                bool selected = ((de.State & DrawItemState.Selected) == DrawItemState.Selected);
                Color bg = selected ? Theme.AccentBlue : Color.FromArgb(33, 51, 70);
                using (SolidBrush br = new SolidBrush(bg))
                    de.Graphics.FillRectangle(br, de.Bounds);
                string txt = _cmbClients.Items[de.Index].ToString();
                Rectangle tr = new Rectangle(de.Bounds.X + 8, de.Bounds.Y, de.Bounds.Width - 12, de.Bounds.Height);
                TextRenderer.DrawText(de.Graphics, txt, _cmbClients.Font, tr, Color.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            _cmbClients.SelectedIndexChanged += delegate { OnClientSelected(); };
            cardClient.Controls.Add(_cmbClients);

            _btnBrowse = new SoftButton();
            _btnBrowse.Text = "浏览目录";
            _btnBrowse.Size = new Size(80, 30);
            _btnBrowse.Location = new Point(342, 35);
            _btnBrowse.Click += delegate { BrowseFolder(); };
            cardClient.Controls.Add(_btnBrowse);

            _btnRefresh = new SoftButton();
            _btnRefresh.Text = "刷新";
            _btnRefresh.Size = new Size(68, 30);
            _btnRefresh.Location = new Point(430, 35);
            _btnRefresh.Click += delegate { LoadClients(); };
            cardClient.Controls.Add(_btnRefresh);

            _lblPath = new Label();
            _lblPath.Text = "路径：未检测到客户端";
            _lblPath.Font = new Font("Microsoft YaHei UI", 8.1f, FontStyle.Regular);
            _lblPath.ForeColor = Theme.TextDim;
            _lblPath.BackColor = Theme.BgCard;
            _lblPath.AutoEllipsis = true;
            _lblPath.Location = new Point(16, 69);
            _lblPath.Size = new Size(482, 17);
            cardClient.Controls.Add(_lblPath);

            // 基础信息行（版本、区服分支、当前注册表配置）
            _badgeFlow = new FlowLayoutPanel();
            _badgeFlow.BackColor = Theme.BgCard;
            _badgeFlow.Location = new Point(16, 91);
            _badgeFlow.Size = new Size(484, 26);
            _badgeFlow.WrapContents = false;
            _badgeFlow.Margin = new Padding(0);
            _badgeFlow.Padding = new Padding(0);
            cardClient.Controls.Add(_badgeFlow);

            // 界面文字资源就绪行
            Label lblTextReady = new Label();
            lblTextReady.Text = "本地文字";
            lblTextReady.Font = new Font("Microsoft YaHei UI", 8.3f, FontStyle.Bold);
            lblTextReady.ForeColor = Theme.TextMuted;
            lblTextReady.BackColor = Theme.BgCard;
            lblTextReady.Location = new Point(16, 124);
            lblTextReady.Size = new Size(64, 22);
            lblTextReady.TextAlign = ContentAlignment.MiddleLeft;
            cardClient.Controls.Add(lblTextReady);

            _textLocaleFlow = new FlowLayoutPanel();
            _textLocaleFlow.BackColor = Theme.BgCard;
            _textLocaleFlow.Location = new Point(82, 122);
            _textLocaleFlow.Size = new Size(420, 26);
            _textLocaleFlow.WrapContents = false;
            _textLocaleFlow.Margin = new Padding(0);
            _textLocaleFlow.Padding = new Padding(0);
            cardClient.Controls.Add(_textLocaleFlow);

            // 语音资源就绪行
            Label lblSpeechReady = new Label();
            lblSpeechReady.Text = "本地语音";
            lblSpeechReady.Font = new Font("Microsoft YaHei UI", 8.3f, FontStyle.Bold);
            lblSpeechReady.ForeColor = Theme.TextMuted;
            lblSpeechReady.BackColor = Theme.BgCard;
            lblSpeechReady.Location = new Point(16, 153);
            lblSpeechReady.Size = new Size(64, 22);
            lblSpeechReady.TextAlign = ContentAlignment.MiddleLeft;
            cardClient.Controls.Add(lblSpeechReady);

            _speechLocaleFlow = new FlowLayoutPanel();
            _speechLocaleFlow.BackColor = Theme.BgCard;
            _speechLocaleFlow.Location = new Point(82, 151);
            _speechLocaleFlow.Size = new Size(420, 26);
            _speechLocaleFlow.WrapContents = false;
            _speechLocaleFlow.Margin = new Padding(0);
            _speechLocaleFlow.Padding = new Padding(0);
            cardClient.Controls.Add(_speechLocaleFlow);

            _lblWarnHint = new Label();
            _lblWarnHint.Text = "";
            _lblWarnHint.Font = new Font("Microsoft YaHei UI", 8.1f, FontStyle.Regular);
            _lblWarnHint.ForeColor = Theme.BadgeWarnFg;
            _lblWarnHint.BackColor = Theme.BgCard;
            _lblWarnHint.AutoSize = true;
            _lblWarnHint.Location = new Point(16, 182);
            cardClient.Controls.Add(_lblWarnHint);

            _lnkGuide = new LinkLabel();
            _lnkGuide.Text = "常见问题";
            _lnkGuide.Font = new Font("Microsoft YaHei UI", 8.1f, FontStyle.Regular);
            _lnkGuide.BackColor = Theme.BgCard;
            _lnkGuide.LinkColor = Theme.BadgeInfoFg;
            _lnkGuide.ActiveLinkColor = Color.White;
            _lnkGuide.AutoSize = true;
            _lnkGuide.Location = new Point(444, 182);
            _lnkGuide.Visible = true;
            _lnkGuide.Click += delegate { ShowHelpDialog(); };
            cardClient.Controls.Add(_lnkGuide);

            // ------------------------------------------------ Card 2: Free Locale Mix & Launch
            RoundedCardPanel cardLang = new RoundedCardPanel();
            cardLang.Location = new Point(22, 304);
            cardLang.Size = new Size(516, 264);
            Controls.Add(cardLang);

            Label lblSec2 = new Label();
            lblSec2.Text = "语言预设";
            lblSec2.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            lblSec2.ForeColor = Color.FromArgb(246, 209, 149);
            lblSec2.BackColor = Theme.BgCard;
            lblSec2.AutoSize = true;
            lblSec2.Location = new Point(16, 12);
            cardLang.Controls.Add(lblSec2);

            // 快捷预设胶囊条
            string[][] presets = new string[][]
            {
                new string[] { "全中文",   "zhCN", "zhCN" },
                new string[] { "中字英配", "zhCN", "enUS" },
                new string[] { "全英文",   "enUS", "enUS" },
                new string[] { "繁体中文", "zhTW", "zhTW" }
            };
            int chipX = 16;
            for (int i = 0; i < presets.Length; i++)
            {
                string tLoc = presets[i][1];
                string aLoc = presets[i][2];
                PresetChip chip = new PresetChip(presets[i][0], tLoc, aLoc);
                chip.Location = new Point(chipX, 38);
                chip.Click += delegate { ApplyPreset(tLoc, aLoc); };
                _presetChips.Add(chip);
                cardLang.Controls.Add(chip);
                chipX += 123;
            }

            // 左右独立下拉框：界面文本 & 游戏语音
            Label lblTextCap = new Label();
            lblTextCap.Text = "界面文字";
            lblTextCap.Font = new Font("Microsoft YaHei UI", 8.4f, FontStyle.Regular);
            lblTextCap.ForeColor = Theme.TextMuted;
            lblTextCap.BackColor = Theme.BgCard;
            lblTextCap.AutoSize = true;
            lblTextCap.Location = new Point(16, 85);
            cardLang.Controls.Add(lblTextCap);

            _cmbTextLocale = CreateDarkComboBox(new Point(16, 106), new Size(236, 30));
            _cmbTextLocale.DrawItem += DrawLocaleComboItem;
            _cmbTextLocale.SelectedIndexChanged += delegate { OnLocaleSelectionChanged(); };
            cardLang.Controls.Add(_cmbTextLocale);

            Label lblAudioCap = new Label();
            lblAudioCap.Text = "游戏语音";
            lblAudioCap.Font = new Font("Microsoft YaHei UI", 8.4f, FontStyle.Regular);
            lblAudioCap.ForeColor = Theme.TextMuted;
            lblAudioCap.BackColor = Theme.BgCard;
            lblAudioCap.AutoSize = true;
            lblAudioCap.Location = new Point(264, 85);
            cardLang.Controls.Add(lblAudioCap);

            _cmbAudioLocale = CreateDarkComboBox(new Point(264, 106), new Size(236, 30));
            _cmbAudioLocale.DrawItem += DrawLocaleComboItem;
            _cmbAudioLocale.SelectedIndexChanged += delegate { OnLocaleSelectionChanged(); };
            cardLang.Controls.Add(_cmbAudioLocale);

            _lblComboHint = new Label();
            _lblComboHint.Text = "";
            _lblComboHint.Font = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Regular);
            _lblComboHint.ForeColor = Theme.BadgeOkFg;
            _lblComboHint.BackColor = Theme.BgCard;
            _lblComboHint.AutoEllipsis = true;
            _lblComboHint.Location = new Point(16, 145);
            _lblComboHint.Size = new Size(484, 33);
            cardLang.Controls.Add(_lblComboHint);

            _btnLaunch = new ActionCardButton();
            _btnLaunch.TitleText = "切换并启动游戏";
            _btnLaunch.SubText = "";
            _btnLaunch.Location = new Point(16, 180);
            _btnLaunch.Size = new Size(484, 68);
            _btnLaunch.Click += delegate { StartSwitchFromSelection(); };
            cardLang.Controls.Add(_btnLaunch);

            // ------------------------------------------------ Bottom Options & Shortcut
            _chkVoice = new CheckBox();
            _chkVoice.Text = "启动时开启对话与表情语音";
            _chkVoice.Checked = _settings.EnsureVoice;
            _chkVoice.ForeColor = Theme.TextPrimary;
            _chkVoice.BackColor = Theme.BgWindow;
            _chkVoice.AutoSize = true;
            _chkVoice.Location = new Point(24, 573);
            _chkVoice.CheckedChanged += delegate
            {
                _settings.EnsureVoice = _chkVoice.Checked;
                _settings.Save();
            };
            Controls.Add(_chkVoice);

            _chkAutoClose = new CheckBox();
            _chkAutoClose.Text = "游戏启动后关闭此窗口";
            _chkAutoClose.Checked = _settings.CloseAfterLaunch;
            _chkAutoClose.ForeColor = Theme.TextMuted;
            _chkAutoClose.BackColor = Theme.BgWindow;
            _chkAutoClose.AutoSize = true;
            _chkAutoClose.Location = new Point(24, 599);
            _chkAutoClose.CheckedChanged += delegate
            {
                _settings.CloseAfterLaunch = _chkAutoClose.Checked;
                _settings.Save();
            };
            Controls.Add(_chkAutoClose);

            _btnShortcut = new SoftButton();
            _btnShortcut.Text = "生成桌面快捷方式 ▾";
            _btnShortcut.Size = new Size(162, 32);
            _btnShortcut.Location = new Point(284, 582);
            _btnShortcut.Click += delegate { ShowShortcutMenu(); };
            Controls.Add(_btnShortcut);

            // ------------------------------------------------ Status Bar
            Panel sep = new Panel();
            sep.BackColor = Theme.BorderCard;
            sep.Location = new Point(0, 624);
            sep.Size = new Size(560, 1);
            Controls.Add(sep);

            _lblStatus = new Label();
            _lblStatus.Text = "就绪";
            _lblStatus.Font = new Font("Microsoft YaHei UI", 8.4f, FontStyle.Regular);
            _lblStatus.ForeColor = Theme.TextMuted;
            _lblStatus.BackColor = Color.FromArgb(14, 18, 26);
            _lblStatus.Location = new Point(0, 625);
            _lblStatus.Size = new Size(560, 33);
            _lblStatus.Padding = new Padding(22, 0, 16, 0);
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(_lblStatus);
        }

        private ComboBox CreateDarkComboBox(Point loc, Size size)
        {
            ComboBox cb = new NightCombo();
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.DrawMode = DrawMode.OwnerDrawFixed;
            cb.ItemHeight = 26;
            cb.FlatStyle = FlatStyle.Flat;
            cb.BackColor = Color.FromArgb(33, 51, 70);
            cb.ForeColor = Theme.TextPrimary;
            cb.Font = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Regular);
            cb.Location = loc;
            cb.Size = size;
            return cb;
        }

        private void DrawLocaleComboItem(object sender, DrawItemEventArgs de)
        {
            ComboBox cb = sender as ComboBox;
            if (cb == null || de.Index < 0) return;

            bool selected = ((de.State & DrawItemState.Selected) == DrawItemState.Selected);
            Color bg = selected ? Theme.AccentBlue : Color.FromArgb(33, 51, 70);
            using (SolidBrush br = new SolidBrush(bg))
                de.Graphics.FillRectangle(br, de.Bounds);

            LocaleOptionItem item = cb.Items[de.Index] as LocaleOptionItem;
            string txt = (item != null) ? item.ToString() : cb.Items[de.Index].ToString();
            Color fg = selected
                ? Color.White
                : ((item != null && item.Installed) ? Theme.BadgeOkFg : Theme.TextMuted);

            Rectangle tr = new Rectangle(de.Bounds.X + 8, de.Bounds.Y, de.Bounds.Width - 12, de.Bounds.Height);
            TextRenderer.DrawText(de.Graphics, txt, cb.Font, tr, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void SetStatus(string msg)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(SetStatus), msg);
                return;
            }
            _lblStatus.Text = msg;
        }

        private void SetBusy(bool busy)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<bool>(SetBusy), busy);
                return;
            }
            _busy = busy;
            bool locked = _busy || _countingDown;
            bool hasClient = (_cmbClients.SelectedItem is WowClientInfo);
            _cmbClients.Enabled = !locked;
            _btnBrowse.Enabled = !locked;
            _btnRefresh.Enabled = !locked;
            _cmbTextLocale.Enabled = !locked && hasClient;
            _cmbAudioLocale.Enabled = !locked && hasClient;
            _btnShortcut.Enabled = !locked && hasClient;
            for (int i = 0; i < _presetChips.Count; i++)
                _presetChips[i].Enabled = !locked && hasClient;

            UpdateLaunchButtonState();
        }

        private void UpdateBnetBadgeUi()
        {
            if (_bnetRunning)
            {
                _bnetBadge.Text = "● 战网已启动";
                _bnetBadge.PillBg = Theme.BadgeOkBg;
                _bnetBadge.PillFg = Theme.BadgeOkFg;
            }
            else
            {
                _bnetBadge.Text = "● 战网未启动";
                _bnetBadge.PillBg = Theme.BadgeWarnBg;
                _bnetBadge.PillFg = Theme.BadgeWarnFg;
            }
            _bnetBadge.RecalcSize();
            _bnetBadge.Invalidate();
        }

        private void RefreshLiveProcessStatesSync()
        {
            WowClientInfo client = _cmbClients.SelectedItem as WowClientInfo;
            _bnetRunning = WowCore.IsBattleNetRunning();
            _clientRunning = (client != null) && WowCore.IsClientRunning(client.ExePath);
            UpdateBnetBadgeUi();
            UpdateLaunchButtonState();
        }

        private void PollLiveStatesAsync()
        {
            if (IsDisposed) return;
            if (Interlocked.CompareExchange(ref _pollInFlight, 1, 0) != 0) return;

            WowClientInfo client = _cmbClients.SelectedItem as WowClientInfo;
            string exePath = (client != null) ? client.ExePath : null;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    bool bnetNow = WowCore.IsBattleNetRunning();
                    bool gameNow = !string.IsNullOrEmpty(exePath) && WowCore.IsClientRunning(exePath);

                    if (!IsDisposed)
                    {
                        BeginInvoke(new Action(delegate
                        {
                            if (IsDisposed) return;
                            bool bnetChanged = (_bnetRunning != bnetNow);
                            bool gameChanged = (_clientRunning != gameNow);
                            _bnetRunning = bnetNow;
                            _clientRunning = gameNow;
                            if (bnetChanged) UpdateBnetBadgeUi();
                            if (gameChanged) UpdateLaunchButtonState();
                        }));
                    }
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref _pollInFlight, 0);
                }
            });
        }

        private void UpdateLaunchButtonState()
        {
            WowClientInfo client = _cmbClients.SelectedItem as WowClientInfo;
            string tLoc = GetSelectedLocaleCode(_cmbTextLocale);
            string aLoc = GetSelectedLocaleCode(_cmbAudioLocale);

            if (_countingDown)
            {
                _btnLaunch.UseCustomDisabledStyle = true;
                _btnLaunch.DisabledBgColor = Color.FromArgb(30, 64, 112);
                _btnLaunch.DisabledTitleColor = Color.White;
                _btnLaunch.DisabledSubColor = Color.FromArgb(255, 218, 147);
                _btnLaunch.TitleText = string.Format("正在启动战网，{0} 秒后启动游戏...", _countdownSec);
                _btnLaunch.SubText = "请等待国服战网就绪并完成登录（若未就绪将自动恢复）";
                _btnLaunch.Enabled = false;
                _btnLaunch.Invalidate();
                return;
            }

            if (_clientRunning && client != null)
            {
                _btnLaunch.UseCustomDisabledStyle = true;
                _btnLaunch.DisabledBgColor = Theme.AccentGreen;
                _btnLaunch.DisabledTitleColor = Color.White;
                _btnLaunch.DisabledSubColor = Color.FromArgb(209, 250, 229);
                _btnLaunch.TitleText = "游戏已启动";
                _btnLaunch.SubText = "当前版本正在运行，如需切换语言请先退出游戏";
                _btnLaunch.Enabled = false;
                _btnLaunch.Invalidate();
                return;
            }

            _btnLaunch.UseCustomDisabledStyle = false;
            bool hasClient = (client != null) && !string.IsNullOrEmpty(tLoc) && !string.IsNullOrEmpty(aLoc);
            _btnLaunch.Enabled = !_busy && hasClient;

            if (!hasClient)
            {
                _btnLaunch.TitleText = "切换并启动游戏";
                _btnLaunch.SubText = "请先选择有效的魔兽世界客户端";
                _btnLaunch.Invalidate();
                return;
            }
            _btnLaunch.TitleText = "启动游戏";
            _btnLaunch.SubText = WowCore.GetLocaleShortName(tLoc) + "界面   /   " + WowCore.GetLocaleShortName(aLoc) + "语音";
            _btnLaunch.BaseColor = Color.FromArgb(239, 187, 103);
            _btnLaunch.HoverColor = Color.FromArgb(255, 211, 132);
            _btnLaunch.PressColor = Color.FromArgb(210, 153, 76);

            _btnLaunch.Invalidate();
        }

        private void LoadClients()
        {
            _clients = WowCore.DiscoverClients(_settings.CustomRootDir);
            _cmbClients.Items.Clear();

            int selectIdx = -1;
            for (int i = 0; i < _clients.Count; i++)
            {
                _cmbClients.Items.Add(_clients[i]);
                if (!string.IsNullOrEmpty(_settings.LastExePath) &&
                    string.Equals(_clients[i].ExePath, _settings.LastExePath, StringComparison.OrdinalIgnoreCase))
                {
                    selectIdx = i;
                }
            }
            if (selectIdx < 0)
            {
                for (int i = 0; i < _clients.Count; i++)
                {
                    if (string.Equals(_clients[i].ProductUid, _settings.LastUid, StringComparison.OrdinalIgnoreCase))
                    {
                        selectIdx = i;
                        break;
                    }
                }
            }

            if (_clients.Count > 0)
            {
                _cmbClients.SelectedIndex = (selectIdx >= 0) ? selectIdx : 0;
                SetStatus(string.Format("就绪 · 已检测到 {0} 个客户端   ·   战网{1}",
                    _clients.Count,
                    WowCore.IsBattleNetRunning() ? "运行中" : "未运行"));
            }
            else
            {
                UpdateClientStatusView(null);
                PopulateLocaleDropdowns(null);
                SetStatus("未自动检测到魔兽世界客户端，请点击「浏览目录」手动选择 World of Warcraft 目录。");
            }
            SetBusy(false);
        }

        private void OnClientSelected()
        {
            WowClientInfo client = _cmbClients.SelectedItem as WowClientInfo;
            if (client != null)
            {
                _settings.LastUid = client.ProductUid;
                _settings.LastExePath = client.ExePath;
                _settings.Save();
            }
            UpdateClientStatusView(client);
            PopulateLocaleDropdowns(client);
            _clientRunning = (client != null) && WowCore.IsClientRunning(client.ExePath);
            SetBusy(_busy);
        }

        private void PopulateLocaleDropdowns(WowClientInfo client)
        {
            _suppressLocaleEvent = true;
            try
            {
                string wantText = GetSelectedLocaleCode(_cmbTextLocale);
                if (string.IsNullOrEmpty(wantText))
                    wantText = !string.IsNullOrEmpty(_settings.LastTextLocale) ? _settings.LastTextLocale : "zhCN";

                string wantAudio = GetSelectedLocaleCode(_cmbAudioLocale);
                if (string.IsNullOrEmpty(wantAudio))
                    wantAudio = !string.IsNullOrEmpty(_settings.LastAudioLocale) ? _settings.LastAudioLocale : wantText;

                FillSingleLocaleCombo(_cmbTextLocale, client, false, wantText);
                FillSingleLocaleCombo(_cmbAudioLocale, client, true, wantAudio);
            }
            finally
            {
                _suppressLocaleEvent = false;
            }
            UpdateComboUi();
        }

        private void FillSingleLocaleCombo(ComboBox cb, WowClientInfo client, bool isAudio, string selectCode)
        {
            cb.Items.Clear();
            List<LocaleOptionItem> installed = new List<LocaleOptionItem>();
            List<LocaleOptionItem> missing = new List<LocaleOptionItem>();

            for (int i = 0; i < WowCore.SupportedLocales.Length; i++)
            {
                LocaleDef def = WowCore.SupportedLocales[i];
                bool has = false;
                if (client != null)
                    has = isAudio ? client.HasSpeechLocale(def.Code) : client.HasTextLocale(def.Code);

                LocaleOptionItem opt = new LocaleOptionItem(def.Code, def.Name, has);
                if (has) installed.Add(opt);
                else missing.Add(opt);
            }

            // 兼容 .build.info 中可能出现但不在默认列表里的语言代码
            if (client != null)
            {
                List<string> extra = isAudio ? client.InstalledSpeechLocales : client.InstalledTextLocales;
                for (int i = 0; i < extra.Count; i++)
                {
                    if (WowCore.FindLocaleDef(extra[i]) == null)
                        installed.Add(new LocaleOptionItem(extra[i], extra[i], true));
                }
            }

            int pick = 0;
            int idx = 0;
            for (int i = 0; i < installed.Count; i++, idx++)
            {
                cb.Items.Add(installed[i]);
                if (string.Equals(installed[i].Code, selectCode, StringComparison.OrdinalIgnoreCase)) pick = idx;
            }
            for (int i = 0; i < missing.Count; i++, idx++)
            {
                cb.Items.Add(missing[i]);
                if (string.Equals(missing[i].Code, selectCode, StringComparison.OrdinalIgnoreCase)) pick = idx;
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = pick;
        }

        private string GetSelectedLocaleCode(ComboBox cb)
        {
            LocaleOptionItem item = cb.SelectedItem as LocaleOptionItem;
            return (item != null) ? item.Code : "";
        }

        private void SelectLocaleInCombo(ComboBox cb, string code)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                LocaleOptionItem item = cb.Items[i] as LocaleOptionItem;
                if (item != null && string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
        }

        private void ApplyPreset(string textLoc, string audioLoc)
        {
            _suppressLocaleEvent = true;
            try
            {
                SelectLocaleInCombo(_cmbTextLocale, textLoc);
                SelectLocaleInCombo(_cmbAudioLocale, audioLoc);
            }
            finally
            {
                _suppressLocaleEvent = false;
            }
            OnLocaleSelectionChanged();
        }

        private void OnLocaleSelectionChanged()
        {
            if (_suppressLocaleEvent) return;
            string tLoc = GetSelectedLocaleCode(_cmbTextLocale);
            string aLoc = GetSelectedLocaleCode(_cmbAudioLocale);
            if (!string.IsNullOrEmpty(tLoc)) _settings.LastTextLocale = tLoc;
            if (!string.IsNullOrEmpty(aLoc)) _settings.LastAudioLocale = aLoc;
            _settings.Save();
            UpdateComboUi();
        }

        private void UpdateComboUi()
        {
            string tLoc = GetSelectedLocaleCode(_cmbTextLocale);
            string aLoc = GetSelectedLocaleCode(_cmbAudioLocale);
            WowClientInfo client = _cmbClients.SelectedItem as WowClientInfo;

            for (int i = 0; i < _presetChips.Count; i++)
            {
                PresetChip c = _presetChips[i];
                bool isMatch = string.Equals(c.PresetText, tLoc, StringComparison.OrdinalIgnoreCase) &&
                               string.Equals(c.PresetAudio, aLoc, StringComparison.OrdinalIgnoreCase);
                if (c.Active != isMatch)
                {
                    c.Active = isMatch;
                    c.Invalidate();
                }
            }

            UpdateLaunchButtonState();

            if (string.IsNullOrEmpty(tLoc) || string.IsNullOrEmpty(aLoc))
            {
                _lblComboHint.Text = "";
                return;
            }

            // 组合有效性即时提示
            bool missingT = (client != null && !client.HasTextLocale(tLoc));
            bool missingA = (client != null && !client.HasSpeechLocale(aLoc));
            bool isEnTextNonEnAudio =
                (string.Equals(tLoc, "enUS", StringComparison.OrdinalIgnoreCase) || string.Equals(tLoc, "enGB", StringComparison.OrdinalIgnoreCase)) &&
                !(string.Equals(aLoc, "enUS", StringComparison.OrdinalIgnoreCase) || string.Equals(aLoc, "enGB", StringComparison.OrdinalIgnoreCase));

            if (missingA)
            {
                _lblComboHint.ForeColor = Theme.BadgeInfoFg;
                _lblComboHint.Text = "语音包待下载。首次进入游戏后退出，待战网下载完成再启动。";
            }
            else if (missingT)
            {
                _lblComboHint.ForeColor = Theme.BadgeInfoFg;
                _lblComboHint.Text = "语音已就绪，首次启动时将下载界面文字。";
            }
            else if (isEnTextNonEnAudio)
            {
                _lblComboHint.ForeColor = Theme.BadgeWarnFg;
                _lblComboHint.Text = "提示：英文界面搭配非英文语音时，部分客户端版本可能自动回退英文语音。";
            }
            else
            {
                _lblComboHint.ForeColor = Theme.BadgeOkFg;
                _lblComboHint.Text = "界面文字和语音已下载，可直接启动。";
            }
        }

        private void PopulateResourceRow(FlowLayoutPanel flow, List<string> locales, List<string> peerLocales)
        {
            flow.Controls.Clear();
            if (locales == null || locales.Count == 0)
            {
                flow.Controls.Add(new StatusBadge("暂无记录", Theme.BadgeGrayBg, Theme.BadgeGrayFg));
                return;
            }

            // 按 SupportedLocales 的熟悉顺序排序展示
            List<string> ordered = new List<string>();
            for (int i = 0; i < WowCore.SupportedLocales.Length; i++)
            {
                string code = WowCore.SupportedLocales[i].Code;
                if (locales.Contains(code)) ordered.Add(code);
            }
            for (int i = 0; i < locales.Count; i++)
            {
                if (!ordered.Contains(locales[i])) ordered.Add(locales[i]);
            }

            int showMax = Math.Min(5, ordered.Count);
            for (int i = 0; i < showMax; i++)
            {
                string loc = ordered[i];
                flow.Controls.Add(new StatusBadge(
                    WowCore.GetLocaleShortName(loc) + " ✓",
                    Theme.BadgeOkBg,
                    Theme.BadgeOkFg));
            }
            if (ordered.Count > showMax)
            {
                flow.Controls.Add(new StatusBadge(
                    "+" + (ordered.Count - showMax) + "项",
                    Theme.BadgeOkBg,
                    Theme.BadgeOkFg));
            }

            // 若另一侧有某语种但这一侧缺失（例如刚下完文字但战网还没补完语音），高亮标出待补齐
            if (peerLocales != null)
            {
                for (int i = 0; i < peerLocales.Count; i++)
                {
                    string pLoc = peerLocales[i];
                    if (!locales.Contains(pLoc))
                    {
                        flow.Controls.Add(new StatusBadge(
                            WowCore.GetLocaleShortName(pLoc) + " 待更新",
                            Theme.BadgeWarnBg,
                            Theme.BadgeWarnFg));
                    }
                }
            }
        }

        private void UpdateClientStatusView(WowClientInfo client)
        {
            _badgeFlow.Controls.Clear();
            _textLocaleFlow.Controls.Clear();
            _speechLocaleFlow.Controls.Clear();
            _lblWarnHint.Text = "";
            _lnkGuide.Visible = false;

            if (client == null)
            {
                _lblPath.Text = "路径：未检测到客户端";
                _tooltip.SetToolTip(_lblPath, "");
                return;
            }

            _lblPath.Text = "路径：" + client.ExePath;
            _tooltip.SetToolTip(_lblPath, client.ExePath);

            if (!string.IsNullOrEmpty(client.Version))
                _badgeFlow.Controls.Add(new StatusBadge("v" + client.Version, Theme.BadgeInfoBg, Theme.BadgeInfoFg));

            bool nonCnBranch = false;
            if (!string.IsNullOrEmpty(client.Branch))
            {
                if (string.Equals(client.Branch, "cn", StringComparison.OrdinalIgnoreCase))
                {
                    _badgeFlow.Controls.Add(new StatusBadge("国服 cn", Theme.BadgeOkBg, Theme.BadgeOkFg));
                }
                else
                {
                    nonCnBranch = true;
                    _badgeFlow.Controls.Add(new StatusBadge("非国服 " + client.Branch, Theme.BadgeWarnBg, Theme.BadgeWarnFg));
                }
            }

            // 当前注册表语言状态
            string regText = WowCore.GetRegistryLocale();
            string regAudio = WowCore.GetRegistryAudioLocale();
            if (!string.IsNullOrEmpty(regText))
            {
                string effAudio = string.IsNullOrEmpty(regAudio) ? regText : regAudio;
                string cur = WowCore.GetComboLabel(regText, effAudio);
                _badgeFlow.Controls.Add(new StatusBadge(
                    string.Format("当前: {0} ({1}/{2})", cur, regText, effAudio),
                    Theme.BadgeGrayBg, Theme.BadgeGrayFg));
            }

            // 分别展示已就绪的「界面文字」与「语音资源」
            PopulateResourceRow(_textLocaleFlow, client.InstalledTextLocales, client.InstalledSpeechLocales);
            PopulateResourceRow(_speechLocaleFlow, client.InstalledSpeechLocales, client.InstalledTextLocales);

            if (nonCnBranch)
            {
                _lblWarnHint.ForeColor = Theme.BadgeWarnFg;
                _lblWarnHint.Text = "警告：当前分支非国服 cn，直连国服可能报 WOW51900243。";
                _lnkGuide.Visible = true;
            }
            else
            {
                _lblWarnHint.ForeColor = Theme.TextMuted;
                _lblWarnHint.Text = "战网下载完成后，点击「刷新」更新本地资源。";
                _lnkGuide.Visible = true;
            }
        }

        private void BrowseFolder()
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "请选择 World of Warcraft 安装根目录（或具体版本子目录）";
                if (!string.IsNullOrEmpty(_settings.CustomRootDir) && Directory.Exists(_settings.CustomRootDir))
                    dlg.SelectedPath = _settings.CustomRootDir;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _settings.CustomRootDir = dlg.SelectedPath;
                    _settings.Save();
                    LoadClients();
                }
            }
        }

        private void StartSwitchFromSelection()
        {
            WowClientInfo client = _cmbClients.SelectedItem as WowClientInfo;
            string textLoc = GetSelectedLocaleCode(_cmbTextLocale);
            string audioLoc = GetSelectedLocaleCode(_cmbAudioLocale);
            if (client == null || _busy || _countingDown || _clientRunning ||
                string.IsNullOrEmpty(textLoc) || string.IsNullOrEmpty(audioLoc)) return;

            // 仅当目标语音包尚未下载时，才提示需要“进一次再退出触发战网下语音包”
            // 若只是界面文字未安装（语音包已就绪），游戏启动瞬间即可自动下完文字包，无需进两次
            bool missingA = !client.HasSpeechLocale(audioLoc);
            if (missingA)
            {
                DialogResult r0 = MessageBox.Show(
                    this,
                    string.Format(
                        "本地尚未下载目标游戏语音包：\r\n• 游戏语音包：{0}\r\n\r\n" +
                        "【首次下载新语音包生效步骤（全程国服，无需登国际服）】\r\n" +
                        "1. 若同时切换了新界面文字，本次启动会先快速下载界面文字并立即生效，但语音暂不会变化；\r\n" +
                        "2. 请进入一次游戏（到角色选择界面即可），然后正常退出游戏；\r\n" +
                        "3. 退出后，国服战网会自动触发一次更新，下载完整的目标语音包；\r\n" +
                        "4. 等待战网更新完成后，再次用本工具启动，语音即可完整生效（之后再切无需重复下载）。\r\n\r\n" +
                        "（注：如果只想切换界面文字，或已有所需语音包，直接启动即可，无需进两次。）\r\n\r\n" +
                        "点击「确定」立即启动游戏。",
                        WowCore.GetLocaleDisplayName(audioLoc)),
                    "首次下载语音包提示",
                    MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Information);
                if (r0 != DialogResult.OK) return;
            }

            if (!string.IsNullOrEmpty(client.Branch) &&
                !string.Equals(client.Branch, "cn", StringComparison.OrdinalIgnoreCase))
            {
                DialogResult r2 = MessageBox.Show(
                    this,
                    string.Format(
                        "当前客户端分支为「{0}」而非国服「cn」。\r\n" +
                        "连接国服服务器可能会报错 WOW51900243（建议先在国服战网对该版本执行一次「扫描和修复」）。\r\n\r\n" +
                        "是否仍继续切换并启动？",
                        client.Branch),
                    "非国服客户端分支提醒",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (r2 != DialogResult.Yes) return;
            }

            bool ensureVoice = _chkVoice.Checked;
            bool closeAfter = _chkAutoClose.Checked;

            // 若战网尚未运行：先自动帮用户拉起战网，按钮倒数 10 秒后再检查战网是否就绪
            if (!WowCore.IsBattleNetRunning())
            {
                bool startedBnet = false;
                try { startedBnet = WowCore.LaunchBattleNet(); } catch { startedBnet = false; }

                if (!startedBnet)
                {
                    SetStatus("未找到国服战网客户端，请先手动启动并登录战网。");
                    MessageBox.Show(this,
                        "当前未检测到运行中的战网，且未能自动定位到 Battle.net 安装路径。\r\n请先手动打开并登录国服战网，再点击启动游戏。",
                        "战网未启动", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _pendingClient = client;
                _pendingTextLoc = textLoc;
                _pendingAudioLoc = audioLoc;
                _pendingEnsureVoice = ensureVoice;
                _pendingCloseAfter = closeAfter;
                _countingDown = true;
                _countdownSec = 10;
                SetStatus("战网未运行，已为你拉起国服战网，10 秒后检查就绪状态并启动游戏...");
                SetBusy(false);
                _countdownTimer.Start();
                return;
            }

            ExecuteSwitchAndLaunch(client, textLoc, audioLoc, ensureVoice, closeAfter);
        }

        private void OnCountdownTick()
        {
            _bnetRunning = WowCore.IsBattleNetRunning();
            UpdateBnetBadgeUi();

            _countdownSec--;
            if (_countdownSec > 0)
            {
                UpdateLaunchButtonState();
                return;
            }

            _countdownTimer.Stop();
            _countingDown = false;

            WowClientInfo client = _pendingClient;
            string tLoc = _pendingTextLoc;
            string aLoc = _pendingAudioLoc;
            bool voice = _pendingEnsureVoice;
            bool closeAfter = _pendingCloseAfter;
            _pendingClient = null;

            if (client == null)
            {
                SetBusy(false);
                return;
            }

            if (!WowCore.IsBattleNetReady())
            {
                SetBusy(false);
                SetStatus("10 秒内战网尚未就绪，按钮已恢复——请先在国服战网完成登录后再点击启动。");
                return;
            }

            ExecuteSwitchAndLaunch(client, tLoc, aLoc, voice, closeAfter);
        }

        private void ExecuteSwitchAndLaunch(WowClientInfo client, string textLoc, string audioLoc, bool ensureVoice, bool closeAfter)
        {
            string combo = WowCore.GetComboLabel(textLoc, audioLoc);
            SetBusy(true);
            SetStatus("准备以「" + combo + "」启动 " + client.ShortName + "...");

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    WowCore.SwitchAndLaunch(client, textLoc, audioLoc, ensureVoice, true, false, SetStatus);
                    BeginInvoke(new Action(delegate
                    {
                        _clientRunning = true;
                        UpdateClientStatusView(client);
                        SetBusy(false);
                        SetStatus(string.Format("已启动 {0}（{1}：{2} / {3}）", client.ShortName, combo, textLoc, audioLoc));
                        if (closeAfter) Close();
                    }));
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(delegate
                    {
                        SetBusy(false);
                        SetStatus("切换失败：" + ex.Message);
                        MessageBox.Show(this, "切换或启动失败：\r\n" + ex.Message, "出错了",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
            });
        }

        private void ShowShortcutMenu()
        {
            WowClientInfo client = _cmbClients.SelectedItem as WowClientInfo;
            string textLoc = GetSelectedLocaleCode(_cmbTextLocale);
            string audioLoc = GetSelectedLocaleCode(_cmbAudioLocale);
            if (client == null || string.IsNullOrEmpty(textLoc) || string.IsNullOrEmpty(audioLoc)) return;

            string curCombo = WowCore.GetComboLabel(textLoc, audioLoc);
            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem itemCurrent = new ToolStripMenuItem(
                string.Format("仅生成当前搭配（{0} - {1}）", client.ShortName, curCombo));
            itemCurrent.Click += delegate
            {
                try
                {
                    string p = WowCore.CreateDesktopShortcut(client, textLoc, audioLoc, _chkVoice.Checked);
                    SetStatus("已在桌面生成快捷方式：" + Path.GetFileName(p));
                    MessageBox.Show(this,
                        "已在桌面生成无黑框快捷方式：\r\n• " + Path.GetFileName(p) +
                        "\r\n\r\n双击即可直接以「" + curCombo + "」启动游戏。",
                        "快捷方式已创建", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "创建失败：\r\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            menu.Items.Add(itemCurrent);

            ToolStripMenuItem itemPack = new ToolStripMenuItem("一键生成常用 3 套装（全中文 / 中字英配 / 全英文）");
            itemPack.Click += delegate
            {
                try
                {
                    bool v = _chkVoice.Checked;
                    string p1 = WowCore.CreateDesktopShortcut(client, "zhCN", "zhCN", v);
                    string p2 = WowCore.CreateDesktopShortcut(client, "zhCN", "enUS", v);
                    string p3 = WowCore.CreateDesktopShortcut(client, "enUS", "enUS", v);
                    SetStatus("已在桌面生成 3 套常用快捷方式。");
                    MessageBox.Show(this,
                        "已在桌面为你生成以下 3 个无黑框一键启动快捷方式：\r\n\r\n" +
                        "• " + Path.GetFileName(p1) + "\r\n" +
                        "• " + Path.GetFileName(p2) + "\r\n" +
                        "• " + Path.GetFileName(p3),
                        "快捷方式已创建", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "创建失败：\r\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            menu.Items.Add(itemPack);

            menu.Show(_btnShortcut, new Point(0, _btnShortcut.Height));
        }

        private void ShowHelpDialog()
        {
            string msg =
                "【一、使用前提与工作原理】\r\n" +
                "• 请在【国服战网已启动并登录】的情况下使用本切换器；切换语言与启动游戏全程无需退出或重启战网。\r\n" +
                "• 若点击启动时战网未运行，本工具会自动帮你拉起战网并在按钮上倒数 10 秒等待就绪；若 10 秒后战网尚未就绪，按钮会自动恢复，等你手动登录战网后再点即可。\r\n" +
                "• 本工具不修改游戏内存、不篡改客户端二进制文件、不绕过战网登录，仅同步写入注册表（HKCU\\Software\\Blizzard Entertainment\\Battle.net\\Launch Options\\WoW 的 LOCALE / LOCALE_AUDIO）与 WTF\\Config.wtf，并以暴雪原生参数 -launcherlogin -uid <版本> 拉起游戏。\r\n\r\n" +
                "【二、常见问题（FAQ）】\r\n" +
                "1. 首次切换新界面文字 / 新语音包怎么生效？\r\n" +
                "   • 仅切换界面文字（或目标语音包本地已就绪）：直接点启动即可！游戏启动时会一闪而过自动快速下载文字资源，无需退出重进。\r\n" +
                "   • 需要下载未安装的【新语音包】：请先启动并进入一次游戏再退出，退出后国服战网会自动触发更新下载语音包；等战网更新完毕后再次用本工具启动即可生效（全程国服，无需登国际服）。\r\n\r\n" +
                "2. 英文界面搭配非英文语音无效？\r\n" +
                "   「中文界面 + 外语语音」（如中字英配、中字韩配）通常可直接生效；但英文界面 (enUS/enGB) 搭配非英文语音时，部分客户端版本会内置回退为英文语音。\r\n\r\n" +
                "3. 之前用过国际服战网，切回国服进不去（报 WOW51900243）？\r\n" +
                "   这是因为客户端分支被替换成了外服版（界面会显示非国服分支）。打开【国服战网】，在对应版本齿轮菜单点一次「扫描和修复」即可恢复国服 cn 分支（不会删除插件与 WTF 配置）。\r\n\r\n" +
                "4. 大更新后又变回中文了？\r\n" +
                "   国服更新时战网有时会重置默认语言，直接用本工具（或桌面快捷方式）再启动一次即可秒切回来。\r\n\r\n" +
                "【三、命令行静默用法】\r\n" +
                "  WoWLocaleSwitcher.exe --uid wowf --text zhCN --audio enUS\r\n" +
                "  WoWLocaleSwitcher.exe --uid wowf --locale enUS\r\n" +
                "  可选参数：--voice / --novoice / --root \"D:\\World of Warcraft\"\r\n\r\n" +
                "【四、免责声明】\r\n" +
                "• 本工具为开源免费第三方辅助工具，与暴雪娱乐（Blizzard Entertainment）及网易（NetEase）无任何关联。\r\n" +
                "• 本工具按“现状（AS IS）”提供，不对适用性或未来游戏更新后的兼容性作任何保证。\r\n" +
                "• 使用本工具所产生的一切风险与后果（包括但不限于配置文件变动、客户端异常或账号相关风险）均由使用者自行承担；使用前建议备份重要配置，如不同意请立即停止使用。";

            using (Form dlg = new Form())
            {
                dlg.Text = "使用说明与常见问题";
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Theme.BgWindow;
                dlg.ForeColor = Theme.TextPrimary;
                dlg.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
                dlg.ClientSize = new Size(540, 480);
                try { dlg.Icon = this.Icon; } catch { }

                dlg.HandleCreated += delegate
                {
                    try
                    {
                        int dark = 1;
                        DwmSetWindowAttribute(dlg.Handle, 20, ref dark, sizeof(int));
                        DwmSetWindowAttribute(dlg.Handle, 19, ref dark, sizeof(int));
                    }
                    catch { }
                };

                TextBox tb = new TextBox();
                tb.Multiline = true;
                tb.ReadOnly = true;
                tb.ScrollBars = ScrollBars.Vertical;
                tb.BorderStyle = BorderStyle.None;
                tb.BackColor = Theme.BgCard;
                tb.ForeColor = Theme.TextPrimary;
                tb.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
                tb.Location = new Point(16, 16);
                tb.Size = new Size(508, 404);
                tb.Text = msg;
                tb.SelectionStart = 0;
                tb.SelectionLength = 0;

                RoundedCardPanel boxWrap = new RoundedCardPanel();
                boxWrap.Location = new Point(14, 14);
                boxWrap.Size = new Size(512, 408);
                tb.Location = new Point(12, 10);
                tb.Size = new Size(488, 388);
                boxWrap.Controls.Add(tb);
                dlg.Controls.Add(boxWrap);

                SoftButton btnClose = new SoftButton();
                btnClose.Text = "我知道了";
                btnClose.Size = new Size(104, 32);
                btnClose.Location = new Point(422, 434);
                btnClose.Click += delegate { dlg.Close(); };
                dlg.Controls.Add(btnClose);

                dlg.ShowDialog(this);
            }
        }
    }
}
