using Microsoft.Win32;

namespace VaskoKeyGlow;

/// <summary>Трей-контекст приложения: иконка, меню, хук, горячие клавиши, автообновление.</summary>
public sealed class TrayApp : ApplicationContext
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "VaskoKeyGlow";

    private readonly Settings _settings;
    private readonly OverlayForm _overlay;
    private readonly KeyboardHook _hook = new();
    private readonly NotifyIcon _tray;
    private readonly ToolStripMenuItem _moveItem;
    private readonly ToolStripMenuItem _autostartItem;

    public TrayApp()
    {
        _settings = Settings.Load();
        _overlay = new OverlayForm(_settings);
        _overlay.HotkeyPressed += OnHotkey;

        _hook.KeyChanged += (vk, down) =>
        {
            if (_overlay.IsDisposed) return;
            try { _overlay.BeginInvoke(() => _overlay.OnKey(vk, down)); }
            catch (InvalidOperationException) { /* окно закрывается */ }
        };

        _moveItem = new ToolStripMenuItem("Переместить (режим настройки)") { CheckOnClick = true };
        _moveItem.CheckedChanged += (_, _) => _overlay.MoveMode = _moveItem.Checked;

        _autostartItem = new ToolStripMenuItem("Автозапуск с Windows") { CheckOnClick = true };
        _autostartItem.Checked = IsAutostartEnabled();
        _autostartItem.CheckedChanged += (_, _) => SetAutostart(_autostartItem.Checked);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Показать/скрыть (Ctrl+Alt+K)", null, (_, _) => ToggleVisible());
        menu.Items.Add(_moveItem);
        menu.Items.Add("Настройки…", null, (_, _) => OpenSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Проверить обновления…", null, async (_, _) => await CheckUpdates(manual: true));
        menu.Items.Add("О программе", null, (_, _) => { using var f = new AboutForm(); f.ShowDialog(); });
        menu.Items.Add(_autostartItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => Exit());

        _tray = new NotifyIcon
        {
            Icon = CreateIcon(),
            Text = "VaskoKeyGlow — подсказка клавиатуры",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ToggleVisible();

        try { _hook.Start(); }
        catch (Exception ex)
        {
            MessageBox.Show("Хук клавиатуры не установлен: " + ex.Message,
                "VaskoKeyGlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        _overlay.Show();

        // Автообновление: первая проверка через 15 секунд, дальше — каждые 4 часа
        _ = Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(15));
            await CheckUpdates(manual: false);
        });
        _updateTimer = new System.Threading.Timer(
            _ => _ = CheckUpdates(manual: false),
            null,
            TimeSpan.FromHours(4),
            TimeSpan.FromHours(4));
    }

    private System.Threading.Timer? _updateTimer;
    private bool _updateChecking;
    private string? _pendingUpdateFile;

    private async Task CheckUpdates(bool manual)
    {
        if (_updateChecking) return;
        _updateChecking = true;
        try
        {
            var info = await Updater.CheckAsync();
            if (info == null)
            {
                if (manual)
                    MessageBox.Show($"У вас последняя версия — {Updater.CurrentVersion}.",
                        "VaskoKeyGlow", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Updater.Log($"найдена версия {info.Version}, скачиваю");
            string? file = await Updater.DownloadAsync(info);
            if (file == null)
            {
                Updater.Log("не удалось скачать обновление");
                if (manual)
                    MessageBox.Show("Не удалось скачать обновление. Попробуйте позже.",
                        "VaskoKeyGlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _pendingUpdateFile = file;
            Updater.Log($"версия {info.Version} скачана, предлагаю перезапуск");
            var choice = MessageBox.Show(
                $"Обновление {info.Version} готово.\n\nПерезапустить сейчас и установить? " +
                "Если выбрать «Нет», обновление установится при следующем выходе из приложения.",
                "VaskoKeyGlow", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (choice == DialogResult.Yes)
            {
                Updater.LaunchInstallerAndExit(file);
                Exit();
            }
        }
        finally
        {
            _updateChecking = false;
        }
    }

    private void OnHotkey(int id)
    {
        switch (id)
        {
            case OverlayForm.HotkeyToggle:
                ToggleVisible();
                break;
            case OverlayForm.HotkeyOpacityUp:
                ChangeOpacity(+10);
                break;
            case OverlayForm.HotkeyOpacityDown:
                ChangeOpacity(-10);
                break;
        }
    }

    private void ToggleVisible() => _overlay.Visible = !_overlay.Visible;

    private void ChangeOpacity(int delta)
    {
        _settings.OpacityPercent = Math.Clamp(_settings.OpacityPercent + delta, 10, 100);
        _settings.Save();
        _overlay.ApplySettings();
    }

    private void OpenSettings()
    {
        using var form = new SettingsForm(_settings, () => _overlay.ApplySettings());
        if (form.ShowDialog() == DialogResult.OK) _settings.Save();
        _overlay.ApplySettings(); // на случай отката после «Отмены»
    }

    private static bool IsAutostartEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(RunValueName) is string;
    }

    private static void SetAutostart(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key == null) return;
            if (enable) key.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"");
            else key.DeleteValue(RunValueName, throwOnMissingValue: false);
        }
        catch { /* нет доступа к реестру */ }
    }

    private void Exit()
    {
        // Отложенное обновление — ставим при выходе (как autoInstallOnAppQuit в VaskoTick)
        if (_pendingUpdateFile != null)
        {
            Updater.Log("установка отложенного обновления при выходе");
            Updater.LaunchInstallerAndExit(_pendingUpdateFile);
        }
        _settings.PosX = _overlay.Location.X;
        _settings.PosY = _overlay.Location.Y;
        _settings.Save();
        _tray.Visible = false;
        _hook.Dispose();
        _overlay.Close();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tray.Dispose();
            _hook.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <summary>Простая иконка трея, генерируется в рантайме (без файла ресурсов).</summary>
    private static Icon CreateIcon()
    {
        var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(70, 130, 200));
            using var font = new Font("Segoe UI", 16, FontStyle.Bold, GraphicsUnit.Pixel);
            using var brush = new SolidBrush(Color.White);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("VK", font, brush, new Rectangle(0, 0, 32, 32), sf);
        }
        IntPtr hIcon = bmp.GetHicon();
        var icon = Icon.FromHandle(hIcon);
        bmp.Dispose();
        return icon;
    }
}
