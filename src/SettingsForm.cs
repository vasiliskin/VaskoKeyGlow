using System.Text.Json;

namespace VaskoKeyGlow;

/// <summary>
/// Диалог настроек: прозрачность, масштаб, затухание, схема клавиатуры.
/// Изменения применяются сразу (живой предпросмотр); «Отмена» откатывает к снимку.
/// </summary>
public sealed class SettingsForm : Form
{
    private static readonly string[] ScaleValues = { "S", "M", "L" };
    private static readonly string[] ScaleNames = { "S — мелкий", "M — средний", "L — крупный" };
    private static readonly string[] EnterValues = { "ansi", "iso", "big" };
    private static readonly string[] EnterNames =
    {
        "Широкий, в один ряд (ANSI)",
        "Г-образный, на два ряда (ISO)",
        "Большой прямоугольный, на два ряда",
    };

    public SettingsForm(Settings settings, Action applyLive)
    {
        string snapshot = JsonSerializer.Serialize(settings);

        Text = "VaskoKeyGlow — настройки";
        Icon = AppIcon.Get();
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(360, 310);

        int y = 16;

        var lblOpacity = new Label { Left = 16, Top = y + 4, Width = 160 };
        var trackOpacity = new TrackBar
        {
            Left = 180, Top = y, Width = 160, Minimum = 10, Maximum = 100,
            Value = Math.Clamp(settings.OpacityPercent, 10, 100),
            TickFrequency = 10, SmallChange = 10, LargeChange = 10,
        };
        bool snapping = false;
        void UpdateOpacityLabel() =>
            lblOpacity.Text = $"Прозрачность: {trackOpacity.Value} %";
        UpdateOpacityLabel();
        trackOpacity.ValueChanged += (_, _) =>
        {
            if (snapping) return;
            int snapped = (int)Math.Round(trackOpacity.Value / 10.0) * 10;
            snapped = Math.Clamp(snapped, 10, 100);
            if (snapped != trackOpacity.Value)
            {
                snapping = true;
                trackOpacity.Value = snapped;
                snapping = false;
            }
            UpdateOpacityLabel();
            settings.OpacityPercent = snapped;
            applyLive();
        };
        y += 48;

        var lblScale = new Label { Text = "Масштаб:", Left = 16, Top = y + 4, Width = 160 };
        var comboScale = new ComboBox
        {
            Left = 180, Top = y, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList,
        };
        comboScale.Items.AddRange(ScaleNames);
        int scaleIndex = Array.IndexOf(ScaleValues, settings.Scale);
        comboScale.SelectedIndex = scaleIndex >= 0 ? scaleIndex : 1;
        comboScale.SelectedIndexChanged += (_, _) =>
        {
            settings.Scale = ScaleValues[comboScale.SelectedIndex];
            applyLive();
        };
        y += 40;

        var chkFade = new CheckBox
        {
            Text = "Затухание при простое", Left = 16, Top = y, Width = 210,
            Checked = settings.FadeEnabled,
        };
        var numFade = new NumericUpDown
        {
            Left = 235, Top = y - 2, Width = 70, Minimum = 1, Maximum = 120,
            Value = Math.Clamp(settings.FadeSeconds, 1, 120),
        };
        var lblFadeSec = new Label { Text = "сек", Left = 310, Top = y + 2, Width = 30 };
        chkFade.CheckedChanged += (_, _) => { settings.FadeEnabled = chkFade.Checked; applyLive(); };
        numFade.ValueChanged += (_, _) => { settings.FadeSeconds = (int)numFade.Value; applyLive(); };
        y += 36;

        var chkIso = new CheckBox
        {
            Text = "Доп. клавиша у левого Shift (ISO)", Left = 16, Top = y, Width = 330,
            Checked = settings.IsoLayout,
        };
        chkIso.CheckedChanged += (_, _) => { settings.IsoLayout = chkIso.Checked; applyLive(); };
        y += 36;

        var lblEnter = new Label { Text = "Клавиша Enter:", Left = 16, Top = y + 4, Width = 110 };
        var comboEnter = new ComboBox
        {
            Left = 130, Top = y, Width = 215, DropDownStyle = ComboBoxStyle.DropDownList,
        };
        comboEnter.Items.AddRange(EnterNames);
        int enterIndex = Array.IndexOf(EnterValues, settings.EnterStyle);
        comboEnter.SelectedIndex = enterIndex >= 0 ? enterIndex : 0;
        comboEnter.SelectedIndexChanged += (_, _) =>
        {
            settings.EnterStyle = EnterValues[comboEnter.SelectedIndex];
            applyLive();
        };
        y += 44;

        var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 160, Top = y, Width = 85 };
        var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Left = 255, Top = y, Width = 85 };

        btnCancel.Click += (_, _) =>
        {
            // Откат к снимку на момент открытия
            var original = JsonSerializer.Deserialize<Settings>(snapshot);
            if (original != null)
            {
                settings.OpacityPercent = original.OpacityPercent;
                settings.Scale = original.Scale;
                settings.FadeEnabled = original.FadeEnabled;
                settings.FadeSeconds = original.FadeSeconds;
                settings.IsoLayout = original.IsoLayout;
                settings.EnterStyle = original.EnterStyle;
                applyLive();
            }
        };

        Controls.AddRange(new Control[]
        {
            lblOpacity, trackOpacity, lblScale, comboScale,
            chkFade, numFade, lblFadeSec, chkIso, lblEnter, comboEnter, btnOk, btnCancel,
        });
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}
