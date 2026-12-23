namespace VaskoKeyGlow;

/// <summary>Диалог настроек: прозрачность, масштаб, затухание, схема клавиатуры.</summary>
public sealed class SettingsForm : Form
{
    public SettingsForm(Settings settings)
    {
        Text = "VaskoKeyGlow — настройки";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(320, 260);

        int y = 16;

        var lblOpacity = new Label { Text = "Прозрачность:", Left = 16, Top = y + 4, Width = 110 };
        var trackOpacity = new TrackBar
        {
            Left = 130, Top = y, Width = 170, Minimum = 10, Maximum = 100,
            Value = Math.Clamp(settings.OpacityPercent, 10, 100), TickFrequency = 10,
        };
        y += 48;

        var lblScale = new Label { Text = "Масштаб:", Left = 16, Top = y + 4, Width = 110 };
        var comboScale = new ComboBox
        {
            Left = 130, Top = y, Width = 170, DropDownStyle = ComboBoxStyle.DropDownList,
        };
        comboScale.Items.AddRange(new object[] { "S", "M", "L" });
        comboScale.SelectedItem = settings.Scale;
        if (comboScale.SelectedIndex < 0) comboScale.SelectedIndex = 1;
        y += 40;

        var chkFade = new CheckBox
        {
            Text = "Затухание при простое", Left = 16, Top = y, Width = 200,
            Checked = settings.FadeEnabled,
        };
        var numFade = new NumericUpDown
        {
            Left = 230, Top = y - 2, Width = 70, Minimum = 1, Maximum = 120,
            Value = Math.Clamp(settings.FadeSeconds, 1, 120),
        };
        var lblFadeSec = new Label { Text = "сек", Left = 302, Top = y + 2, Width = 20 };
        y += 36;

        var chkIso = new CheckBox
        {
            Text = "Схема ISO (доп. клавиша у левого Shift)", Left = 16, Top = y, Width = 290,
            Checked = settings.IsoLayout,
        };
        y += 44;

        var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 130, Top = y, Width = 80 };
        var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, Left = 220, Top = y, Width = 80 };

        btnOk.Click += (_, _) =>
        {
            settings.OpacityPercent = trackOpacity.Value;
            settings.Scale = comboScale.SelectedItem?.ToString() ?? "M";
            settings.FadeEnabled = chkFade.Checked;
            settings.FadeSeconds = (int)numFade.Value;
            settings.IsoLayout = chkIso.Checked;
        };

        Controls.AddRange(new Control[]
        {
            lblOpacity, trackOpacity, lblScale, comboScale,
            chkFade, numFade, lblFadeSec, chkIso, btnOk, btnCancel,
        });
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}
