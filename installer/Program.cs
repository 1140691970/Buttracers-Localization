using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ButtracersInstaller
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                AttachConsole(-1);
                return RunCli(args);
            }

            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InstallerForm());
            return 0;
        }

        private static int RunCli(string[] args)
        {
            string cmd = args[0].ToLowerInvariant();
            string dir = args.Length > 1 && !args[1].StartsWith("--") ? args[1] : SteamDetector.DetectPrimaryGameDir();
            string lang = "zh-CN";
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--lang")
                    lang = args[i + 1];
            }

            if (cmd == "--detect")
            {
                Console.WriteLine("DETECTED=" + dir);
                return string.IsNullOrEmpty(dir) ? 1 : 0;
            }
            if (cmd == "--status")
            {
                ModStatus st = ModManager.GetStatus(dir);
                Console.WriteLine(string.Format("DIR={0}|VALID={1}|INSTALLED={2}|LANGS={3}|BEPINEX={4}|RUNNING={5}|VER={6}",
                    dir, st.IsValidGameDir, st.IsModInstalled, st.LanguageCount, st.IsBepInExPresent, st.IsGameRunning, st.InstalledVersion));
                return st.IsValidGameDir ? 0 : 1;
            }
            if (cmd == "--install")
            {
                return ModManager.Install(dir, lang, Console.WriteLine) ? 0 : 1;
            }
            if (cmd == "--uninstall")
            {
                return ModManager.Uninstall(dir, Console.WriteLine) ? 0 : 1;
            }

            Console.WriteLine("Unknown argument: " + cmd);
            return 1;
        }
    }
}
