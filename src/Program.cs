using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WoWLocaleSwitcher
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        private static void EnableHighDpi()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch { }
            try
            {
                SetProcessDPIAware();
            }
            catch { }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            EnableHighDpi();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args != null && args.Length > 0)
                return RunCliMode(args);

            Application.Run(new MainForm());
            return 0;
        }

        private static int RunCliMode(string[] args)
        {
            string uid = null;
            string localeArg = null;
            string textArg = null;
            string audioArg = null;
            string rootArg = null;
            bool ensureVoice = true;
            bool skipStop = false;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].Trim();
                string al = a.ToLowerInvariant();
                if ((al == "--uid" || al == "-uid") && i + 1 < args.Length)
                    uid = args[++i];
                else if ((al == "--locale" || al == "-locale" || al == "-l") && i + 1 < args.Length)
                    localeArg = args[++i];
                else if ((al == "--text" || al == "-text" || al == "--textlocale") && i + 1 < args.Length)
                    textArg = args[++i];
                else if ((al == "--audio" || al == "-audio" || al == "--audiolocale") && i + 1 < args.Length)
                    audioArg = args[++i];
                else if ((al == "--root" || al == "-root") && i + 1 < args.Length)
                    rootArg = args[++i];
                else if (al == "--voice" || al == "-voice")
                    ensureVoice = true;
                else if (al == "--novoice" || al == "-novoice")
                    ensureVoice = false;
                else if (al == "--nostop" || al == "-nostop")
                    skipStop = true;
                else if (WowCore.NormalizeLocale(a) != null && string.IsNullOrEmpty(localeArg) && string.IsNullOrEmpty(textArg))
                    localeArg = a;
            }

            string textLocale = WowCore.NormalizeLocale(!string.IsNullOrEmpty(textArg) ? textArg : localeArg);
            string audioLocale = WowCore.NormalizeLocale(!string.IsNullOrEmpty(audioArg) ? audioArg : (!string.IsNullOrEmpty(localeArg) ? localeArg : textLocale));

            if (string.IsNullOrEmpty(textLocale))
            {
                Application.Run(new MainForm());
                return 0;
            }
            if (string.IsNullOrEmpty(audioLocale))
                audioLocale = textLocale;

            AppSettings settings = AppSettings.Load();
            string searchRoot = !string.IsNullOrEmpty(rootArg) ? rootArg : settings.CustomRootDir;
            List<WowClientInfo> clients = WowCore.DiscoverClients(searchRoot);

            WowClientInfo target = null;
            string wantedUid = !string.IsNullOrEmpty(uid) ? uid : settings.LastUid;
            string normRoot = string.IsNullOrEmpty(rootArg) ? "" : rootArg.Trim().Replace('/', '\\').TrimEnd('\\');
            if (!string.IsNullOrEmpty(normRoot))
            {
                for (int i = 0; i < clients.Count; i++)
                {
                    if (string.Equals(clients[i].ProductUid, wantedUid, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(clients[i].RootDir, normRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        target = clients[i];
                        break;
                    }
                }
            }
            if (target == null)
            {
                for (int i = 0; i < clients.Count; i++)
                {
                    if (string.Equals(clients[i].ProductUid, wantedUid, StringComparison.OrdinalIgnoreCase))
                    {
                        target = clients[i];
                        break;
                    }
                }
            }
            if (target == null && clients.Count > 0)
                target = clients[0];

            if (target == null)
            {
                MessageBox.Show(
                    "未能自动检测到魔兽世界客户端，请直接双击打开主界面手动指定目录。",
                    "魔兽世界语言切换器",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return 2;
            }

            try
            {
                WowCore.SwitchAndLaunch(target, textLocale, audioLocale, ensureVoice, skipStop, true, null);
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "切换或启动失败：\r\n" + ex.Message,
                    "魔兽世界语言切换器",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
