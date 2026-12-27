namespace DimOthers.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // One copy per user session.
        using var mutex = new Mutex(true, @"Local\dim-others-single-instance", out var first);
        if (!first)
        {
            MessageBox.Show("dim-others is already running. Look for its half-moon circle in the tray.", "dim-others");
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        TrayContext context;
        try { context = new TrayContext(); }
        catch (Exception) { return; } // the reason was already shown to the user
        Application.Run(context);
    }
}
