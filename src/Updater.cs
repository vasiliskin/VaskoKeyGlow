using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;

namespace VaskoKeyGlow;

public sealed class UpdateInfo
{
    public required Version Version { get; init; }
    public required string SetupUrl { get; init; }
    public required string PortableUrl { get; init; }
}

/// <summary>
/// Автообновление через GitHub Releases (сценарий как в VaskoTick):
/// проверка, фоновое скачивание, установка при перезапуске или при выходе.
/// </summary>
public static class Updater
{
    private const string ApiUrl = "https://api.github.com/repos/vasiliskin/VaskoKeyGlow/releases/latest";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("VaskoKeyGlow");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    public static Version CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);

    /// <summary>Установленная версия живёт в %LOCALAPPDATA%\Programs, portable — где угодно.</summary>
    public static bool IsInstalled =>
        AppContext.BaseDirectory.StartsWith(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
            StringComparison.OrdinalIgnoreCase);

    /// <summary>Новая версия из последнего релиза, либо null (нет новой / ошибка сети).</summary>
    public static async Task<UpdateInfo?> CheckAsync()
    {
        try
        {
            using var doc = JsonDocument.Parse(await Http.GetStringAsync(ApiUrl));
            var root = doc.RootElement;
            string tag = root.GetProperty("tag_name").GetString() ?? "";
            if (!Version.TryParse(tag.TrimStart('v'), out var latest)) return null;
            if (latest <= CurrentVersion) return null;

            string? setup = null, portable = null;
            foreach (var a in root.GetProperty("assets").EnumerateArray())
            {
                string name = a.GetProperty("name").GetString() ?? "";
                string url = a.GetProperty("browser_download_url").GetString() ?? "";
                if (name.EndsWith("-setup.exe")) setup = url;
                else if (name.EndsWith("-portable.zip")) portable = url;
            }
            if (setup == null || portable == null) return null;
            return new UpdateInfo { Version = latest, SetupUrl = setup, PortableUrl = portable };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Скачивает пакет обновления во временную папку.
    /// Установленная версия — setup.exe, portable — распакованный из zip новый exe.
    /// Возвращает путь к файлу или null при ошибке.
    /// </summary>
    public static async Task<string?> DownloadAsync(UpdateInfo info)
    {
        try
        {
            string dir = Path.Combine(Path.GetTempPath(), "VaskoKeyGlow-update");
            Directory.CreateDirectory(dir);

            if (IsInstalled)
            {
                string file = Path.Combine(dir, $"VaskoKeyGlow-{info.Version}-setup.exe");
                await DownloadTo(info.SetupUrl, file);
                return file;
            }

            string zip = Path.Combine(dir, "portable.zip");
            await DownloadTo(info.PortableUrl, zip);
            string exe = Path.Combine(dir, $"VaskoKeyGlow-{info.Version}.exe");
            using (var archive = ZipFile.OpenRead(zip))
            {
                var entry = archive.GetEntry("VaskoKeyGlow.exe")
                            ?? archive.Entries.First(e => e.Name.EndsWith(".exe"));
                entry.ExtractToFile(exe, overwrite: true);
            }
            return exe;
        }
        catch
        {
            return null;
        }
    }

    private static async Task DownloadTo(string url, string file)
    {
        await using var src = await Http.GetStreamAsync(url);
        await using var dst = File.Create(file);
        await src.CopyToAsync(dst);
    }

    /// <summary>
    /// Запускает cmd-скрипт: ждёт завершения текущего процесса (до ~15 с,
    /// затем принудительно снимает оставшиеся экземпляры),
    /// ставит обновление (silent-установщик или замена exe) и перезапускает приложение.
    /// </summary>
    public static void LaunchInstallerAndExit(string downloadedFile)
    {
        string exe = Application.ExecutablePath;
        string script = Path.Combine(Path.GetTempPath(), "vaskokeyglow-update.cmd");

        // Ждём завершения текущего процесса до ~15 секунд,
        // затем принудительно снимаем все оставшиеся экземпляры (страховка от гонок)
        string waitLoop =
            "set /a tries=0\r\n" +
            ":wait\r\n" +
            $"tasklist /FI \"PID eq {Environment.ProcessId}\" /NH | find /I \"VaskoKeyGlow\" >nul\r\n" +
            "if errorlevel 1 goto gone\r\n" +
            "set /a tries+=1\r\n" +
            "if %tries% geq 15 (taskkill /F /IM VaskoKeyGlow.exe >nul 2>&1 & goto gone)\r\n" +
            "timeout /t 1 /nobreak >nul\r\n" +
            "goto wait\r\n" +
            ":gone\r\n";

        string body = "@echo off\r\n" + waitLoop +
            (IsInstalled
                ? $"\"{downloadedFile}\" /VERYSILENT /NORESTART\r\n"
                : $"move /y \"{downloadedFile}\" \"{exe}\"\r\n") +
            $"start \"\" \"{exe}\"\r\n" +
            "del \"%~f0\"\r\n";

        File.WriteAllText(script, body);
        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/c \"" + script + "\"",
            CreateNoWindow = true,
            UseShellExecute = false,
        });
    }

    /// <summary>Журнал обновлений рядом с настройками (updates.log), для диагностики.</summary>
    public static void Log(string message)
    {
        try
        {
            string file = Path.Combine(AppContext.BaseDirectory, "updates.log");
            string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}";
            File.AppendAllText(file, line);
            var fi = new FileInfo(file);
            if (fi.Length > 200_000)
            {
                string tail = File.ReadAllText(file)[^100_000..];
                File.WriteAllText(file, tail);
            }
        }
        catch { /* журнал не критичен */ }
    }
}
