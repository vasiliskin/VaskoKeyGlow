using System.Text;

namespace VaskoKeyGlow;

/// <summary>Тексты клавиш по текущей раскладке ОС (через ToUnicodeEx).</summary>
internal static class LayoutText
{
    public static IntPtr CurrentForegroundLayout()
    {
        IntPtr hkl = IntPtr.Zero;
        IntPtr hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd != IntPtr.Zero)
        {
            uint tid = NativeMethods.GetWindowThreadProcessId(hwnd, out _);
            if (tid != 0) hkl = NativeMethods.GetKeyboardLayout(tid);
        }
        if (hkl == IntPtr.Zero) hkl = NativeMethods.GetKeyboardLayout(0);
        return hkl;
    }

    /// <summary>Символ, который напечатает клавиша, или null (тогда показываем Fallback).</summary>
    public static string? GetText(int vk, IntPtr hkl, bool shift, bool capsLock)
    {
        try
        {
            uint sc = NativeMethods.MapVirtualKeyEx((uint)vk, NativeMethods.MAPVK_VK_TO_VSC, hkl);
            var state = new byte[256];
            if (shift) state[NativeMethods.VK_SHIFT] = 0x80;
            if (capsLock) state[NativeMethods.VK_CAPITAL] = 0x01;

            var sb = new StringBuilder(8);
            int rc = NativeMethods.ToUnicodeEx((uint)vk, sc, state, sb, sb.Capacity, 0, hkl);
            if (rc < 0)
            {
                // dead key: сбрасываем внутренний буфер, символ dead key показываем
                var clear = new StringBuilder(8);
                NativeMethods.ToUnicodeEx(NativeMethods.VK_SPACE, 0, new byte[256], clear, clear.Capacity, 0, hkl);
            }
            if (rc == 0) return null;
            string s = sb.ToString();
            return string.IsNullOrWhiteSpace(s) ? null : s;
        }
        catch
        {
            return null;
        }
    }
}
