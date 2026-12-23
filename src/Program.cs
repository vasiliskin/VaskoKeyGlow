namespace VaskoKeyGlow;

internal static class Program
{
    private static Mutex? _singleInstance;

    [STAThread]
    private static void Main()
    {
        // Защита от второго экземпляра (в т.ч. при гонке во время автообновления)
        _singleInstance = new Mutex(initiallyOwned: true, @"Local\VaskoKeyGlow.SingleInstance",
            out bool created);
        if (!created)
        {
            _singleInstance.Dispose();
            return; // уже запущен — молча выходим
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
        GC.KeepAlive(_singleInstance);
    }
}
