namespace FuelTracker;

internal static class Program
{
    // Vstupni bod aplikace
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Form1());
    }
}
