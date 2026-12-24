using System.Diagnostics;

namespace VaskoKeyGlow;

/// <summary>Окно «О программе»: версия, почта автора, ссылка на репозиторий.</summary>
public sealed class AboutForm : Form
{
    private const string Email = "mr.vasiliskin@hotmail.com";
    private const string RepoUrl = "https://github.com/vasiliskin/VaskoKeyGlow";

    public AboutForm()
    {
        Text = "О программе — VaskoKeyGlow";
        Icon = AppIcon.Get();
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(380, 200);

        var lblName = new Label
        {
            Text = "VaskoKeyGlow",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            Left = 20, Top = 18, Width = 340,
        };
        var lblDesc = new Label
        {
            Text = "Оверлей-подсказка для слепой печати.",
            Left = 20, Top = 52, Width = 340,
        };
        var lblVersion = new Label
        {
            Text = $"Версия: {Updater.CurrentVersion}",
            Left = 20, Top = 78, Width = 340,
        };

        var linkMail = new LinkLabel { Text = Email, Left = 20, Top = 106, Width = 340 };
        linkMail.LinkClicked += (_, _) => Open($"mailto:{Email}");
        var linkRepo = new LinkLabel { Text = RepoUrl, Left = 20, Top = 130, Width = 340 };
        linkRepo.LinkClicked += (_, _) => Open(RepoUrl);

        var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 275, Top = 160, Width = 85 };

        Controls.AddRange(new Control[] { lblName, lblDesc, lblVersion, linkMail, linkRepo, btnOk });
        AcceptButton = btnOk;
        CancelButton = btnOk;
    }

    private static void Open(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { /* нет браузера/почтовика — молча */ }
    }
}
