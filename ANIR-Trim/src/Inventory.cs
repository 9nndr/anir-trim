using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace AnirTrim
{
    public enum Cat
    {
        Program,
        Appx,
        Service,
        Task,
        Feature,
        Startup
    }

    /// <summary>One real thing found on this PC.</summary>
    public class InvItem
    {
        public Cat Cat;
        public string Key = "";      // service name, task path, feature name, package name, uninstall key, startup id
        public string Name = "";
        public string Detail = "";
        public string State = "";
        public bool Actionable = true;
        public string Why = "";      // why it is refused
        public bool OneWay;
        public Risk Risk = Risk.Medium;
        public string Note = "";

        // service / startup
        public string Hive = "";
        public string Path = "";
        public string ValueName = "";

        /// <summary>Windows, Microsoft or Third-party.</summary>
        public string Origin = "Windows";

        /// <summary>Where to get a real icon from, when Windows has one.</summary>
        public string IconPath = "";

        public bool Checked;
    }

    public static class Inventory
    {
        /// <summary>Services Windows cannot run without. The tool refuses to touch them.</summary>
        static readonly HashSet<string> CriticalServices = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RpcSs", "RpcEptMapper", "DcomLaunch", "LSM", "SamSs", "Winlogon", "ProfSvc", "UserManager",
            "Schedule", "EventLog", "PlugPlay", "Power", "gpsvc", "Winmgmt", "CryptSvc", "BFE", "mpssvc",
            "nsi", "Dhcp", "Dnscache", "LanmanWorkstation", "LanmanServer", "Themes", "Audiosrv",
            "AudioEndpointBuilder", "WlanSvc", "wuauserv", "UsoSvc", "WaaSMedicSvc", "WinDefend",
            "SecurityHealthService", "TrustedInstaller", "SystemEventsBroker", "BrokerInfrastructure",
            "StateRepository", "TextInputManagementService", "CoreMessagingRegistrar", "SysMain",
            "TermService", "SessionEnv", "UmRdpService", "IKEEXT", "PolicyAgent", "SENS", "W32Time",
            "ShellHWDetection", "StorSvc", "TimeBrokerSvc", "WpnService", "DsmSvc", "DeviceInstall",
            "DiagTrack", "WSearch", "WerSvc", "Spooler", "VSS", "swprv", "NcaSvc", "netprofm",
            "Dhcp", "Dnscache", "mDNSResponder", "NlaSvc", "iphlpsvc", "WinHttpAutoProxySvc"
        };

        static readonly HashSet<string> GreenServices = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Fax", "RetailDemo", "RemoteRegistry", "WMPNetworkSvc", "MapsBroker", "PhoneSvc",
            "dmwappushservice", "DiagTrack", "TrkWks", "WbioSrvc", "SDRSVC", "lltdsvc", "RemoteAccess",
            "TabletInputService", "SensorService", "SensrSvc", "SensorDataService", "PcaSvc",
            "WpcMonSvc", "AssignedAccessManagerSvc", "WalletService", "XblGameSave", "XboxNetApiSvc"
        };

        static readonly HashSet<string> GreenTasks = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
            @"\Microsoft\Windows\Application Experience\ProgramDataUpdater",
            @"\Microsoft\Windows\Application Experience\StartupAppTask",
            @"\Microsoft\Windows\Application Experience\PcaPatchDbTask",
            @"\Microsoft\Windows\Application Experience\MareBackup",
            @"\Microsoft\Windows\Autochk\Proxy",
            @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
            @"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip",
            @"\Microsoft\Windows\Customer Experience Improvement Program\KernelCeipTask",
            @"\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector",
            @"\Microsoft\Windows\Feedback\Siuf\DmClient",
            @"\Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload",
            @"\Microsoft\Windows\CloudExperienceHost\CreateObjectTask",
            @"\Microsoft\Windows\Device Information\Device",
            @"\Microsoft\Windows\Windows Error Reporting\QueueReporting"
        };

        static readonly HashSet<string> JunkApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Microsoft.BingWeather", "Microsoft.BingNews", "Microsoft.GetHelp", "Microsoft.Getstarted",
            "Microsoft.MicrosoftOfficeHub", "Microsoft.MicrosoftSolitaireCollection", "Microsoft.Microsoft3DViewer",
            "Microsoft.MSPaint", "Microsoft.MixedReality.Portal", "Microsoft.OneConnect", "Microsoft.Wallet",
            "Microsoft.Print3D", "Microsoft.YourPhone", "Microsoft.People", "Microsoft.Todos",
            "Microsoft.WindowsFeedbackHub", "Microsoft.WindowsMaps", "Microsoft.SkypeApp", "MicrosoftTeams",
            "Microsoft.549981C3F5F10", "Microsoft.Clipchamp", "Clipchamp.Clipchamp"
        };

        static readonly HashSet<string> LockedFeatures = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MicrosoftWindowsPowerShellV2", "MicrosoftWindowsPowerShellV2Root"
        };

        static readonly string[] CriticalTaskRoots =
        {
            @"\Microsoft\Windows\UpdateOrchestrator",
            @"\Microsoft\Windows\WindowsUpdate",
            @"\Microsoft\Windows\Defender",
            @"\Microsoft\Windows\TaskScheduler",
            @"\Microsoft\Windows\WaaSMedic",
            @"\Microsoft\Windows\InstallService",
            @"\Microsoft\Windows\Servicing"
        };

        // ------------------------------------------------------------ programs

        public static List<InvItem> Programs()
        {
            List<InvItem> list = new List<InvItem>();
            string[] roots =
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            List<string> hives = new List<string> { "HKLM", "HKCU" };
            foreach (string hiveName in hives)
            {
                RegistryHive hive = hiveName == "HKCU" ? RegistryHive.CurrentUser : RegistryHive.LocalMachine;
                foreach (string root in roots)
                {
                    if (hive == RegistryHive.CurrentUser && root.Contains("WOW6432Node")) continue;
                    try
                    {
                        using (RegistryKey b = RegistryKey.OpenBaseKey(hive, Engine.View))
                        using (RegistryKey k = b.OpenSubKey(root))
                        {
                            if (k == null) continue;
                            foreach (string sub in k.GetSubKeyNames())
                            {
                                try
                                {
                                    using (RegistryKey e = k.OpenSubKey(sub))
                                    {
                                        if (e == null) continue;
                                        string name = Convert.ToString(e.GetValue("DisplayName", ""));
                                        if (string.IsNullOrWhiteSpace(name)) continue;
                                        if (Convert.ToInt32(e.GetValue("SystemComponent", 0)) == 1) continue;
                                        if (e.GetValue("ParentKeyName") != null) continue;   // update, not a program
                                        string uninstall = Convert.ToString(e.GetValue("QuietUninstallString", ""));
                                        if (string.IsNullOrEmpty(uninstall)) uninstall = Convert.ToString(e.GetValue("UninstallString", ""));

                                        InvItem it = new InvItem();
                                        it.Cat = Cat.Program;
                                        it.Name = name;
                                        it.Hive = hiveName;
                                        it.Path = root + "\\" + sub;
                                        it.Key = hiveName + "\\" + it.Path;
                                        it.Detail = Join(
                                            Convert.ToString(e.GetValue("Publisher", "")),
                                            "v" + Convert.ToString(e.GetValue("DisplayVersion", "")),
                                            Size(Convert.ToInt32(e.GetValue("EstimatedSize", 0))));
                                        it.State = string.IsNullOrEmpty(uninstall) ? "no uninstaller" : "installed";
                                        it.Actionable = !string.IsNullOrEmpty(uninstall);
                                        if (!it.Actionable) it.Why = "This entry has no uninstaller. Remove it from its own folder or with its own setup file.";
                                        it.OneWay = true;
                                        it.Risk = Risk.Medium;
                                        it.Note = uninstall;
                                        it.ValueName = uninstall;
                                        string publisher = Convert.ToString(e.GetValue("Publisher", ""));
                                        it.Origin = publisher.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0
                                            ? "Microsoft" : "Third-party";
                                        string displayIcon = Convert.ToString(e.GetValue("DisplayIcon", ""));
                                        if (!string.IsNullOrEmpty(displayIcon))
                                            it.IconPath = displayIcon.Split(',')[0].Trim('"', ' ');
                                        if (string.IsNullOrEmpty(it.IconPath) || !File.Exists(it.IconPath))
                                            it.IconPath = Glyphs.ExeFromCommand(uninstall);
                                        list.Add(it);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }
            list.Sort(delegate (InvItem a, InvItem b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return list;
        }

        static string Size(int kb)
        {
            if (kb <= 0) return "";
            if (kb < 1024) return kb + " KB";
            return (kb / 1024) + " MB";
        }

        static string Join(params string[] parts)
        {
            List<string> keep = new List<string>();
            foreach (string p in parts)
                if (!string.IsNullOrEmpty(p) && p != "v") keep.Add(p);
            return string.Join("  ·  ", keep.ToArray());
        }

        // ------------------------------------------------------------ built-in apps

        public static List<InvItem> Apps()
        {
            List<InvItem> list = new List<InvItem>();
            const string script =
                "$ErrorActionPreference='SilentlyContinue'\n" +
                "Get-AppxPackage -AllUsers | ForEach-Object {\n" +
                "  $nr=$false; $fr=$false\n" +
                "  try { $nr = [bool]$_.NonRemovable } catch {}\n" +
                "  try { $fr = [bool]$_.IsFramework } catch {}\n" +
                "  if(-not $fr){ $_.Name + \"`t\" + $_.Version + \"`t\" + $_.Architecture + \"`t\" + $nr + \"`t\" + $_.Logo }\n" +
                "}\n";
            string outp = Engine.RunPowerShell(script, 180000);
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in outp.Split('\n'))
            {
                string[] f = line.Trim().Split('\t');
                if (f.Length < 1 || string.IsNullOrWhiteSpace(f[0])) continue;
                string name = f[0].Trim();
                if (!name.Contains(".")) continue;
                if (!seen.Add(name)) continue;

                InvItem it = new InvItem();
                it.Cat = Cat.Appx;
                it.Key = name;
                it.Name = name;
                it.Detail = Join(f.Length > 1 ? "v" + f[1].Trim() : "", f.Length > 2 ? f[2].Trim() : "");
                it.State = "installed";
                it.OneWay = true;
                it.Risk = Risk.Low;
                it.Origin = name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase) ||
                            name.StartsWith("MicrosoftCorporation", StringComparison.OrdinalIgnoreCase) ||
                            name.StartsWith("MicrosoftTeams", StringComparison.OrdinalIgnoreCase) ||
                            name.StartsWith("microsoft.windows", StringComparison.OrdinalIgnoreCase) ||
                            name.StartsWith("Microsoft.Store", StringComparison.OrdinalIgnoreCase)
                    ? "Microsoft" : "Third-party";
                if (f.Length > 4) it.IconPath = f[4].Trim();
                it.Note = "Uninstalled for every account. Comes back only from the Microsoft Store.";
                if (f.Length > 3 && f[3].Trim().Equals("True", StringComparison.OrdinalIgnoreCase))
                {
                    it.Actionable = false;
                    it.Why = "Windows marks this app as not removable.";
                    it.Risk = Risk.High;
                }
                if (JunkApps.Contains(name)) it.Risk = Risk.Low;
                else if (it.Actionable) it.Risk = Risk.Medium;
                list.Add(it);
            }
            // If the detailed read came back short while the engine holds a real list,
            // show the engine's list rather than an empty tab.
            if (list.Count < 5 && Engine.AppxReadOk && Engine.Packages.Count > list.Count)
            {
                list.Clear();
                foreach (AppxMatcher.Package p in Engine.Packages)
                {
                    InvItem it = new InvItem();
                    it.Cat = Cat.Appx;
                    it.Key = p.Name;
                    it.Name = p.Name;
                    it.Detail = p.Full;
                    it.State = "installed";
                    it.OneWay = true;
                    it.Risk = Risk.Medium;
                    it.Origin = p.Name.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase) ? "Microsoft" : "Third-party";
                    it.Note = "Uninstalled for every account. Comes back only from the Microsoft Store.";
                    list.Add(it);
                }
            }

            list.Sort(delegate (InvItem a, InvItem b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return list;
        }

        // ------------------------------------------------------------ services

        public static List<InvItem> Services()
        {
            List<InvItem> list = new List<InvItem>();
            try
            {
                using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, Engine.View))
                using (RegistryKey k = b.OpenSubKey(@"SYSTEM\CurrentControlSet\Services"))
                {
                    if (k == null) return list;
                    foreach (string name in k.GetSubKeyNames())
                    {
                        try
                        {
                            using (RegistryKey s = k.OpenSubKey(name))
                            {
                                if (s == null) continue;
                                object t = s.GetValue("Type");
                                if (t == null) continue;
                                int type = Convert.ToInt32(t, CultureInfo.InvariantCulture);
                                if ((type & 0x30) == 0) continue;   // drivers, not services

                                object startObj = s.GetValue("Start");
                                if (startObj == null) continue;
                                int start = Convert.ToInt32(startObj, CultureInfo.InvariantCulture);

                                string display = Convert.ToString(s.GetValue("DisplayName", name));
                                if (display.StartsWith("@")) display = "";

                                InvItem it = new InvItem();
                                it.Cat = Cat.Service;
                                it.Key = name;
                                it.Name = name;
                                it.Detail = display;
                                it.State = StartName(start);
                                it.Risk = Risk.Medium;
                                it.OneWay = false;
                                it.Note = "Startup type: " + StartName(start) + ". Disabling stops it starting with Windows.";
                                string imagePath = Convert.ToString(s.GetValue("ImagePath", ""));
                                try { imagePath = Environment.ExpandEnvironmentVariables(imagePath).Trim('"'); } catch { }
                                it.Origin = imagePath.IndexOf(@"\Windows\", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                            imagePath.Length == 0
                                    ? "Windows" : "Third-party";
                                if (GreenServices.Contains(name)) it.Risk = Risk.Low;
                                if (CriticalServices.Contains(name))
                                {
                                    it.Actionable = false;
                                    it.Why = "Windows needs this service to start, sign in or stay updated.";
                                    it.Risk = Risk.High;
                                }
                                if (start == 4) it.State = "disabled";
                                list.Add(it);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            list.Sort(delegate (InvItem a, InvItem b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return list;
        }

        public static string StartName(int start)
        {
            switch (start)
            {
                case 0:
                case 1: return "boot";
                case 2: return "automatic";
                case 3: return "manual";
                case 4: return "disabled";
                default: return "unknown";
            }
        }

        // ------------------------------------------------------------ scheduled tasks

        public static List<InvItem> Tasks()
        {
            List<InvItem> list = new List<InvItem>();
            string outp = Engine.Run("schtasks.exe", "/Query /FO CSV", 120000);
            string[] lines = outp.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("\"TaskName\"", StringComparison.OrdinalIgnoreCase)) continue;
                List<string> f = Csv(line);
                if (f.Count < 3) continue;
                string path = f[0];
                if (string.IsNullOrWhiteSpace(path) || path == "\\" || !path.StartsWith("\\")) continue;

                InvItem it = new InvItem();
                it.Cat = Cat.Task;
                it.Key = path;
                it.Name = path;
                it.Detail = "next: " + f[1];
                it.State = f[2].ToLowerInvariant();
                it.Risk = Risk.Medium;
                it.Origin = path.StartsWith(@"\Microsoft\", StringComparison.OrdinalIgnoreCase) ? "Windows" : "Third-party";
                if (GreenTasks.Contains(path)) it.Risk = Risk.Low;
                it.OneWay = false;
                it.Note = "Disabling stops the task running. Windows Update, Defender and the scheduler itself are refused here.";
                foreach (string root in CriticalTaskRoots)
                {
                    if (path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    {
                        it.Actionable = false;
                        it.Why = "Part of Windows Update, Defender or the task scheduler itself.";
                        it.Risk = Risk.High;
                    }
                }
                list.Add(it);
            }
            list.Sort(delegate (InvItem a, InvItem b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return list;
        }

        static List<string> Csv(string line)
        {
            List<string> f = new List<string>();
            StringBuilder cur = new StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (q)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                    else if (c == '"') q = false;
                    else cur.Append(c);
                }
                else if (c == '"') q = true;
                else if (c == ',') { f.Add(cur.ToString()); cur.Length = 0; }
                else cur.Append(c);
            }
            f.Add(cur.ToString());
            return f;
        }

        // ------------------------------------------------------------ windows features

        public static List<InvItem> Features()
        {
            List<InvItem> list = new List<InvItem>();
            const string script =
                "$ErrorActionPreference='SilentlyContinue'\n" +
                "Get-WindowsOptionalFeature -Online | ForEach-Object { $_.FeatureName + \"`t\" + $_.State }\n";
            string outp = Engine.RunPowerShell(script, 180000);
            foreach (string line in outp.Split('\n'))
            {
                string[] f = line.Trim().Split('\t');
                if (f.Length < 2) continue;
                string name = f[0].Trim();
                if (name.Length == 0 || name.IndexOf(' ') >= 0) continue;
                AddFeature(list, name, f[1].Trim());
            }

            if (list.Count == 0)
            {
                // Fallback for builds where the DISM module will not load.
                string dism = Engine.Run(Engine.Sys32("dism.exe"), "/Online /Get-Features /Format:Table", 300000);
                string name = null;
                foreach (string raw in dism.Split('\n'))
                {
                    string l = raw.Trim();
                    if (l.StartsWith("Feature Name", StringComparison.OrdinalIgnoreCase))
                    {
                        int c = l.IndexOf(':');
                        if (c > 0) name = l.Substring(c + 1).Trim();
                    }
                    else if (l.StartsWith("State", StringComparison.OrdinalIgnoreCase) && name != null)
                    {
                        int c = l.IndexOf(':');
                        if (c > 0) AddFeature(list, name, l.Substring(c + 1).Trim());
                        name = null;
                    }
                }
            }

            list.Sort(delegate (InvItem a, InvItem b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return list;
        }

        static void AddFeature(List<InvItem> list, string name, string state)
        {
            if (string.IsNullOrEmpty(name)) return;
            foreach (InvItem existing in list)
                if (string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase)) return;

            InvItem it = new InvItem();
            it.Cat = Cat.Feature;
            it.Key = name;
            it.Name = name;
            it.Detail = "optional Windows feature";
            it.State = state.ToLowerInvariant();
            it.Risk = Risk.Medium;
            it.OneWay = false;
            it.Origin = "Windows";
            if (LockedFeatures.Contains(name))
            {
                it.Actionable = false;
                it.Why = "Turning this off breaks scripts and tools that other programs rely on.";
                it.Risk = Risk.High;
            }
            it.Note = "Turning a feature off can take several minutes and needs a restart. Undo turns it back on.";
            list.Add(it);
        }

        // ------------------------------------------------------------ startup

        public static List<InvItem> Startup()
        {
            List<InvItem> list = new List<InvItem>();
            AddRunKey(list, RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "HKLM");
            AddRunKey(list, RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "HKLM32");
            AddRunKey(list, RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "HKCU");

            AddFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Startup folder (you)");
            AddFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "Startup folder (all users)");

            list.Sort(delegate (InvItem a, InvItem b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            return list;
        }

        static void AddRunKey(List<InvItem> list, RegistryHive hive, string path, string tag)
        {
            try
            {
                using (RegistryKey b = RegistryKey.OpenBaseKey(hive, Engine.View))
                using (RegistryKey k = b.OpenSubKey(path))
                {
                    if (k == null) return;
                    foreach (string valueName in k.GetValueNames())
                    {
                        if (string.IsNullOrWhiteSpace(valueName)) continue;
                        object v = k.GetValue(valueName);
                        InvItem it = new InvItem();
                        it.Cat = Cat.Startup;
                        it.Key = tag + "|" + path + "|" + valueName;
                        it.Name = valueName;
                        it.Detail = Convert.ToString(v);
                        it.State = "starts with Windows";
                        it.Hive = tag.StartsWith("HKCU") ? "HKCU" : "HKLM";
                        it.Path = path;
                        it.ValueName = valueName;
                        it.Risk = Risk.Low;
                        it.OneWay = false;
                        it.Note = "Removed from the Run key. Undo writes it back.";
                        string exe = Glyphs.ExeFromCommand(Convert.ToString(v));
                        it.IconPath = exe;
                        it.Origin = exe != null && exe.IndexOf(@"\Windows\", StringComparison.OrdinalIgnoreCase) >= 0
                            ? "Windows" : "Third-party";
                        list.Add(it);
                    }
                }
            }
            catch { }
        }

        static void AddFolder(List<InvItem> list, string folder, string tag)
        {
            try
            {
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
                foreach (string file in Directory.GetFiles(folder))
                {
                    FileInfo fi = new FileInfo(file);
                    if (fi.Name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    InvItem it = new InvItem();
                    it.Cat = Cat.Startup;
                    it.Key = "file|" + file;
                    it.Name = fi.Name;
                    it.Detail = tag;
                    it.State = "starts with Windows";
                    it.Path = file;
                    it.Risk = Risk.Low;
                    it.OneWay = false;
                    it.Origin = "Third-party";
                    it.Note = "Moved out of the Startup folder to the tool's backup folder. Undo puts it back.";
                    list.Add(it);
                }
            }
            catch { }
        }

        // ------------------------------------------------------------ taskbar and pins

        public const string FeedsPolicy = @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds";
        public const string FeedsUser = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Feeds";

        /// <summary>The Weather and News apps sit behind the taskbar widget people actually see.</summary>
        public static bool IsFeedsApp(string package)
        {
            return string.Equals(package, "Microsoft.BingWeather", StringComparison.OrdinalIgnoreCase)
                || string.Equals(package, "Microsoft.BingNews", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Moves taskbar and Start-menu shortcuts that point at this package into the backup folder.</summary>
        public static List<string> CleanPins(string packageName)
        {
            List<string> moved = new List<string>();
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string progData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string[] folders =
            {
                System.IO.Path.Combine(appData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"),
                System.IO.Path.Combine(appData, @"Microsoft\Windows\Start Menu\Programs"),
                System.IO.Path.Combine(progData, @"Microsoft\Windows\Start Menu\Programs")
            };
            byte[] wide = Encoding.Unicode.GetBytes(packageName);
            byte[] narrow = Encoding.ASCII.GetBytes(packageName);
            string backup = System.IO.Path.Combine(Engine.BaseDir, "pins-backup");

            foreach (string folder in folders)
            {
                if (!System.IO.Directory.Exists(folder)) continue;
                string[] files;
                try { files = System.IO.Directory.GetFiles(folder, "*.lnk", System.IO.SearchOption.AllDirectories); }
                catch { continue; }
                foreach (string f in files)
                {
                    bool match = false;
                    try
                    {
                        byte[] data = System.IO.File.ReadAllBytes(f);
                        match = HasBytes(data, wide) || HasBytes(data, narrow);
                    }
                    catch { }
                    if (!match) continue;
                    try
                    {
                        System.IO.Directory.CreateDirectory(backup);
                        string target = System.IO.Path.Combine(backup, System.IO.Path.GetFileName(f));
                        if (System.IO.File.Exists(target))
                            target = System.IO.Path.Combine(backup,
                                Guid.NewGuid().ToString("N").Substring(0, 8) + "-" + System.IO.Path.GetFileName(f));
                        System.IO.File.Move(f, target);
                        moved.Add(f);
                    }
                    catch { }
                }
            }
            return moved;
        }

        static bool HasBytes(byte[] hay, byte[] needle)
        {
            if (needle.Length == 0 || hay.Length < needle.Length) return false;
            int last = hay.Length - needle.Length;
            for (int i = 0; i <= last; i++)
            {
                int j = 0;
                while (j < needle.Length && hay[i + j] == needle[j]) j++;
                if (j == needle.Length) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ capture / apply

        public static List<Entry> Capture(InvItem it)
        {
            List<Entry> list = new List<Entry>();
            Entry e = new Entry();
            e.ItemId = "inv:" + it.Cat + ":" + it.Key;

            if (it.Cat == Cat.Service)
            {
                e.Type = "svc";
                e.Name = it.Key;
                e.ServiceStart = Engine.GetServiceStart(it.Key);
            }
            else if (it.Cat == Cat.Task)
            {
                e.Type = "task";
                e.TaskPath = it.Key;
                e.TaskStatus = Engine.TaskStatus(it.Key);
            }
            else if (it.Cat == Cat.Feature)
            {
                e.Type = "feature";
                e.Name = it.Key;
                e.TaskStatus = it.State == "enabled" ? "enabled" : "disabled";
            }
            else if (it.Cat == Cat.Startup && it.Key.StartsWith("file|", StringComparison.Ordinal) == false && !string.IsNullOrEmpty(it.ValueName))
            {
                e.Type = "run";
                e.Hive = it.Hive;
                e.Path = it.Path;
                e.Name = it.ValueName;
                object v;
                RegistryValueKind kind;
                bool exists = Engine.ReadValue(Engine.HiveOf(it.Hive), it.Path, it.ValueName, out v, out kind);
                e.Existed = exists;
                if (exists)
                {
                    e.KindName = kind.ToString();
                    e.ValueB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(Convert.ToString(v, CultureInfo.InvariantCulture)));
                }
            }
            else if (it.Cat == Cat.Startup)
            {
                e.Type = "file";
                e.Path = it.Path;
                e.Existed = File.Exists(it.Path);
            }
            else if (it.Cat == Cat.Appx)
            {
                e.Type = "appx";
                e.AppxName = it.Key;
                e.Existed = true;
                list.Add(e);

                if (IsFeedsApp(it.Key))
                {
                    list.Add(RegEntry("inv:" + it.Cat + ":" + it.Key, RegistryHive.LocalMachine, FeedsPolicy, "EnableFeeds"));
                    list.Add(RegEntry("inv:" + it.Cat + ":" + it.Key, RegistryHive.CurrentUser, FeedsUser, "ShellFeedsTaskbarViewMode"));
                }
                return list;
            }
            else
            {
                return list;   // programs: nothing to snapshot
            }

            list.Add(e);
            return list;
        }

        /// <summary>True when the row's action is already the case on this PC, so ticking it would change nothing.</summary>
        public static bool AlreadyOff(InvItem it)
        {
            try
            {
                if (it.Cat == Cat.Service)
                    return string.Equals(Engine.GetServiceStart(it.Key), "Disabled", StringComparison.OrdinalIgnoreCase);
                if (it.Cat == Cat.Task)
                    return Engine.TaskStatus(it.Key) == "disabled";
                if (it.Cat == Cat.Feature)
                    return string.Equals(it.State, "disabled", StringComparison.OrdinalIgnoreCase);
                if (it.Cat == Cat.Appx)
                    return !Engine.AppxInstalled(it.Key);
            }
            catch { }
            return false;
        }

        /// <summary>After a package is gone: drop its pins and, for Weather and News, the taskbar widget behind it.</summary>
        public static string AfterAppxRemoved(string package)
        {
            StringBuilder extra = new StringBuilder();
            List<string> pins = CleanPins(package);
            if (pins.Count > 0)
                extra.AppendLine("اتشال " + pins.Count + " اختصار من شريط المهام أو قائمة ابدأ");

            bool feeds = IsFeedsApp(package);
            if (feeds)
            {
                Engine.WriteValue(RegistryHive.LocalMachine, FeedsPolicy, "EnableFeeds", 0, RegistryValueKind.DWord);
                HideFeedsForUser();
                extra.AppendLine("اتقفل زر الطقس والأخبار اللي على شريط المهام");
            }

            if (feeds || pins.Count > 0)
            {
                Engine.RestartExplorer();
                extra.AppendLine("اتعمل تحديث لشريط المهام");
            }
            return extra.ToString().Trim();
        }

        /// <summary>Best effort: some Windows 10 builds guard this value, and the machine policy already covers it.</summary>
        public static string HideFeedsForUser()
        {
            try
            {
                Engine.WriteValue(RegistryHive.CurrentUser, FeedsUser, "ShellFeedsTaskbarViewMode", 2, RegistryValueKind.DWord);
                return "";
            }
            catch (Exception ex) { return "ShellFeedsTaskbarViewMode: " + ex.Message; }
        }

        public static Entry RegEntry(string id, RegistryHive hive, string path, string name)
        {
            Entry e = new Entry();
            e.ItemId = id;
            e.Type = "reg";
            e.Hive = Engine.HiveName(hive);
            e.Path = path;
            e.Name = name;
            object v;
            RegistryValueKind k;
            bool exists = Engine.ReadValue(hive, path, name, out v, out k);
            e.Existed = exists;
            if (exists)
            {
                e.KindName = k.ToString();
                e.ValueB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)));
            }
            return e;
        }

        public static OpResult Act(InvItem it)
        {
            try
            {
                switch (it.Cat)
                {
                    case Cat.Service:
                    {
                        string outp;
                        if (!Engine.SetServiceStartRaw(it.Key, "Disabled", out outp))
                            return OpResult.Bad("ويندوز رفض تغيير الخدمة", outp);
                        Engine.StopService(it.Key);
                        bool ok = string.Equals(Engine.GetServiceStart(it.Key), "Disabled", StringComparison.OrdinalIgnoreCase);
                        return ok
                            ? OpResult.Good("الخدمة اتقفلت", outp)
                            : OpResult.Bad("الأمر اتنفذ والخدمة لسه زي ما هي", outp);
                    }

                    case Cat.Task:
                    {
                        string outp;
                        if (!Engine.SetTaskRaw(it.Key, false, out outp))
                            return OpResult.Bad("تعذّر قفل المهمة", outp);
                        Engine.RefreshTasks();
                        bool ok = Engine.TaskStatus(it.Key) == "disabled";
                        return ok
                            ? OpResult.Good("المهمة اتقفلت", outp)
                            : OpResult.Bad("الأمر اتنفذ والمهمة لسه شغالة", outp);
                    }

                    case Cat.Feature:
                    {
                        string outp = Engine.Run(Engine.Sys32("dism.exe"),
                            "/Online /Disable-Feature /FeatureName:" + it.Key + " /NoRestart", 2400000);
                        bool stillOn = Engine.FeatureEnabled(it.Key);
                        return stillOn
                            ? OpResult.Bad("المكوّن لسه شغال", Shorten(outp))
                            : OpResult.Good("المكوّن اتقفل، ومحتاج إعادة تشغيل", Shorten(outp));
                    }

                    case Cat.Appx:
                    {
                        string outp = Engine.RemoveAppx(it.Key);
                        Engine.RefreshAppx();
                        if (Engine.AppxInstalled(it.Key))
                            return OpResult.Bad("ويندوز رفض يشيل التطبيق، لسه موجود", Shorten(outp));

                        StringBuilder extra = new StringBuilder();
                        extra.AppendLine(Shorten(outp));
                        extra.AppendLine(AfterAppxRemoved(it.Key));
                        return OpResult.Good("التطبيق اتشال، ومتأكد من ويندوز", extra.ToString());
                    }

                    case Cat.Startup:
                    {
                        if (!it.Key.StartsWith("file|", StringComparison.Ordinal) && !string.IsNullOrEmpty(it.ValueName))
                        {
                            RegistryHive hive = Engine.HiveOf(it.Hive);
                            Engine.DeleteValue(hive, it.Path, it.ValueName);
                            object v;
                            RegistryValueKind k;
                            bool gone = !Engine.ReadValue(hive, it.Path, it.ValueName, out v, out k);
                            return gone
                                ? OpResult.Good("اتشال من بدء التشغيل", "")
                                : OpResult.Bad("لسه موجود في الرجستري", "");
                        }

                        string backup = System.IO.Path.Combine(Engine.BaseDir, "startup-backup");
                        Directory.CreateDirectory(backup);
                        System.IO.File.Move(it.Path, System.IO.Path.Combine(backup, System.IO.Path.GetFileName(it.Path)));
                        return !System.IO.File.Exists(it.Path)
                            ? OpResult.Good("اتنقل لفولدر النسخة", backup)
                            : OpResult.Bad("الملف لسه مكانه", it.Path);
                    }

                    case Cat.Program:
                        return Uninstaller.Run(it);
                }
            }
            catch (Exception ex)
            {
                return OpResult.Bad("خطأ: " + ex.Message, "");
            }
            return OpResult.Bad("مفيش حاجة تتعمل", "");
        }

        static string Shorten(string s)
        {
            if (string.IsNullOrEmpty(s)) return "no output";
            s = s.Replace("\r", " ").Replace("\n", " ");
            return s.Length > 300 ? s.Substring(s.Length - 300) : s;
        }
    }
}
