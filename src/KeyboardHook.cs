using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VaskoKeyGlow;

/// <summary>Глобальный low-level хук клавиатуры. Обработчик мгновенно отдаёт управление.</summary>
public sealed class KeyboardHook : IDisposable
{
    /// <summary>(vkCode, isDown)</summary>
    public event Action<int, bool>? KeyChanged;

    private IntPtr _hook = IntPtr.Zero;
    private NativeMethods.LowLevelKeyboardProc? _proc;

    public void Start()
    {
        _proc = HookProc;
        using var process = Process.GetCurrentProcess();
        using var module = process.MainModule!;
        _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _proc,
            NativeMethods.GetModuleHandle(module.ModuleName!), 0);
        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException("Не удалось установить хук клавиатуры: " +
                Marshal.GetLastWin32Error());
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            bool down = msg is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN;
            bool up = msg is NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP;
            if (down || up)
            {
                var data = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
                KeyChanged?.Invoke((int)data.vkCode, down);
            }
        }
        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }
}
