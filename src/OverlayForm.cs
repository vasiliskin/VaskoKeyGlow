namespace VaskoKeyGlow;

/// <summary>
/// Полупрозрачное окно-подсказка поверх всех окон.
/// Обычный режим: click-through. Перемещение: зажать Ctrl+Alt и тянуть мышью
/// или включить режим перемещения из трея.
/// </summary>
public sealed class OverlayForm : Form
{
    public const int HotkeyToggle = 1;
    public const int HotkeyOpacityUp = 2;
    public const int HotkeyOpacityDown = 3;

    public event Action<int>? HotkeyPressed;

    private readonly Settings _settings;
    private List<List<KeyDef>> _rows;
    private readonly Dictionary<int, string> _labels = new();
    private readonly HashSet<int> _pressed = new();

    private IntPtr _hkl = IntPtr.Zero;
    private bool _moveMode;
    private bool _interactive;   // окно принимает мышь (режим перемещения или зажатые Ctrl+Alt)
    private Point _dragOffset;
    private DateTime _lastActivity = DateTime.UtcNow;

    private readonly System.Windows.Forms.Timer _layoutTimer;
    private readonly System.Windows.Forms.Timer _fadeTimer;

    private const double MinFadeOpacity = 0.15;
    private double _targetOpacity;

    public OverlayForm(Settings settings)
    {
        _settings = settings;
        _rows = KeyboardModel.Build(settings.IsoLayout, settings.Enter);
        _targetOpacity = settings.OpacityPercent / 100.0;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(30, 30, 30);
        Opacity = _targetOpacity;
        SetStyle(ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint, true);

        ApplySizeAndPosition();

        _layoutTimer = new System.Windows.Forms.Timer { Interval = 500 };
        _layoutTimer.Tick += (_, _) => PollLayout();
        _layoutTimer.Start();

        _fadeTimer = new System.Windows.Forms.Timer { Interval = 50 };
        _fadeTimer.Tick += (_, _) => FadeStep();
        _fadeTimer.Start();
    }

    public bool MoveMode
    {
        get => _moveMode;
        set
        {
            _moveMode = value;
            UpdateInteractivity();
        }
    }

    private bool CtrlAltDown =>
        (_pressed.Contains(Vk.LCONTROL) || _pressed.Contains(Vk.RCONTROL)) &&
        (_pressed.Contains(Vk.LMENU) || _pressed.Contains(Vk.RMENU));

    /// <summary>
    /// Окно становится кликабельным в режиме перемещения или пока зажаты Ctrl+Alt.
    /// Пока идёт перетаскивание (Capture), интерактивность не отпускаем.
    /// </summary>
    private void UpdateInteractivity()
    {
        bool want = _moveMode || CtrlAltDown || (_interactive && Capture);
        if (want == _interactive) return;
        _interactive = want;
        ApplyClickThrough(!want);
        Invalidate();
    }

    public bool AnyKeyActive => _pressed.Count > 0;

    public void OnKey(int vk, bool isDown)
    {
        _lastActivity = DateTime.UtcNow;
        bool changed = isDown ? _pressed.Add(vk) : _pressed.Remove(vk);
        // VK_SHIFT без L/R приходит редко, но учтём
        if (vk == NativeMethods.VK_SHIFT)
        {
            if (isDown) { _pressed.Add(Vk.LSHIFT); changed = true; }
            else { _pressed.Remove(Vk.LSHIFT); _pressed.Remove(Vk.RSHIFT); changed = true; }
        }
        if (changed) RefreshLabels();
        UpdateInteractivity();
    }

