using ArdisCVDCore.modules_hw;
using ArdisCVDCore.trends;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ArdisCVDCore
{
    public partial class MainForm
    {
        private const string LayoutIniSection = "MainForm";
        private const int ToolbarIconSize = 20;
        private const int WindowGlyphSize = 14;
        private const int WindowButtonWidth = 46;
        private const int SchemeMargin = 8;
        private static readonly Font ToolbarFont = new Font("Tahoma", 9F, FontStyle.Regular, GraphicsUnit.Point, 204);
        private const float DefaultTrendShare = 0.4f;
        private const float MinTrendShare = 0.15f;
        private const float MaxTrendShare = 0.75f;
        private const int SplitterWidth = 6;
        private const float MinSchemeFactor = 0.3f;
        private const int DWMWA_CLOAK = 13;
        private const int FitTextPaddingX = 8;
        private const int FitTextPaddingY = 2;
        private const int FitTextFlatInset = 2;
        private const float FitTextStep = 0.25f;
        private const float FitTextMinSize = 5f;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private const int WM_SETREDRAW = 0x000B;
        private const uint RDW_INVALIDATE = 0x0001;
        private const uint RDW_ERASE = 0x0004;
        private const uint RDW_ALLCHILDREN = 0x0080;
        private const uint RDW_UPDATENOW = 0x0100;
        private const uint RDW_FRAME = 0x0400;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr rect, IntPtr region, uint flags);

        private int _workspaceUpdateDepth;
        private bool _workspaceFrozen;

        private const int SplashMinimumMs = 2000;
        private const int SplashMaximumMs = 4000;
        private const int RevealCheckMs = 100;

        private readonly Stopwatch _startupClock = Stopwatch.StartNew();
        private bool _startupCloaked = true;
        private bool _startupDataShown;
        private Timer _revealTimer;

        public event EventHandler Revealed;

        private WorkspacePanel _workspace;
        private Panel _canvas;
        private TrendDock _trendDock;
        private Panel _splitter;
        private float _trendShare = DefaultTrendShare;
        private int _splitterGrab = -1;
        private SchemeScaler _scaler;
        private bool _fullScreen;
        private ToolStripMenuItem _fullScreenMenu;
        private ToolStripMenuItem _minimizeMenu;
        private ToolStripMenuItem _closeMenu;
        private readonly Dictionary<Button, Font> _fitTextFont = new Dictionary<Button, Font>();
        private readonly Dictionary<string, Font> _fitFontCache = new Dictionary<string, Font>();

        private void BuildWorkspace()
        {
            AutoScaleMode = AutoScaleMode.None;

            SuspendLayout();

            _workspace = new WorkspacePanel { Dock = DockStyle.Fill, BackColor = BackColor };
            _canvas = new Panel { BackColor = BackColor };

            Control[] scheme = new Control[Controls.Count];
            Controls.CopyTo(scheme, 0);

            Rectangle content = Rectangle.Empty;
            foreach (Control control in scheme)
                if (control != menuStrip1)
                    content = content.IsEmpty ? control.Bounds : Rectangle.Union(content, control.Bounds);

            foreach (Control control in scheme)
            {
                if (control == menuStrip1)
                    continue;
                Controls.Remove(control);
                control.Location = new Point(control.Left - content.Left, control.Top - content.Top);
                _canvas.Controls.Add(control);
            }

            BuildRecipeEditorView(content.Location);

            Size design = content.Size;
            _canvas.Size = design;

            _trendDock = new TrendDock { Visible = false, BackColor = BackColor };
            _trendDock.DropZone = TrendDropZone;
            _trendDock.TrendsChanged += (s, e) =>
            {
                LayoutWorkspace();
                UpdateTrendButtons();
                StopHiddenTrends();
            };
            _trendDock.LayoutChanged += (s, e) => SaveTrendLayout();

            _splitter = new Panel
            {
                Visible = false,
                Width = SplitterWidth,
                Cursor = Cursors.VSplit,
                BackColor = Theme.Current.Splitter
            };
            _splitter.MouseDown += Splitter_MouseDown;
            _splitter.MouseMove += Splitter_MouseMove;
            _splitter.MouseUp += (s, e) => FinishSplitterDrag();
            _splitter.MouseCaptureChanged += (s, e) => FinishSplitterDrag();

            _workspace.Controls.Add(_splitter);
            _workspace.Controls.Add(_canvas);
            _workspace.Controls.Add(_trendDock);
            _workspace.Resize += (s, e) => LayoutWorkspace();

            Controls.Add(_workspace);
            _workspace.BringToFront();

            ResumeLayout(false);

            _scaler = new SchemeScaler(_canvas, design);
            _scaler.SetCenterColumn(Gas_groupBox.Right, Microwave_groupBox.Left);
            RegisterFitText(TurboVacPump, ForeVacPump, Water_Btn);
            RegisterFitText(_edForeVac, _edTurbo, _edWater);

            Theme.Apply(this);
            Theme.Changed += (s, e) =>
            {
                _splitter.BackColor = Theme.Current.Splitter;
                UpdateTrendButtons();
                FitButtonTexts();
            };

            MaximizeBox = true;
            MinimumSize = new Size(800, 560);
            StartPosition = FormStartPosition.CenterScreen;

            AddLayoutMenu();
        }

        private void AddThemeMenu()
        {
            ToolStripMenuItem item = new ToolStripMenuItem("Theme");
            Theme.Glyph(item, '\uE790', 20);
            item.Click += (s, e) => _themeForm = ShowSingleton(_themeForm);

            int index = viewToolStripMenuItem.DropDownItems.IndexOf(_fullScreenMenu);
            viewToolStripMenuItem.DropDownItems.Insert(index >= 0 ? index : viewToolStripMenuItem.DropDownItems.Count, item);
        }

        private void AddLayoutMenu()
        {
            _fullScreenMenu = new ToolStripMenuItem("Full Screen")
            {
                ShortcutKeys = Keys.F11
            };
            Theme.Glyph(_fullScreenMenu, '', 20);
            _fullScreenMenu.Click += (s, e) =>
            {
                SetFullScreen(!_fullScreen);
                IniWriter.INI.Write(LayoutIniSection, "FullScreen", _fullScreen ? "1" : "0");
            };

            viewToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
            viewToolStripMenuItem.DropDownItems.Add(_fullScreenMenu);
        }

        private void SaveTrendLayout()
        {
            IniWriter.INI.Write(LayoutIniSection, "TrendArrange", _trendDock.Arrange.ToString());
            IniWriter.INI.Write(LayoutIniSection, "TrendOrder", _trendDock.OrderText);
            IniWriter.INI.Write(LayoutIniSection, "TrendLoneTop", _trendDock.LoneFirst ? "1" : "0");
        }

        private void LoadTrendLayout()
        {
            TrendArrange arrange;
            string saved = ReadIniString(LayoutIniSection, "TrendArrange", "");
            if (!Enum.TryParse(saved, out arrange) || !Enum.IsDefined(typeof(TrendArrange), arrange))
                arrange = ReadIniString(LayoutIniSection, "TrendsSideBySide", "0") == "1"
                    ? TrendArrange.Horizontal
                    : TrendArrange.Vertical;

            _trendDock.LoadLayout(arrange, ReadIniString(LayoutIniSection, "TrendLoneTop", "0") == "1",
                ReadIniString(LayoutIniSection, "TrendOrder", ""));
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_startupCloaked)
                SetCloaked(true);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            SuperCycle.Tick += (s, a) =>
            {
                if (_startupCloaked && AllPlcClientsConnected())
                    _startupDataShown = true;
            };

            _revealTimer = new Timer { Interval = RevealCheckMs };
            _revealTimer.Tick += (s, a) =>
            {
                long elapsed = _startupClock.ElapsedMilliseconds;
                if (elapsed < SplashMinimumMs || (!_startupDataShown && elapsed < SplashMaximumMs))
                    return;

                _revealTimer.Stop();
                _revealTimer.Dispose();
                Reveal();
            };
            _revealTimer.Start();
        }

        private static bool AllPlcClientsConnected()
        {
            return PLC210PidClient.GetState().Connected
                && PLC210ThyracontClient.GetState().Connected
                && PLC210GasFlowClient.GetState().Connected
                && PLC210PyrometerClient.GetState().Connected
                && PLC210MicrowaveClient.GetState().Connected
                && PLC210GasValveClient.GetState().Connected
                && PLC210VacuumClient.GetState().Connected
                && PLC210CoolingClient.GetState().Connected
                && PLC210TurboPumpClient.GetState().Connected
                && PLC210AlarmClient.GetState().Connected;
        }

        private void Reveal()
        {
            if (!_startupCloaked)
                return;

            Refresh();
            _startupCloaked = false;
            SetCloaked(false);

            EventHandler handler = Revealed;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private void SetCloaked(bool cloaked)
        {
            int value = cloaked ? 1 : 0;
            try
            {
                DwmSetWindowAttribute(Handle, DWMWA_CLOAK, ref value, sizeof(int));
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        private void ApplySavedWindowMode()
        {
            LoadTrendLayout();

            float share;
            if (float.TryParse(ReadIniString(LayoutIniSection, "TrendShare", ""), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out share))
                _trendShare = ClampTrendShare(share);

            SetFullScreen(ReadIniString(LayoutIniSection, "FullScreen", "1") == "1");
        }

        private void SetFullScreen(bool fullScreen)
        {
            _fullScreen = fullScreen;
            _fullScreenMenu.Checked = fullScreen;
            _minimizeMenu.Visible = fullScreen;
            _closeMenu.Visible = fullScreen;

            WindowState = FormWindowState.Normal;
            FormBorderStyle = fullScreen ? FormBorderStyle.None : FormBorderStyle.Sizable;
            WindowState = FormWindowState.Maximized;
        }

        private void BeginWorkspaceUpdate()
        {
            if (_workspaceUpdateDepth++ > 0 || _workspace == null || !_workspace.IsHandleCreated)
                return;
            SendMessage(_workspace.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            _workspace.Composited = true;
            _workspaceFrozen = true;
        }

        private void EndWorkspaceUpdate()
        {
            if (--_workspaceUpdateDepth > 0 || !_workspaceFrozen)
                return;
            _workspaceFrozen = false;
            if (_workspace == null || !_workspace.IsHandleCreated)
                return;
            SendMessage(_workspace.Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
            RedrawWindow(_workspace.Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_ERASE | RDW_FRAME | RDW_ALLCHILDREN | RDW_UPDATENOW);
            _workspace.Composited = false;
        }

        private void LayoutWorkspace()
        {
            BeginWorkspaceUpdate();
            try
            {
                LayoutWorkspaceCore();
            }
            finally
            {
                EndWorkspaceUpdate();
            }
        }

        private void LayoutWorkspaceCore()
        {
            if (_workspace == null)
                return;

            Rectangle area = _workspace.ClientRectangle;
            if (area.Width <= 0 || area.Height <= 0)
                return;

            if (_trendDock.HasTrends && !_editorMode)
            {
                int width = (int)(area.Width * _trendShare);
                _trendDock.Bounds = new Rectangle(area.Right - width, area.Top, width, area.Height);
                _splitter.Bounds = new Rectangle(area.Right - width - SplitterWidth, area.Top, SplitterWidth, area.Height);
                _trendDock.Visible = true;
                _splitter.Visible = true;
                area.Width -= width + SplitterWidth;
            }
            else
            {
                _trendDock.Visible = false;
                _splitter.Visible = false;
            }

            area.Inflate(-SchemeMargin, -SchemeMargin);
            if (area.Width <= 0 || area.Height <= 0)
                return;

            Size design = _scaler.DesignSize;
            float scaleX = Math.Max(MinSchemeFactor, (float)area.Width / design.Width);
            float scaleY = Math.Max(MinSchemeFactor, (float)area.Height / design.Height);
            _scaler.Apply(scaleX, scaleY);
            FitButtonTexts();
            ClipEditorPipes();

            _canvas.Bounds = area;
        }

        private void RegisterFitText(params Button[] buttons)
        {
            foreach (Button button in buttons)
                _fitTextFont[button] = button.Font;
        }

        private void FitButtonTexts()
        {
            foreach (Button button in _fitTextFont.Keys)
                FitButtonText(button);
        }

        private void FitButtonText(Button button)
        {
            Font design;
            if (_scaler == null || !_fitTextFont.TryGetValue(button, out design))
                return;

            Font font = _scaler.ScaledFont(design);
            int paddingX = FitTextPaddingX;
            if (button.FlatStyle == FlatStyle.Flat)
                paddingX += 2 * (button.FlatAppearance.BorderSize + FitTextFlatInset);
            Size room = new Size(button.ClientSize.Width - paddingX, button.ClientSize.Height - FitTextPaddingY);
            float size = font.Size;
            while (size > FitTextMinSize && !TextFits(button.Text, font, room))
            {
                size -= FitTextStep;
                font = FitFont(font, size);
            }

            if (!button.Font.Equals(font))
                button.Font = font;
        }

        private static bool TextFits(string text, Font font, Size room)
        {
            Size need = TextRenderer.MeasureText(text, font, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            return need.Width <= room.Width && need.Height <= room.Height;
        }

        private Font FitFont(Font like, float size)
        {
            string key = like.FontFamily.Name + "|" + (int)like.Style + "|" + (int)like.Unit + "|"
                + like.GdiCharSet.ToString(CultureInfo.InvariantCulture) + "|"
                + size.ToString("0.00", CultureInfo.InvariantCulture);

            Font font;
            if (!_fitFontCache.TryGetValue(key, out font))
            {
                font = new Font(like.FontFamily, size, like.Style, like.Unit, like.GdiCharSet);
                _fitFontCache[key] = font;
            }
            return font;
        }

        private Rectangle TrendDropZone()
        {
            Rectangle area = _workspace.ClientRectangle;
            int width = (int)(area.Width * _trendShare);
            return _workspace.RectangleToScreen(new Rectangle(area.Right - width, area.Top, width, area.Height));
        }

        private static float ClampTrendShare(float share)
        {
            return Math.Max(MinTrendShare, Math.Min(MaxTrendShare, share));
        }

        private void Splitter_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            _splitterGrab = e.X;
            _splitter.BringToFront();
        }

        private void Splitter_MouseMove(object sender, MouseEventArgs e)
        {
            if (_splitterGrab < 0)
                return;

            int width = _workspace.ClientSize.Width;
            int left = _splitter.Left + e.X - _splitterGrab;
            int min = (int)(width * (1 - MaxTrendShare)) - SplitterWidth;
            int max = (int)(width * (1 - MinTrendShare)) - SplitterWidth;
            _splitter.Left = Math.Max(min, Math.Min(max, left));
        }

        private void FinishSplitterDrag()
        {
            if (_splitterGrab < 0)
                return;

            _splitterGrab = -1;

            int width = _workspace.ClientSize.Width;
            if (width <= 0)
                return;

            _trendShare = ClampTrendShare((float)(width - _splitter.Right) / width);
            IniWriter.INI.Write(LayoutIniSection, "TrendShare",
                _trendShare.ToString("0.###", CultureInfo.InvariantCulture));
            LayoutWorkspace();
        }

        private void BuildToolbar()
        {
            settingsToolStripMenuItem.DropDownItems.Remove(ProcessParametersToolMenu);
            settingsToolStripMenuItem.Visible = false;

            ToolStripMenuItem[] trends =
            {
                GasTrendToolMenu, PressureTrendToolMenu, MWPowerToolStripMenuItem, temperatureTrendToolStripMenuItem
            };
            foreach (ToolStripMenuItem item in trends)
                viewToolStripMenuItem.DropDownItems.Remove(item);
            viewToolStripMenuItem.DropDownItems.Remove(PIDToolStripMenuItem);
            viewToolStripMenuItem.DropDownItems.Remove(StatusTrendSeparator);

            menuStrip1.ImageScalingSize = new Size(ToolbarIconSize, ToolbarIconSize);

            StyleToolbarItem(fileToolStripMenuItem, '\uE8B7');
            StyleToolbarItem(viewToolStripMenuItem, '\uE890');
            menuStrip1.Items.Insert(menuStrip1.Items.IndexOf(fileToolStripMenuItem) + 1, _recipeEditorMenu);
            StyleToolbarItem(_recipeEditorMenu, '\uE70F');

            menuStrip1.Items.Remove(aboutToolStripMenuItem);

            menuStrip1.Items.Add(new ToolStripSeparator());
            menuStrip1.Items.Add(ProcessParametersToolMenu);
            StyleToolbarItem(ProcessParametersToolMenu, '\uE9E9');
            menuStrip1.Items.Add(PIDToolStripMenuItem);
            StyleToolbarItem(PIDToolStripMenuItem, '\uE9D9');

            menuStrip1.Items.Add(new ToolStripSeparator());
            menuStrip1.Items.Add(GasTrendToolMenu);
            StyleToolbarItem(GasTrendToolMenu, '\uE9D2');
            menuStrip1.Items.Add(PressureTrendToolMenu);
            StyleToolbarItem(PressureTrendToolMenu, '\uEC4A');
            menuStrip1.Items.Add(MWPowerToolStripMenuItem);
            StyleToolbarItem(MWPowerToolStripMenuItem, '\uE945');
            menuStrip1.Items.Add(temperatureTrendToolStripMenuItem);
            StyleToolbarItem(temperatureTrendToolStripMenuItem, '\uE9CA');

            menuStrip1.Items.Add(new ToolStripSeparator());
            menuStrip1.Items.Add(aboutToolStripMenuItem);
            StyleToolbarItem(aboutToolStripMenuItem, '\uE946');

            menuStrip1.Padding = new Padding(SchemeMargin, 0, 0, 0);

            _closeMenu = AddWindowButton('\uE8BB', (s, e) =>
            {
                if (_editorMode)
                    ExitRecipeEditor();
                else
                    Close();
            });
            _minimizeMenu = AddWindowButton('\uE921', (s, e) =>
            {
                if (_editorMode)
                    ParkRecipeEditor();
                else
                    WindowState = FormWindowState.Minimized;
            });
            menuStrip1.Renderer = new ToolbarRenderer(_closeMenu, Res.Glyph('\uE8BB', Color.White, WindowGlyphSize));

            SizeWindowButtons();
            AddEditorToolbarButton();
        }

        private void SizeWindowButtons()
        {
            int height = fileToolStripMenuItem.GetPreferredSize(Size.Empty).Height;
            if (height <= 0)
                return;

            foreach (ToolStripMenuItem item in new[] { _minimizeMenu, _closeMenu })
            {
                item.AutoSize = false;
                item.Size = new Size(WindowButtonWidth, height);
            }
        }

        private sealed class ToolbarRenderer : Theme.Renderer
        {
            private readonly ToolStripItem _close;
            private readonly Image _closeHotGlyph;

            public ToolbarRenderer(ToolStripItem close, Image closeHotGlyph)
            {
                _close = close;
                _closeHotGlyph = closeHotGlyph;
            }

            private bool IsHotClose(ToolStripItem item)
            {
                return item == _close && (item.Selected || item.Pressed);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (!IsHotClose(e.Item))
                {
                    base.OnRenderMenuItemBackground(e);
                    return;
                }

                using (SolidBrush brush = new SolidBrush(e.Item.Pressed ? Res.ClosePressed : Res.CloseHot))
                    e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
            }

            protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
            {
                if (IsHotClose(e.Item) && _closeHotGlyph != null)
                {
                    e.Graphics.DrawImage(_closeHotGlyph, e.ImageRectangle);
                    return;
                }

                base.OnRenderItemImage(e);
            }
        }

        private ToolStripMenuItem AddWindowButton(char glyph, EventHandler click)
        {
            ToolStripMenuItem item = new ToolStripMenuItem
            {
                Alignment = ToolStripItemAlignment.Right,
                DisplayStyle = ToolStripItemDisplayStyle.Image,
                ImageScaling = ToolStripItemImageScaling.None,
                Visible = _fullScreen
            };
            Theme.Glyph(item, glyph, WindowGlyphSize);
            item.Click += click;
            menuStrip1.Items.Add(item);
            return item;
        }

        private void StyleToolbarItem(ToolStripMenuItem item, char glyph)
        {
            item.Font = ToolbarFont;
            Theme.Glyph(item, glyph, ToolbarIconSize);
            item.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            item.TextImageRelation = TextImageRelation.ImageAboveText;
            item.ImageScaling = ToolStripItemImageScaling.SizeToFit;
            item.Padding = new Padding(8, 4, 8, 3);
        }

        private void UpdateTrendButtons()
        {
            MarkOpen(GasTrendToolMenu, _gasTrendForm);
            MarkOpen(PressureTrendToolMenu, _pressureTrendForm);
            MarkOpen(MWPowerToolStripMenuItem, _mwPowerTrendForm);
            MarkOpen(temperatureTrendToolStripMenuItem, _temperatureTrendForm);
        }

        private void MarkOpen(ToolStripMenuItem item, TrendForm form)
        {
            bool open = _trendDock.IsShown(form);
            item.BackColor = open ? Theme.Current.ToolbarChecked : Color.Empty;
        }

        private TrendForm[] AllTrends
        {
            get { return new TrendForm[] { _gasTrendForm, _pressureTrendForm, _mwPowerTrendForm, _temperatureTrendForm }; }
        }

        private void ToggleTrend(TrendForm form)
        {
            if (_trendDock.IsShown(form))
            {
                _trendDock.CloseTrend(form);
                return;
            }

            if (!form.Recording)
                form.StartRecording(true);
            _trendDock.ShowTrend(form);
        }

        private void RestartTrends()
        {
            foreach (TrendForm form in AllTrends)
                form.StartRecording(true);
        }

        private void StopHiddenTrends()
        {
            if (_manualRunActive || _autoActive)
                return;

            foreach (TrendForm form in AllTrends)
                if (!_trendDock.IsShown(form))
                    form.StopRecording();
        }

        private T ShowSingleton<T>(T existing) where T : Form, new()
        {
            if (existing == null || existing.IsDisposed)
            {
                T created = new T();
                CenterOverMainWindow(created);
                created.Show(this);
                return created;
            }

            if (existing.WindowState == FormWindowState.Minimized)
                existing.WindowState = FormWindowState.Normal;

            existing.Activate();
            return existing;
        }

        private void CenterOverMainWindow(Form form)
        {
            Rectangle area = _fullScreen
                ? Screen.FromControl(this).Bounds
                : Screen.FromControl(this).WorkingArea;
            Rectangle owner = WindowState == FormWindowState.Minimized ? area : Bounds;

            int x = owner.X + (owner.Width - form.Width) / 2;
            int y = owner.Y + (owner.Height - form.Height) / 2;
            x = Math.Max(area.Left, Math.Min(x, area.Right - form.Width));
            y = Math.Max(area.Top, Math.Min(y, area.Bottom - form.Height));

            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(x, y);
        }

        private sealed class WorkspacePanel : Panel
        {
            private const int WS_EX_COMPOSITED = 0x02000000;
            private const int GWL_EXSTYLE = -20;
            private bool _composited;

            [DllImport("user32.dll")]
            private static extern int GetWindowLong(IntPtr hWnd, int index);

            [DllImport("user32.dll")]
            private static extern int SetWindowLong(IntPtr hWnd, int index, int value);

            public bool Composited
            {
                get { return _composited; }
                set
                {
                    if (_composited == value)
                        return;
                    _composited = value;
                    if (!IsHandleCreated)
                        return;
                    int style = GetWindowLong(Handle, GWL_EXSTYLE);
                    style = value ? style | WS_EX_COMPOSITED : style & ~WS_EX_COMPOSITED;
                    SetWindowLong(Handle, GWL_EXSTYLE, style);
                }
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams parameters = base.CreateParams;
                    if (_composited)
                        parameters.ExStyle |= WS_EX_COMPOSITED;
                    return parameters;
                }
            }
        }
    }
}
