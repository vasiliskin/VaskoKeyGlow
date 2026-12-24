using System.Reflection;

namespace VaskoKeyGlow;

/// <summary>Единая иконка приложения (трей, окна). Грузится один раз из встроенного ресурса.</summary>
public static class AppIcon
{
    private static Icon? _cached;

    public static Icon Get()
    {
        if (_cached != null) return _cached;
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream("VaskoKeyGlow.assets.icon.png");
            if (stream != null)
            {
                using var bmp = new Bitmap(stream);
                _cached = Icon.FromHandle(bmp.GetHicon());
                return _cached;
            }
        }
        catch { /* ниже — запасной вариант */ }

        // Фолбэк: сгенерированная плашка
        var fallback = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(fallback))
        {
            g.Clear(Color.FromArgb(34, 38, 47));
            using var brush = new SolidBrush(Color.FromArgb(240, 168, 60));
            g.FillRectangle(brush, 6, 10, 20, 12);
        }
        _cached = Icon.FromHandle(fallback.GetHicon());
        return _cached;
    }
}