    public void ApplySettings()
    {
        _rows = KeyboardModel.Build(_settings.IsoLayout, _settings.Enter);
        _targetOpacity = _settings.OpacityPercent / 100.0;
        Opacity = _targetOpacity;
        _lastActivity = DateTime.UtcNow;
        ApplySizeAndPosition(keepPosition: true);
        RefreshLabels();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.RegisterHotKey(Handle, HotkeyToggle,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, (uint)'K');
        NativeMethods.RegisterHotKey(Handle, HotkeyOpacityUp,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, (uint)Keys.Up);
        NativeMethods.RegisterHotKey(Handle, HotkeyOpacityDown,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, (uint)Keys.Down);
        RefreshLabels();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        NativeMethods.UnregisterHotKey(Handle, HotkeyToggle);
        NativeMethods.UnregisterHotKey(Handle, HotkeyOpacityUp);
        NativeMethods.UnregisterHotKey(Handle, HotkeyOpacityDown);
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY)
        {
            _lastActivity = DateTime.UtcNow;
            HotkeyPressed?.Invoke(m.WParam.ToInt32());
        }
        base.WndProc(ref m);
    }

    private void ApplyClickThrough(bool clickThrough)
    {
        if (!IsHandleCreated) return;
        int ex = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
        int updated = clickThrough ? ex | NativeMethods.WS_EX_TRANSPARENT
                                   : ex & ~NativeMethods.WS_EX_TRANSPARENT;
        NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, updated);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW
                        | NativeMethods.WS_EX_NOACTIVATE
                        | NativeMethods.WS_EX_LAYERED
                        | NativeMethods.WS_EX_TRANSPARENT;
            return cp;
        }
    }

    private void ApplySizeAndPosition(bool keepPosition = false)
    {
        int unit = _settings.KeyUnit;
        int gap = Math.Max(2, unit / 12);
        int pad = gap * 2;
        float maxWidth = _rows.Max(r => r.Sum(k => k.Width));
        Width = (int)(maxWidth * unit) + pad * 2 + gap;
        Height = _rows.Count * unit + (_rows.Count - 1) * gap + pad * 2;

        if (!keepPosition || _settings.PosX < 0)
        {
            if (_settings.PosX >= 0)
            {
                Location = new Point(_settings.PosX, _settings.PosY);
            }
            else
            {
                var wa = Screen.PrimaryScreen!.WorkingArea;
                Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Bottom - Height - 24);
            }
        }
    }

    private void PollLayout()
    {
        IntPtr hkl = LayoutText.CurrentForegroundLayout();
        if (hkl != IntPtr.Zero && hkl != _hkl)
        {
            _hkl = hkl;
            RefreshLabels();
        }
    }

    private bool ShiftDown => _pressed.Contains(Vk.LSHIFT) || _pressed.Contains(Vk.RSHIFT);
    private bool CapsOn => (NativeMethods.GetKeyState(Vk.CAPITAL) & 0x01) != 0;

    private void RefreshLabels()
    {
        if (_hkl == IntPtr.Zero) _hkl = LayoutText.CurrentForegroundLayout();
        _labels.Clear();
        foreach (var key in _rows.SelectMany(r => r))
        {
            if (key.IsModifier) { _labels[key.Vk] = key.Fallback; continue; }
            _labels[key.Vk] = LayoutText.GetText(key.Vk, _hkl, ShiftDown, CapsOn) ?? key.Fallback;
        }
        Invalidate();
    }

    private void FadeStep()
    {
        double user = _settings.OpacityPercent / 100.0;
        _targetOpacity = user;
        double desired = user;
        if (_settings.FadeEnabled && !_moveMode &&
            (DateTime.UtcNow - _lastActivity).TotalSeconds > _settings.FadeSeconds)
        {
            desired = Math.Min(user, MinFadeOpacity);
        }

        double current = Opacity;
        if (Math.Abs(current - desired) < 0.01)
        {
            if (Opacity != desired) Opacity = desired;
            return;
        }
        Opacity = current + (desired - current) * 0.35;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_interactive && e.Button == MouseButtons.Left)
        {
            _dragOffset = e.Location;
            Capture = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_interactive && Capture && e.Button == MouseButtons.Left)
        {
            Location = new Point(Location.X + e.X - _dragOffset.X, Location.Y + e.Y - _dragOffset.Y);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_interactive)
        {
            Capture = false;
            _settings.PosX = Location.X;
            _settings.PosY = Location.Y;
            _settings.Save();
            UpdateInteractivity(); // если Ctrl+Alt отпущены во время перетаскивания — вернуть click-through
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int unit = _settings.KeyUnit;
        int gap = Math.Max(2, unit / 12);
        int pad = gap * 2;

        using var bgBrush = new SolidBrush(Color.FromArgb(30, 30, 30));
        using var borderPen = new Pen(_interactive ? Color.OrangeRed : Color.FromArgb(90, 90, 90),
            _interactive ? 2 : 1);
        g.FillRectangle(bgBrush, ClientRectangle);
        g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

        using var font = new Font("Segoe UI", Math.Max(7f, unit * 0.28f), FontStyle.Bold);
        using var textBrush = new SolidBrush(Color.FromArgb(40, 40, 40));

        int y = pad;
        foreach (var row in _rows)
        {
            int x = pad;
            foreach (var key in row)
            {
                int w = (int)(key.Width * unit);
                int h = unit - gap + (key.RowSpan - 1) * (unit + gap);
                var rect = new Rectangle(x, y, w - gap, h);
                bool pressed = _pressed.Contains(key.Vk);

                Color baseColor = KeyboardModel.FingerColor(key.Finger);
                Color fill = pressed ? ControlPaint.Light(baseColor, 0.6f) : baseColor;

                using var keyBrush = new SolidBrush(fill);
                using var keyBorder = new Pen(pressed ? Color.White : Color.FromArgb(110, 110, 110),
                    pressed ? 2 : 1);

                if (key.LShape)
                {
                    // Г-образный Enter: верхняя часть поднимается на ряд вверх и шире на четверть юнита
                    int ext = unit / 4;
                    int rowH = unit + gap;
                    Point[] pts =
                    {
                        new(rect.X - ext, rect.Y - rowH),
                        new(rect.Right, rect.Y - rowH),
                        new(rect.Right, rect.Bottom),
                        new(rect.X, rect.Bottom),
                        new(rect.X, rect.Y),
                        new(rect.X - ext, rect.Y),
                    };
                    g.FillPolygon(keyBrush, pts);
                    g.DrawPolygon(keyBorder, pts);
                }
                else
                {
                    g.FillRectangle(keyBrush, rect);
                    g.DrawRectangle(keyBorder, rect);
                }

                string label = _labels.TryGetValue(key.Vk, out var l) ? l : key.Fallback;
                if (!string.IsNullOrEmpty(label))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(label, font, textBrush, rect, sf);
                }
                x += w;
            }
            y += unit + gap;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _layoutTimer.Stop();
        _fadeTimer.Stop();
        base.OnFormClosing(e);
    }
}
