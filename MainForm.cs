using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace PixelPicker
{
    public class MainForm : Form
    {
        private const int HotkeyId = 0xC0DE;
        private const string DefaultHotkey = "Ctrl+Shift+P";
        private const int WM_NCHITTEST = 0x0084;
        private const int HTCAPTION = 2;

        private ColorPickerControl _colorPicker;
        private GradientSlider _rSlider;
        private GradientSlider _gSlider;
        private GradientSlider _bSlider;
        private TextBox _rBox;
        private TextBox _gBox;
        private TextBox _bBox;
        private TextBox _hexBox;
        private TextBox _hotkeyBox;
        private Panel _swatch;
        private Button _btnPick;
        private Button _btnPin;
        private Button _btnRecord;
        private Label _statusLabel;

        private bool _syncing;
        private bool _picking;
        private bool _recordingHotkey;
        private string _hotkey;
        private bool _topMost;
        private Color _currentColor = Color.FromArgb(255, 64, 158, 255);

        public MainForm()
        {
            Settings.Load();
            _hotkey = Settings.Hotkey;
            if (string.IsNullOrEmpty(_hotkey))
                _hotkey = DefaultHotkey;
            _topMost = Settings.TopMost;

            Text = "像素取色器";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(340, 502);
            BackColor = Color.FromArgb(27, 29, 33);
            Font = new Font("Microsoft YaHei UI", 9F);
            KeyPreview = true;
            DoubleBuffered = true;

            BuildUi();

            if (Settings.Location.X != 0 || Settings.Location.Y != 0)
                Location = Settings.Location;
            else
                CenterToScreen();

            Load += delegate
            {
                TopMost = _topMost;
                UpdatePinVisual();
                RegisterHotkey();
                ApplyColor(_currentColor, null);
            };
            FormClosing += delegate
            {
                UnregisterHotkey();
                Settings.Location = Location;
                Settings.Hotkey = _hotkey;
                Settings.TopMost = _topMost;
                Settings.Save();
            };
        }

        private void BuildUi()
        {
            _btnPick = MakeButton("取色", 156, 5, 66, 26, true);
            _btnPick.Click += delegate { BeginPick(); };
            Controls.Add(_btnPick);

            _btnPin = MakeButton("置顶", 230, 5, 46, 26, false);
            _btnPin.Click += delegate { ToggleTopMost(); };
            Controls.Add(_btnPin);

            TitleIconButton btnMin = new TitleIconButton(TitleIconButton.IconKind.Minimize);
            btnMin.SetBounds(282, 5, 26, 26);
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(btnMin);

            TitleIconButton btnClose = new TitleIconButton(TitleIconButton.IconKind.Close);
            btnClose.SetBounds(310, 5, 26, 26);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            AddSeparator(0, 35, 340);

            // Panel 1: color picker
            AddHeader("① 颜色选择器", 46);
            _colorPicker = new ColorPickerControl();
            _colorPicker.SetBounds(14, 68, 312, 164);
            _colorPicker.ColorChanged += OnPickerColorChanged;
            Controls.Add(_colorPicker);

            AddSeparator(0, 244, 340);

            // Panel 2: RGB
            AddHeader("② RGB 数值", 254);

            _rSlider = MakeSlider(34, 278, 216, Color.FromArgb(255, 0, 0), "R");
            _gSlider = MakeSlider(34, 305, 216, Color.FromArgb(0, 255, 0), "G");
            _bSlider = MakeSlider(34, 332, 216, Color.FromArgb(0, 0, 255), "B");

            _rBox = MakeValueBox(256, 277);
            _gBox = MakeValueBox(256, 304);
            _bBox = MakeValueBox(256, 331);
            _rBox.TextChanged += OnRgbBoxChanged;
            _gBox.TextChanged += OnRgbBoxChanged;
            _bBox.TextChanged += OnRgbBoxChanged;
            _rBox.Leave += delegate { ResetIfInvalid(_rBox, _rSlider.Value); };
            _gBox.Leave += delegate { ResetIfInvalid(_gBox, _gSlider.Value); };
            _bBox.Leave += delegate { ResetIfInvalid(_bBox, _bSlider.Value); };

            Label hexLabel = new Label();
            hexLabel.Text = "HEX";
            hexLabel.ForeColor = Color.FromArgb(154, 160, 166);
            hexLabel.SetBounds(14, 364, 30, 20);
            Controls.Add(hexLabel);

            _hexBox = new TextBox();
            _hexBox.SetBounds(46, 361, 88, 24);
            _hexBox.BackColor = Color.FromArgb(33, 36, 42);
            _hexBox.ForeColor = Color.White;
            _hexBox.BorderStyle = BorderStyle.FixedSingle;
            _hexBox.Font = new Font("Consolas", 10F);
            _hexBox.TextChanged += OnHexChanged;
            _hexBox.Leave += delegate
            {
                string hex = ColorMath.ToHex(_currentColor);
                if (ColorMath.FromHex(_hexBox.Text) == Color.Empty)
                    _hexBox.Text = hex;
                else
                    _hexBox.Text = hex;
            };
            Controls.Add(_hexBox);

            _swatch = new Panel();
            _swatch.SetBounds(142, 360, 26, 26);
            _swatch.BackColor = _currentColor;
            _swatch.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(_swatch);

            Button btnCopy = MakeButton("复制", 176, 359, 56, 28, false);
            btnCopy.Click += delegate
            {
                try
                {
                    Clipboard.SetText(ColorMath.ToHex(_currentColor));
                    ShowStatus("已复制 " + ColorMath.ToHex(_currentColor));
                }
                catch
                {
                    ShowStatus("复制失败");
                }
            };
            Controls.Add(btnCopy);

            AddSeparator(0, 396, 340);

            // Panel 3: hotkey
            AddHeader("③ 自定义快捷键", 406);

            _hotkeyBox = new TextBox();
            _hotkeyBox.SetBounds(14, 430, 160, 26);
            _hotkeyBox.ReadOnly = true;
            _hotkeyBox.Text = _hotkey;
            _hotkeyBox.BackColor = Color.FromArgb(33, 36, 42);
            _hotkeyBox.ForeColor = Color.White;
            _hotkeyBox.BorderStyle = BorderStyle.FixedSingle;
            _hotkeyBox.Font = new Font("Consolas", 10F);
            Controls.Add(_hotkeyBox);

            _btnRecord = MakeButton("录制", 182, 429, 62, 28, false);
            _btnRecord.Click += delegate { ToggleRecording(); };
            Controls.Add(_btnRecord);

            Label hint = new Label();
            hint.Text = "支持 Ctrl / Alt / Shift 组合键，Esc 取消录制";
            hint.ForeColor = Color.FromArgb(120, 126, 134);
            hint.SetBounds(14, 462, 320, 16);
            Controls.Add(hint);

            _statusLabel = new Label();
            _statusLabel.Text = "";
            _statusLabel.ForeColor = Color.FromArgb(154, 160, 166);
            _statusLabel.SetBounds(14, 482, 312, 18);
            Controls.Add(_statusLabel);
        }

        private GradientSlider MakeSlider(int x, int y, int w, Color channelColor, string name)
        {
            Label label = new Label();
            label.Text = name;
            label.ForeColor = channelColor;
            label.Font = new Font("Consolas", 10F, FontStyle.Bold);
            label.SetBounds(14, y + 2, 16, 18);
            Controls.Add(label);

            GradientSlider slider = new GradientSlider();
            slider.SetBounds(x, y + 1, w, 22);
            slider.StartColor = Color.Black;
            slider.EndColor = channelColor;
            slider.ThumbColor = channelColor;
            slider.ValueChanged += OnSliderChanged;
            Controls.Add(slider);
            return slider;
        }

        private TextBox MakeValueBox(int x, int y)
        {
            TextBox box = new TextBox();
            box.SetBounds(x, y, 56, 24);
            box.BackColor = Color.FromArgb(33, 36, 42);
            box.ForeColor = Color.White;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Font = new Font("Consolas", 10F);
            Controls.Add(box);
            return box;
        }

        private Button MakeButton(string text, int x, int y, int w, int h, bool accent)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = accent ? Color.FromArgb(64, 128, 255) : Color.FromArgb(35, 38, 44);
            b.FlatAppearance.MouseOverBackColor = accent ? Color.FromArgb(56, 118, 240) : Color.FromArgb(45, 49, 56);
            b.FlatAppearance.MouseDownBackColor = accent ? Color.FromArgb(46, 100, 210) : Color.FromArgb(38, 42, 48);
            b.ForeColor = Color.White;
            b.Font = new Font("Microsoft YaHei UI", 9F);
            b.Cursor = Cursors.Hand;
            b.TabStop = false;
            return b;
        }

        private void AddHeader(string text, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.ForeColor = Color.FromArgb(154, 160, 166);
            label.Font = new Font("Microsoft YaHei UI", 9F);
            label.SetBounds(14, y, 200, 18);
            Controls.Add(label);
        }

        private void AddSeparator(int x, int y, int w)
        {
            Panel line = new Panel();
            line.SetBounds(x, y, w, 1);
            line.BackColor = Color.FromArgb(42, 46, 52);
            Controls.Add(line);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(225, 228, 232)))
            using (Font titleFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold))
                e.Graphics.DrawString("像素取色器", titleFont, textBrush, 12, 8);

            using (Pen border = new Pen(Color.FromArgb(70, 76, 86), 1f))
                e.Graphics.DrawRectangle(border, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        // ----- color sync -----

        private void OnPickerColorChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            ApplyColor(_colorPicker.GetColor(), null);
        }

        private void OnSliderChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            ApplyColor(Color.FromArgb(_rSlider.Value, _gSlider.Value, _bSlider.Value), null);
        }

        private void OnRgbBoxChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            TextBox box = (TextBox)sender;
            int v;
            if (int.TryParse(box.Text.Trim(), out v) && v >= 0 && v <= 255)
                ApplyColor(Color.FromArgb(ValueOf(_rBox, _rSlider.Value),
                                          ValueOf(_gBox, _gSlider.Value),
                                          ValueOf(_bBox, _bSlider.Value)), null);
        }

        private void OnHexChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            Color c = ColorMath.FromHex(_hexBox.Text);
            if (c != Color.Empty)
                ApplyColor(c, null);
        }

        private static int ValueOf(TextBox box, int fallback)
        {
            int v;
            return int.TryParse(box.Text.Trim(), out v) && v >= 0 && v <= 255 ? v : fallback;
        }

        private static void ResetIfInvalid(TextBox box, int fallback)
        {
            int v;
            if (!int.TryParse(box.Text.Trim(), out v) || v < 0 || v > 255)
                box.Text = fallback.ToString();
        }

        private void ApplyColor(Color c, object source)
        {
            if (_syncing)
                return;

            _syncing = true;
            _currentColor = c;

            double h, s, v;
            ColorMath.RgbToHsv(c.R, c.G, c.B, out h, out s, out v);
            _colorPicker.SetHsv(h, s, v);

            _rSlider.Value = c.R;
            _gSlider.Value = c.G;
            _bSlider.Value = c.B;

            _rBox.Text = c.R.ToString();
            _gBox.Text = c.G.ToString();
            _bBox.Text = c.B.ToString();

            string hex = ColorMath.ToHex(c);
            if (_hexBox.Text != hex)
                _hexBox.Text = hex;

            _swatch.BackColor = c;
            _syncing = false;
        }

        // ----- hotkey -----

        private void ToggleRecording()
        {
            if (!_recordingHotkey)
            {
                _recordingHotkey = true;
                _hotkeyBox.Text = "请按组合键… (Esc 取消)";
                _hotkeyBox.BackColor = Color.FromArgb(48, 52, 60);
                _btnRecord.Text = "取消";
                Focus();
            }
            else
            {
                CancelRecording();
            }
        }

        private void CancelRecording()
        {
            _recordingHotkey = false;
            _hotkeyBox.Text = _hotkey;
            _hotkeyBox.BackColor = Color.FromArgb(33, 36, 42);
            _btnRecord.Text = "录制";
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_recordingHotkey)
            {
                if (e.KeyCode == Keys.Escape)
                {
                    CancelRecording();
                    e.Handled = true;
                    return;
                }

                Keys key = e.KeyCode;
                if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu ||
                    key == Keys.LWin || key == Keys.RWin || key == Keys.None)
                {
                    e.Handled = true;
                    return;
                }

                bool hasCtrl = (e.Modifiers & Keys.Control) != 0;
                bool hasShift = (e.Modifiers & Keys.Shift) != 0;
                bool hasAlt = (e.Modifiers & Keys.Alt) != 0;

                if (!hasCtrl && !hasShift && !hasAlt)
                {
                    ShowStatus("请至少包含 Ctrl / Alt / Shift 中的一个");
                    e.Handled = true;
                    return;
                }

                string combo = BuildCombo(hasCtrl, hasShift, hasAlt, key);
                UnregisterHotkey();
                if (NativeMethods.RegisterHotKey(Handle, HotkeyId,
                    ModifiersFromCombo(combo) | NativeMethods.MOD_NOREPEAT, (uint)key))
                {
                    _hotkey = combo;
                    ShowStatus("快捷键已生效：" + combo);
                }
                else
                {
                    RegisterHotkey();
                    ShowStatus("注册失败：快捷键可能被其他程序占用");
                }

                CancelRecording();
                e.Handled = true;
                return;
            }

            base.OnKeyDown(e);
        }

        private static string BuildCombo(bool ctrl, bool shift, bool alt, Keys key)
        {
            string s = "";
            if (ctrl) s += "Ctrl+";
            if (shift) s += "Shift+";
            if (alt) s += "Alt+";
            s += KeyName(key);
            return s;
        }

        private static string KeyName(Keys key)
        {
            if (key >= Keys.A && key <= Keys.Z)
                return key.ToString();
            if (key >= Keys.D0 && key <= Keys.D9)
                return ((char)('0' + (key - Keys.D0))).ToString();
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                return "Num" + (key - Keys.NumPad0).ToString();
            if (key >= Keys.F1 && key <= Keys.F24)
                return key.ToString();

            switch (key)
            {
                case Keys.Space: return "Space";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.OemMinus: return "-";
                case Keys.Oemplus: return "+";
                case Keys.OemQuestion: return "/";
                case Keys.Oemtilde: return "`";
                case Keys.OemOpenBrackets: return "[";
                case Keys.OemCloseBrackets: return "]";
                case Keys.OemQuotes: return "'";
                case Keys.OemSemicolon: return ";";
                case Keys.OemBackslash: return "\\";
                default: return key.ToString();
            }
        }

        private static uint ModifiersFromCombo(string combo)
        {
            uint mods = 0;
            if (combo.IndexOf("Ctrl+", StringComparison.Ordinal) >= 0) mods |= NativeMethods.MOD_CONTROL;
            if (combo.IndexOf("Shift+", StringComparison.Ordinal) >= 0) mods |= NativeMethods.MOD_SHIFT;
            if (combo.IndexOf("Alt+", StringComparison.Ordinal) >= 0) mods |= NativeMethods.MOD_ALT;
            return mods;
        }

        private void RegisterHotkey()
        {
            string[] parts = _hotkey.Split('+');
            if (parts.Length < 2)
            {
                WriteStartupLog("hotkey=" + _hotkey + " result=parse-fail");
                return;
            }

            Keys key = ParseKeyName(parts[parts.Length - 1].Trim());
            if (key == Keys.None)
            {
                WriteStartupLog("hotkey=" + _hotkey + " result=parse-fail");
                return;
            }

            uint mods = ModifiersFromCombo(_hotkey) | NativeMethods.MOD_NOREPEAT;
            if (NativeMethods.RegisterHotKey(Handle, HotkeyId, mods, (uint)key))
            {
                WriteStartupLog("hotkey=" + _hotkey + " result=success");
                ShowStatus("快捷键 " + _hotkey + " 已生效");
            }
            else
            {
                WriteStartupLog("hotkey=" + _hotkey + " result=fail");
                ShowStatus("快捷键注册失败，可能已被其他程序占用");
            }
        }

        private static void WriteStartupLog(string message)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PixelPicker");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "startup.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message);
            }
            catch
            {
            }
        }

        private static Keys ParseKeyName(string name)
        {
            if (name.Length == 1)
            {
                char ch = name[0];
                if (ch >= 'A' && ch <= 'Z') return (Keys)(ch);
                if (ch >= '0' && ch <= '9') return (Keys)(Keys.D0 + (ch - '0'));
                if (ch == ',') return Keys.Oemcomma;
                if (ch == '.') return Keys.OemPeriod;
                if (ch == '-') return Keys.OemMinus;
                if (ch == '+') return Keys.Oemplus;
                if (ch == '/') return Keys.OemQuestion;
                if (ch == '`') return Keys.Oemtilde;
                if (ch == '[') return Keys.OemOpenBrackets;
                if (ch == ']') return Keys.OemCloseBrackets;
                if (ch == '\'') return Keys.OemQuotes;
                if (ch == ';') return Keys.OemSemicolon;
                if (ch == '\\') return Keys.OemBackslash;
            }
            if (name == "Space") return Keys.Space;
            if (name.StartsWith("Num")) { int n; if (int.TryParse(name.Substring(3), out n) && n >= 0 && n <= 9) return (Keys)(Keys.NumPad0 + n); }
            if (name.StartsWith("F")) { int n; if (int.TryParse(name.Substring(1), out n) && n >= 1 && n <= 24) return (Keys)(Keys.F1 + n - 1); }
            return Keys.None;
        }

        private void UnregisterHotkey()
        {
            NativeMethods.UnregisterHotKey(Handle, HotkeyId);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST)
            {
                int x = (short)(m.LParam.ToInt32() & 0xFFFF);
                int y = (short)((m.LParam.ToInt32() >> 16) & 0xFFFF);
                Point p = PointToClient(new Point(x, y));
                if (p.X >= 0 && p.Y >= 0 && p.Y <= 35)
                {
                    m.Result = (IntPtr)HTCAPTION;
                    return;
                }
            }

            if (m.Msg == NativeMethods.WM_HOTKEY && (int)m.WParam == HotkeyId)
            {
                if (!_recordingHotkey)
                    BeginPick();
                return;
            }
            base.WndProc(ref m);
        }

        // ----- picking -----

        private void BeginPick()
        {
            if (_picking || _recordingHotkey)
                return;

            _picking = true;
            try
            {
                Hide();
                Application.DoEvents();
                System.Threading.Thread.Sleep(150);

                Bitmap shot = CaptureScreen();
                if (shot == null)
                    return;

                Rectangle vs = SystemInformation.VirtualScreen;
                Color? picked = null;
                using (PickerOverlayForm overlay = new PickerOverlayForm(shot, vs.Location))
                {
                    overlay.ShowDialog(this);
                    if (!overlay.Cancelled)
                        picked = overlay.PickedColor;
                }
                shot.Dispose();

                if (picked.HasValue)
                {
                    Color c = picked.Value;
                    ApplyColor(c, null);
                    ShowStatus("已取色 RGB(" + c.R + ", " + c.G + ", " + c.B + ")  " + ColorMath.ToHex(c));
                    try
                    {
                        Clipboard.SetText(ColorMath.ToHex(c));
                    }
                    catch
                    {
                    }
                }
            }
            finally
            {
                _picking = false;
                if (WindowState == FormWindowState.Minimized)
                    WindowState = FormWindowState.Normal;
                Show();
                Activate();
            }
        }

        private static Bitmap CaptureScreen()
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            if (vs.Width <= 0 || vs.Height <= 0)
                return null;

            Bitmap bmp = new Bitmap(vs.Width, vs.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
                g.CopyFromScreen(vs.X, vs.Y, 0, 0, vs.Size);
            return bmp;
        }

        private void ShowStatus(string message)
        {
            _statusLabel.Text = message;
            _statusLabel.ForeColor = Color.FromArgb(120, 190, 255);
        }

        private void ToggleTopMost()
        {
            _topMost = !_topMost;
            TopMost = _topMost;
            UpdatePinVisual();
            ShowStatus(_topMost ? "已固定在顶部" : "已取消置顶");
        }

        private void UpdatePinVisual()
        {
            if (_btnPin == null)
                return;

            if (_topMost)
            {
                _btnPin.BackColor = Color.FromArgb(64, 128, 255);
                _btnPin.FlatAppearance.MouseOverBackColor = Color.FromArgb(56, 118, 240);
                _btnPin.FlatAppearance.MouseDownBackColor = Color.FromArgb(46, 100, 210);
            }
            else
            {
                _btnPin.BackColor = Color.FromArgb(35, 38, 44);
                _btnPin.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 49, 56);
                _btnPin.FlatAppearance.MouseDownBackColor = Color.FromArgb(38, 42, 48);
            }
        }
    }
}
