using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;

namespace AnirTrim
{
    /// <summary>Runs a program's own uninstaller and reports success only when its Uninstall key is gone.</summary>
    public static class Uninstaller
    {
        const int UninstallerTimeoutMs = 15 * 60 * 1000;
        const int KeyRemovalWaitMs = 60 * 1000;

        public static void SplitCommand(string command, out string exe, out string args)
        {
            command = command.Trim();
            if (command.StartsWith("\""))
            {
                int close = command.IndexOf('"', 1);
                if (close > 0)
                {
                    exe = command.Substring(1, close - 1);
                    args = command.Substring(close + 1).Trim();
                    return;
                }
            }
            // Unquoted paths with spaces are common here: cut after the first ".exe" that ends a word.
            Match m = Regex.Match(command, @"\.exe(?=\s|$)", RegexOptions.IgnoreCase);
            int cut = m.Success ? m.Index + m.Length : command.IndexOf(' ');
            if (cut < 0) cut = command.Length;
            exe = command.Substring(0, cut);
            args = command.Substring(cut).Trim();
        }

        static bool IsChromeSetup(string exe, string args)
        {
            return exe.IndexOf(@"\Google\Chrome", StringComparison.OrdinalIgnoreCase) >= 0
                && exe.EndsWith(@"\setup.exe", StringComparison.OrdinalIgnoreCase)
                && args.IndexOf("--uninstall", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>setup.exe lives in Application\version\Installer; close only the chrome.exe under that Application folder.</summary>
        static void CloseChrome(string setupExe)
        {
            DirectoryInfo installer = Directory.GetParent(setupExe);
            if (installer == null || installer.Parent == null || installer.Parent.Parent == null) return;
            string root = installer.Parent.Parent.FullName + @"\";
            foreach (Process p in Process.GetProcessesByName("chrome"))
            {
                try
                {
                    if (p.MainModule.FileName.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    {
                        p.Kill();
                        p.WaitForExit(5000);
                    }
                }
                catch { }   // already gone, or not ours to open
                finally { p.Dispose(); }
            }
        }

        public static OpResult Run(InvItem it)
        {
            string exe, args;
            SplitCommand(Environment.ExpandEnvironmentVariables(it.ValueName), out exe, out args);

            if (Path.GetFileNameWithoutExtension(exe).Equals("msiexec", StringComparison.OrdinalIgnoreCase))
            {
                // MSI entries often register /I, which opens the repair/modify dialog instead of removing.
                args = Regex.Replace(args, @"/I\s*(?=\{)", "/X", RegexOptions.IgnoreCase);
                if (args.IndexOf("/norestart", StringComparison.OrdinalIgnoreCase) < 0) args += " /norestart";
            }
            else if (IsChromeSetup(exe, args))
            {
                if (args.IndexOf("--force-uninstall", StringComparison.OrdinalIgnoreCase) < 0) args += " --force-uninstall";
                CloseChrome(exe);
            }

            string ran = exe + " " + args;
            string exit = "unknown";
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = true;   // the uninstaller keeps its own window; no pipes for its children to hold open
            using (Process p = Process.Start(psi))
            {
                if (p != null)
                {
                    if (!p.WaitForExit(UninstallerTimeoutMs))
                        return OpResult.Bad("برنامج الإزالة لسه شغال، كمّله وبعدين اعمل تحديث للقايمة", ran);
                    exit = p.ExitCode.ToString();
                }
            }

            // Some uninstallers hand the work to a child process and exit at once.
            Stopwatch clock = Stopwatch.StartNew();
            while (Engine.KeyExists(Engine.HiveOf(it.Hive), it.Path) && clock.ElapsedMilliseconds < KeyRemovalWaitMs)
                Thread.Sleep(1000);

            string raw = ran + "\nexit code: " + exit;
            if (!Engine.KeyExists(Engine.HiveOf(it.Hive), it.Path))
                return OpResult.Good("البرنامج اتشال، ومتأكد من الرجستري", raw);
            if (exit == "3010")
                return OpResult.Bad("الإزالة محتاجة إعادة تشغيل علشان تكمل", raw);
            return OpResult.Bad("البرنامج لسه متسجل في ويندوز، الإزالة ماكملتش", raw);
        }
    }
}
