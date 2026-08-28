using System.Threading;

namespace GTA6Presence;

internal static class Program
{
    private const string MutexName = "Local\\GTA6Presence-69CFD13A-1733-44D2-B480-D6C6A8B24EE8";

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, MutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show(
                "Grand Theft Auto VI Presence は既に起動しています。\nタスクトレイを確認してください。",
                "Grand Theft Auto VI",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new PresenceApplicationContext());
    }
}
