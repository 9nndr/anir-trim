using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace AnirTrim
{
    /// <summary>What this PC is. Nothing here assumes an edition, build or architecture.</summary>
    public static class SysInfo
    {
        public static string ProductName = "Windows";
        public static string DisplayVersion = "";
        public static int Build;
        public static string Arch = "";
        public static bool IsAdmin;
        public static bool IsWindows10;
        public static bool AppxSupported = true;

        public static void Load()
        {
            Arch = Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit";
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        ProductName = Convert.ToString(k.GetValue("ProductName", "Windows"));
                        DisplayVersion = Convert.ToString(k.GetValue("DisplayVersion", k.GetValue("ReleaseId", "")));
                        Build = ParseInt(Convert.ToString(k.GetValue("CurrentBuildNumber", "0")));
                    }
                }
            }
            catch { }

            IsWindows10 = Build > 0 && Build < 22000;
            try
            {
                WindowsPrincipal p = new WindowsPrincipal(WindowsIdentity.GetCurrent());
                IsAdmin = p.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { IsAdmin = false; }
        }

        public static int ParseInt(string s)
        {
            int v;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v;
            return 0;
        }

        public static string Describe()
        {
            string v = string.IsNullOrEmpty(DisplayVersion) ? "" : " " + DisplayVersion;
            return ProductName + v + "  ·  build " + Build + "  ·  " + Arch;
        }
    }

    /// <summary>One saved setting, enough to put it back exactly.</summary>
    public class Entry
    {
        public string ItemId = "";
        public string Type = "";       // reg | svc | task | appx
        public string Hive = "";       // HKLM | HKCU
        public string Path = "";
        public string Name = "";
        public string KindName = "";   // DWord, String, Binary ...
        public bool Existed;
        public string ValueB64 = "";
        public string ServiceStart = "";
        public string TaskPath = "";
        public string TaskStatus = "";
        public string AppxName = "";
    }

    /// <summary>What one operation actually did, and what Windows said about it.</summary>
    public class OpResult
    {
        public bool Ok;
        public bool Verified = true;
        public string Message = "";
        public string Raw = "";

        public static OpResult Good(string message, string raw)
        {
            OpResult r = new OpResult();
            r.Ok = true;
            r.Verified = true;
            r.Message = message;
            r.Raw = raw;
            return r;
        }

        public static OpResult Bad(string message, string raw)
        {
            OpResult r = new OpResult();
            r.Ok = false;
            r.Message = message;
            r.Raw = raw;
            return r;
        }
    }

    public static class Engine
    {
        public static readonly string BaseDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AnirTrim");
        public static readonly string SnapDir = System.IO.Path.Combine(BaseDir, "snapshots");
        public static readonly string BaselineFile = System.IO.Path.Combine(BaseDir, "baseline.tsv");

        static readonly Dictionary<string, List<Entry>> Baseline = new Dictionary<string, List<Entry>>(StringComparer.OrdinalIgnoreCase);

        // ---------------------------------------------------------------- registry

        public static RegistryView View
        {
            get
            {
                // On a 64-bit OS a 64-bit process reads and writes the real keys.
                // On a 32-bit OS there is only one view.
                return (Environment.Is64BitOperatingSystem && Environment.Is64BitProcess)
                    ? RegistryView.Registry64
                    : RegistryView.Default;
            }
        }

        static RegistryKey BaseKey(RegistryHive hive)
        {
            return RegistryKey.OpenBaseKey(hive, View);
        }

        public static RegistryHive HiveOf(string s)
        {
            return string.Equals(s, "HKCU", StringComparison.OrdinalIgnoreCase)
                ? RegistryHive.CurrentUser
                : RegistryHive.LocalMachine;
        }

        public static string HiveName(RegistryHive h)
        {
            return h == RegistryHive.CurrentUser ? "HKCU" : "HKLM";
        }

        public static bool KeyExists(RegistryHive hive, string path)
        {
            try
            {
                using (RegistryKey k = BaseKey(hive).OpenSubKey(path, false)) return k != null;
            }
            catch { return false; }
        }

        public static bool ReadValue(RegistryHive hive, string path, string name, out object value, out RegistryValueKind kind)
        {
            value = null;
            kind = RegistryValueKind.Unknown;
            try
            {
                using (RegistryKey k = BaseKey(hive).OpenSubKey(path, false))
                {
                    if (k == null) return false;
                    object v = k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (v == null) return false;
                    value = v;
                    kind = k.GetValueKind(name);
                    return true;
                }
            }
            catch { return false; }
        }

        public static void WriteValue(RegistryHive hive, string path, string name, object value, RegistryValueKind kind)
        {
            using (RegistryKey b = BaseKey(hive))
            using (RegistryKey k = b.CreateSubKey(path, RegistryKeyPermissionCheck.ReadWriteSubTree))
            {
                if (k == null) throw new IOException("Cannot open " + path);
                k.SetValue(name, value, kind);
            }
        }

        public static bool DeleteValue(RegistryHive hive, string path, string name)
        {
            try
            {
                using (RegistryKey b = BaseKey(hive))
                using (RegistryKey k = b.OpenSubKey(path, true))
                {
                    if (k == null) return false;
                    k.DeleteValue(name, false);
                }
                object v;
                RegistryValueKind kind;
                return !ReadValue(hive, path, name, out v, out kind);
            }
            catch { return false; }
        }

        /// <summary>Proves the process can really write to the machine, not just that it thinks it can.</summary>
        public static bool AdminProbe(out string error)
        {
            error = "";
            const string path = @"SOFTWARE\AnirTrimAdminProbe";
            try
            {
                WriteValue(RegistryHive.LocalMachine, path, "Probe", 1, RegistryValueKind.DWord);
                object v;
                RegistryValueKind k;
                bool read = ReadValue(RegistryHive.LocalMachine, path, "Probe", out v, out k);
                DeleteValue(RegistryHive.LocalMachine, path, "Probe");
                if (!read) { error = "الكتابة في HKLM مش شغالة"; return false; }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        // ---------------------------------------------------------------- processes

        /// <summary>Full path to a Windows tool, so a broken PATH or a 32-bit process cannot hide it.</summary>
        public static string Sys32(string name)
        {
            try
            {
                string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                if (Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess)
                {
                    string native = System.IO.Path.Combine(win, "Sysnative", name);
                    if (System.IO.File.Exists(native)) return native;
                }
                string sys32 = System.IO.Path.Combine(win, "System32", name);
                if (System.IO.File.Exists(sys32)) return sys32;
            }
            catch { }
            return name;
        }

        public static string PowerShellExe
        {
            get { return Sys32(@"WindowsPowerShell\v1.0\powershell.exe"); }
        }

        public static string Run(string exe, string args, int timeoutMs)
        {
            string outp;
            RunEx(exe, args, timeoutMs, out outp);
            return outp;
        }

        public static int RunEx(string exe, string args, int timeoutMs, out string output)
        {
            output = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    if (p == null) { output = ""; return -1; }
                    System.Threading.Tasks.Task<string> o = p.StandardOutput.ReadToEndAsync();
                    System.Threading.Tasks.Task<string> e = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        output = "timed out"; return -2;
                    }
                    output = ((o.Result ?? "") + "\n" + (e.Result ?? "")).Trim();
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                output = "error: " + ex.Message;
                return -1;
            }
        }

        /// <summary>Runs a PowerShell script from a temp file, so quoting never breaks it.</summary>
        public static string RunPowerShell(string script, int timeoutMs)
        {
            string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "anirtrim-" + Guid.NewGuid().ToString("N") + ".ps1");
            try
            {
                File.WriteAllText(file, script, new UTF8Encoding(false));
                return Run(PowerShellExe,
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + file + "\"", timeoutMs);
            }
            catch (Exception ex)
            {
                return "error: " + ex.Message;
            }
            finally
            {
                try { if (File.Exists(file)) File.Delete(file); } catch { }
            }
        }

        // ---------------------------------------------------------------- services

        public static bool ServiceExists(string name)
        {
            return KeyExists(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Services\" + name);
        }

        public static string GetServiceStart(string name)
        {
            object v;
            RegistryValueKind k;
            if (!ReadValue(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Services\" + name, "Start", out v, out k))
                return "unknown";
            int start = Convert.ToInt32(v, CultureInfo.InvariantCulture);
            switch (start)
            {
                case 0:
                case 1: return "Boot";
                case 2: return "Automatic";
                case 3: return "Manual";
                case 4: return "Disabled";
                default: return "unknown";
            }
        }

        public static bool SetServiceStartRaw(string name, string mode, out string output)
        {
            output = "";
            string scMode;
            if (string.Equals(mode, "Disabled", StringComparison.OrdinalIgnoreCase)) scMode = "disabled";
            else if (string.Equals(mode, "Manual", StringComparison.OrdinalIgnoreCase)) scMode = "demand";
            else if (string.Equals(mode, "Automatic", StringComparison.OrdinalIgnoreCase)) scMode = "auto";
            else { output = "وضع غير معروف: " + mode; return false; }

            int code = RunEx(Sys32("sc.exe"), "config \"" + name + "\" start= " + scMode, 20000, out output);
            if (code != 0) return false;
            // sc.exe can report success in its own words; the registry is the proof.
            return string.Equals(GetServiceStart(name), mode, StringComparison.OrdinalIgnoreCase);
        }

        public static bool SetServiceStart(string name, string mode)
        {
            string outp;
            return SetServiceStartRaw(name, mode, out outp);
        }

        public static void StopService(string name)
        {
            Run(Sys32("sc.exe"), "stop \"" + name + "\"", 20000);
        }

        // ---------------------------------------------------------------- scheduled tasks

        static readonly Dictionary<string, bool> TaskStates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        /// <summary>One PowerShell call for every task's state, so the language of Windows does not matter.</summary>
        static bool TaskRefreshed;

        public static void RefreshTasks()
        {
            TaskRefreshed = true;
            TaskStates.Clear();
            TaskReadOk = false;
            TaskError = "";

            const string script =
                "$ErrorActionPreference='Continue'\n" +
                "$ok = 0\n" +
                "try { Get-ScheduledTask | ForEach-Object { $ok++; $_.TaskPath + $_.TaskName + \"`t\" + [string]$_.State } } catch { 'ERR ' + $_.Exception.Message }\n" +
                "'RESULT ' + $ok\n";
            string outp = RunPowerShell(script, 180000);
            bool sawResult = false;
            foreach (string line in outp.Split('\n'))
            {
                string t = line.Trim();
                if (t.Length == 0) continue;
                if (t.StartsWith("RESULT ", StringComparison.OrdinalIgnoreCase)) { sawResult = true; continue; }
                if (t.StartsWith("ERR ", StringComparison.OrdinalIgnoreCase)) { TaskError = t.Substring(4); continue; }
                string[] f = t.Split('\t');
                if (f.Length < 2) continue;
                string path = f[0].Trim();
                if (!path.StartsWith("\\")) continue;
                TaskStates[path] = !f[1].Trim().Equals("Disabled", StringComparison.OrdinalIgnoreCase);
            }
            if (!sawResult && TaskError.Length == 0)
                TaskError = outp.Length > 300 ? outp.Substring(0, 300) : outp;
            TaskReadOk = sawResult && !(TaskStates.Count == 0 && TaskError.Length > 0);
        }

        public static bool TaskKnown(string fullPath)
        {
            return TaskStates.ContainsKey(fullPath);
        }

        public static string TaskStatus(string fullPath)
        {
            bool enabled;
            if (TaskStates.TryGetValue(fullPath, out enabled)) return enabled ? "enabled" : "disabled";

            // Not in the cache: refresh once, then trust the cache only. schtasks prints
            // its answers in the language of Windows, so parsing its text is not reliable.
            if (!TaskRefreshed) RefreshTasks();
            if (TaskStates.TryGetValue(fullPath, out enabled)) return enabled ? "enabled" : "disabled";
            return "missing";
        }

        public static bool SetTaskRaw(string fullPath, bool enabled, out string output)
        {
            int code = RunEx(Sys32("schtasks.exe"),
                "/Change /TN \"" + fullPath + "\" /" + (enabled ? "ENABLE" : "DISABLE"), 20000, out output);
            return code == 0;
        }

        public static bool SetTask(string fullPath, bool enabled)
        {
            string outp;
            return SetTaskRaw(fullPath, enabled, out outp);
        }

        // ---------------------------------------------------------------- appx

        public static bool AppxReadOk;
        public static string AppxError = "";
        public static string AppxRaw = "";

        static readonly List<AppxMatcher.Package> AppxPackages = new List<AppxMatcher.Package>();

        public static List<AppxMatcher.Package> Packages
        {
            get { return AppxPackages; }
        }

        public static void RefreshAppx()
        {
            AppxPackages.Clear();
            AppxReadOk = false;
            AppxError = "";
            AppxRaw = "";

            // Three name forms, because which one a build hands back is not something to guess at.
            const string script =
                "$ErrorActionPreference='Continue'\n" +
                "$n = New-Object System.Collections.Generic.List[object]\n" +
                "$err = New-Object System.Collections.Generic.List[string]\n" +
                "try { Get-AppxPackage -AllUsers | ForEach-Object { $n.Add($_) } } catch { $err.Add('all-users: ' + $_.Exception.Message) }\n" +
                "if($n.Count -eq 0){ try { Get-AppxPackage | ForEach-Object { $n.Add($_) } } catch { $err.Add('current-user: ' + $_.Exception.Message) } }\n" +
                "try { Get-AppxProvisionedPackage -Online | ForEach-Object { $n.Add([pscustomobject]@{ Name=$_.DisplayName; PackageFamilyName=''; PackageFullName=$_.PackageName }) } } catch { $err.Add('provisioned: ' + $_.Exception.Message) }\n" +
                "$seen = @{}\n" +
                "$rows = New-Object System.Collections.Generic.List[string]\n" +
                "foreach($p in $n){\n" +
                "  $k = [string]$p.PackageFullName + '|' + [string]$p.Name\n" +
                "  if($seen.ContainsKey($k)){ continue }\n" +
                "  $seen[$k] = 1\n" +
                "  $rows.Add([string]$p.Name + \"`t\" + [string]$p.PackageFamilyName + \"`t\" + [string]$p.PackageFullName)\n" +
                "}\n" +
                "'RESULT ' + $rows.Count\n" +
                "foreach($r in $rows){ $r }\n" +
                "foreach($e in $err){ 'ERR ' + $e }\n";

            string outp = RunPowerShell(script, 180000);
            AppxRaw = outp;
            bool sawResult = false;
            List<string> errors = new List<string>();

            foreach (string line in outp.Split('\n'))
            {
                string t = line.Trim();
                if (t.Length == 0) continue;
                if (t.StartsWith("RESULT ", StringComparison.OrdinalIgnoreCase)) { sawResult = true; continue; }
                if (t.StartsWith("ERR ", StringComparison.OrdinalIgnoreCase)) { errors.Add(t.Substring(4)); continue; }
                if (!sawResult) continue;

                string[] f = t.Split('\t');
                string name = f.Length > 0 ? f[0].Trim() : "";
                string family = f.Length > 1 ? f[1].Trim() : "";
                string full = f.Length > 2 ? f[2].Trim() : "";
                if (name.Length == 0 && full.Length == 0) continue;
                AppxPackages.Add(new AppxMatcher.Package(name, family, full));
            }

            if (errors.Count > 0) AppxError = string.Join("  ·  ", errors.ToArray());
            if (!sawResult) AppxError = outp.Length > 300 ? outp.Substring(0, 300) : outp;

            // An empty list that came with errors is a failed read, not an empty PC.
            AppxReadOk = sawResult && !(AppxPackages.Count == 0 && errors.Count > 0);
        }

        public static bool TaskReadOk;
        public static string TaskError = "";

        public static int AppxCount
        {
            get { return AppxPackages.Count; }
        }

        public static int TaskCount
        {
            get { return TaskStates.Count; }
        }

        public static bool FeatureEnabled(string name)
        {
            string outp = RunPowerShell(
                "(Get-WindowsOptionalFeature -Online -FeatureName '" + name + "').State", 120000);
            return outp.IndexOf("Enabled", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool AppxInstalled(string pattern)
        {
            return AppxMatcher.Resolve(AppxPackages, pattern) != null;
        }

        /// <summary>The package a row really points at, or null when it is genuinely not installed.</summary>
        public static AppxMatcher.Package ResolveAppx(string pattern)
        {
            return AppxMatcher.Resolve(AppxPackages, pattern);
        }

        public static bool WildcardMatch(string text, string pattern)
        {
            string rx = "^" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            return Regex.IsMatch(text, rx, RegexOptions.IgnoreCase);
        }

        public static string RemoveAppx(string pattern)
        {
            // Act on the package we actually found, by its plain name and its full name,
            // instead of asking Windows to guess from a pattern.
            AppxMatcher.Package hit = ResolveAppx(pattern);
            string plain = hit != null ? hit.Name : AppxMatcher.Base(pattern);
            string full = hit != null ? hit.Full : "";

            string script =
                "$ErrorActionPreference='Continue'\n" +
                "$log = New-Object System.Collections.Generic.List[string]\n" +
                "$plain = '" + plain.Replace("'", "''") + "'\n" +
                "$full = '" + full.Replace("'", "''") + "'\n" +
                "$pkgs = @(Get-AppxPackage -AllUsers | Where-Object { $_.Name -eq $plain -or ($full -ne '' -and $_.PackageFullName -eq $full) })\n" +
                "if($pkgs.Count -eq 0){ $pkgs = @(Get-AppxPackage | Where-Object { $_.Name -eq $plain -or ($full -ne '' -and $_.PackageFullName -eq $full) }) }\n" +
                "if($pkgs.Count -eq 0){ $log.Add('NOTFOUND ' + $plain) }\n" +
                "foreach($p in $pkgs){\n" +
                "  if($p.InstallLocation){\n" +
                "    Get-Process | Where-Object { $_.Path -and $_.Path.StartsWith($p.InstallLocation, [System.StringComparison]::OrdinalIgnoreCase) } | Stop-Process -Force -ErrorAction SilentlyContinue\n" +
                "    Start-Sleep -Milliseconds 600\n" +
                "  }\n" +
                "  $done = $false\n" +
                "  for($i=0; $i -lt 3 -and -not $done; $i++){\n" +
                "    try { Remove-AppxPackage -Package $p.PackageFullName -AllUsers -ErrorAction Stop; $done = $true; $log.Add('OK all-users ' + $p.PackageFullName) }\n" +
                "    catch {\n" +
                "      try { Remove-AppxPackage -Package $p.PackageFullName -ErrorAction Stop; $done = $true; $log.Add('OK user ' + $p.PackageFullName) }\n" +
                "      catch { $log.Add('TRY' + $i + ' ERR ' + $p.PackageFullName + ' :: ' + $_.Exception.Message); Start-Sleep -Seconds 2 }\n" +
                "    }\n" +
                "  }\n" +
                "}\n" +
                "$prov = @(Get-AppxProvisionedPackage -Online | Where-Object { $_.DisplayName -eq $plain -or ($full -ne '' -and $_.PackageName -eq $full) })\n" +
                "foreach($x in $prov){\n" +
                "  try { Remove-AppxProvisionedPackage -Online -PackageName $x.PackageName -ErrorAction Stop | Out-Null; $log.Add('OK prov ' + $x.PackageName) }\n" +
                "  catch { $log.Add('ERR prov ' + $x.PackageName + ' :: ' + $_.Exception.Message) }\n" +
                "}\n" +
                "$left = @(Get-AppxPackage -AllUsers | Where-Object { $_.Name -eq $plain -or ($full -ne '' -and $_.PackageFullName -eq $full) })\n" +
                "$leftProv = @(Get-AppxProvisionedPackage -Online | Where-Object { $_.DisplayName -eq $plain -or ($full -ne '' -and $_.PackageName -eq $full) })\n" +
                "if($left.Count -eq 0 -and $leftProv.Count -eq 0){ $log.Add('GONE ' + $plain) }\n" +
                "else { $log.Add('STILL installed=' + $left.Count + ' provisioned=' + $leftProv.Count) }\n" +
                "$log -join \"`n\"\n";
            return RunPowerShell(script, 240000);
        }

        /// <summary>Writes the package list this program actually holds, so a wrong match can be seen.</summary>
        public static void WritePackageDump(string path)
        {
            try
            {
                StringBuilder b = new StringBuilder();
                b.AppendLine("ANIR Trim package dump - " + DateTime.Now.ToString("s"));
                b.AppendLine("read ok: " + AppxReadOk + "   count: " + AppxPackages.Count);
                if (AppxError.Length > 0) b.AppendLine("error: " + AppxError);
                b.AppendLine();
                foreach (AppxMatcher.Package p in AppxPackages)
                    b.AppendLine(p.Name + "\t" + p.Family + "\t" + p.Full);
                System.IO.File.WriteAllText(path, b.ToString(), new UTF8Encoding(true));
            }
            catch { }
        }

        /// <summary>Explorer restarts itself when it is killed, and the shell then reloads its settings.</summary>
        public static void RestartExplorer()
        {
            Run(Sys32("taskkill.exe"), "/f /im explorer.exe", 20000);
            System.Threading.Thread.Sleep(1500);
            bool running = false;
            try { running = Process.GetProcessesByName("explorer").Length > 0; } catch { }
            if (!running)
            {
                try { Process.Start("explorer.exe"); } catch { }
            }
        }

        // ---------------------------------------------------------------- capture / restore

        public static List<Entry> Capture(Tweak t)
        {
            List<Entry> list = new List<Entry>();

            if (t.Kind == Kind.Reg)
            {
                foreach (RegVal rv in t.Values)
                {
                    Entry e = new Entry();
                    e.ItemId = t.Id;
                    e.Type = "reg";
                    e.Hive = HiveName(rv.Hive);
                    e.Path = rv.Path;
                    e.Name = rv.Name;
                    object v;
                    RegistryValueKind k;
                    bool exists = ReadValue(rv.Hive, rv.Path, rv.Name, out v, out k);
                    e.Existed = exists;
                    if (exists)
                    {
                        e.KindName = k.ToString();
                        e.ValueB64 = EncodeValue(v, k);
                    }
                    list.Add(e);
                }
                if (t.Id == "news-interests")
                    list.Add(Inventory.RegEntry(t.Id, RegistryHive.CurrentUser, Inventory.FeedsUser, "ShellFeedsTaskbarViewMode"));
            }
            else if (t.Kind == Kind.Svc)
            {
                Entry e = new Entry();
                e.ItemId = t.Id;
                e.Type = "svc";
                e.Name = t.ServiceName;
                e.ServiceStart = GetServiceStart(t.ServiceName);
                list.Add(e);
            }
            else if (t.Kind == Kind.Task)
            {
                foreach (string task in t.Tasks)
                {
                    Entry e = new Entry();
                    e.ItemId = t.Id;
                    e.Type = "task";
                    e.TaskPath = task;
                    e.TaskStatus = TaskStatus(task);
                    list.Add(e);
                }
            }
            else if (t.Kind == Kind.Appx)
            {
                Entry e = new Entry();
                e.ItemId = t.Id;
                e.Type = "appx";
                e.AppxName = t.AppxPattern;
                e.Existed = AppxInstalled(t.AppxPattern);
                list.Add(e);
            }
            return list;
        }

        static string EncodeValue(object v, RegistryValueKind k)
        {
            if (v is byte[])
                return Convert.ToBase64String((byte[])v);
            if (v is string[])
                return Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("\n", (string[])v)));
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(Convert.ToString(v, CultureInfo.InvariantCulture)));
        }

        static object DecodeValue(Entry e)
        {
            byte[] raw = Convert.FromBase64String(e.ValueB64);
            string text = Encoding.UTF8.GetString(raw);
            if (string.Equals(e.KindName, "DWord", StringComparison.OrdinalIgnoreCase))
                return unchecked((int)long.Parse(text, CultureInfo.InvariantCulture));
            if (string.Equals(e.KindName, "QWord", StringComparison.OrdinalIgnoreCase))
                return long.Parse(text, CultureInfo.InvariantCulture);
            if (string.Equals(e.KindName, "Binary", StringComparison.OrdinalIgnoreCase))
                return raw;
            if (string.Equals(e.KindName, "MultiString", StringComparison.OrdinalIgnoreCase))
                return text.Split('\n');
            return text;
        }

        public static RegistryValueKind ParseKind(string s)
        {
            try { return (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), s, true); }
            catch { return RegistryValueKind.String; }
        }

        public static bool Restore(Entry e)
        {
            try
            {
                if (e.Type == "reg")
                {
                    RegistryHive hive = HiveOf(e.Hive);
                    if (!e.Existed)
                    {
                        DeleteValue(hive, e.Path, e.Name);
                        return true;
                    }
                    WriteValue(hive, e.Path, e.Name, DecodeValue(e), ParseKind(e.KindName));
                    return true;
                }
                if (e.Type == "svc")
                {
                    if (!ServiceExists(e.Name)) return false;
                    if (e.ServiceStart == "Boot" || e.ServiceStart == "unknown") return false;
                    return SetServiceStart(e.Name, e.ServiceStart);
                }
                if (e.Type == "task")
                {
                    if (e.TaskStatus == "missing") return true;
                    return SetTask(e.TaskPath, e.TaskStatus == "enabled");
                }
                if (e.Type == "appx")
                {
                    return ReinstallAppx(e.AppxName);
                }
                if (e.Type == "feature")
                {
                    return SetFeature(e.Name, e.TaskStatus == "enabled");
                }
                if (e.Type == "run")
                {
                    RegistryHive h = HiveOf(e.Hive);
                    if (!e.Existed)
                    {
                        DeleteValue(h, e.Path, e.Name);
                        return true;
                    }
                    WriteValue(h, e.Path, e.Name, DecodeValue(e), ParseKind(e.KindName));
                    return true;
                }
                if (e.Type == "file")
                {
                    string backup = System.IO.Path.Combine(BaseDir, "startup-backup",
                        System.IO.Path.GetFileName(e.Path));
                    if (File.Exists(backup) && !File.Exists(e.Path))
                    {
                        File.Move(backup, e.Path);
                        return true;
                    }
                    return false;
                }
            }
            catch { return false; }
            return false;
        }

        public static bool SetFeature(string name, bool enable)
        {
            string outp = Run(Sys32("dism.exe"),
                "/Online /" + (enable ? "Enable" : "Disable") + "-Feature /FeatureName:" + name + " /NoRestart",
                2400000);
            return outp.ToLowerInvariant().Contains("completed successfully") ||
                   outp.ToLowerInvariant().Contains("restart");
        }

        public static bool ReinstallAppx(string pattern)
        {
            string script =
                "$ErrorActionPreference='SilentlyContinue'\n" +
                "$d = Get-ChildItem 'C:\\Program Files\\WindowsApps' -Directory -Filter '" + pattern + "_*' | Select-Object -First 1\n" +
                "if($d){ $m = Join-Path $d.FullName 'AppxManifest.xml'; if(Test-Path $m){ Add-AppxPackage -Register $m -DisableDevelopmentMode; 're-registered' } else { 'manifest missing' } } else { 'files gone' }\n";
            string outp = RunPowerShell(script, 120000);
            if (outp.ToLowerInvariant().Contains("re-registered")) return true;
            return false;
        }

        // ---------------------------------------------------------------- detect

        public static bool Detect(Tweak t)
        {
            try
            {
                switch (t.Kind)
                {
                    case Kind.Reg:
                        foreach (RegVal rv in t.Values)
                        {
                            object v;
                            RegistryValueKind k;
                            if (!ReadValue(rv.Hive, rv.Path, rv.Name, out v, out k)) return false;
                            if (!ValueEquals(v, rv.Value)) return false;
                        }
                        return t.Values.Count > 0;

                    case Kind.Svc:
                        return string.Equals(GetServiceStart(t.ServiceName), t.ServiceStart, StringComparison.OrdinalIgnoreCase);

                    case Kind.Task:
                        if (!TaskReadOk) return false;
                        foreach (string task in t.Tasks)
                        {
                            string st = TaskStatus(task);
                            if (st == "enabled") return false;
                        }
                        return true;

                    case Kind.Appx:
                        // Never claim an app was removed just because a lookup failed:
                        // only say "removed" when it is gone AND we once saw it installed.
                        if (AppxInstalled(t.AppxPattern)) return false;
                        return Baseline.ContainsKey(t.Id);
                }
            }
            catch { }
            return false;
        }

        static string Detail(string error)
        {
            if (string.IsNullOrEmpty(error)) return "";
            string e = error.Replace("\r", " ").Replace("\n", " ");
            return ": " + (e.Length > 160 ? e.Substring(0, 160) : e);
        }

        static bool ValueEquals(object a, object b)
        {
            if (a == null || b == null) return a == b;
            try
            {
                if (a is int || a is long || b is int || b is long)
                    return Convert.ToInt64(a, CultureInfo.InvariantCulture) == Convert.ToInt64(b, CultureInfo.InvariantCulture);
                return string.Equals(Convert.ToString(a, CultureInfo.InvariantCulture),
                                     Convert.ToString(b, CultureInfo.InvariantCulture),
                                     StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        // ---------------------------------------------------------------- availability

        public static void CheckAvailability(Tweak t)
        {
            t.Available = true;
            t.NotAvailable = "";

            if (t.AvailableIf != null)
            {
                bool ok;
                try { ok = t.AvailableIf(); } catch { ok = false; }
                if (!ok)
                {
                    t.Available = false;
                    t.NotAvailable = "مش موجود في النسخة دي من ويندوز";
                    return;
                }
            }

            if (t.Kind == Kind.Svc)
            {
                if (!ServiceExists(t.ServiceName))
                {
                    t.Available = false;
                    t.NotAvailable = "الخدمة دي مش متسطّبة على الجهاز";
                }
                return;
            }

            if (t.Kind == Kind.Task)
            {
                if (!TaskReadOk)
                {
                    t.Available = false;
                    t.NotAvailable = "تعذّرت قراءة المهام المجدولة" + Detail(TaskError);
                    return;
                }
                bool any = false;
                foreach (string task in t.Tasks)
                    if (TaskStatus(task) != "missing") { any = true; break; }
                if (!any)
                {
                    t.Available = false;
                    t.NotAvailable = "المهام دي مش موجودة على الجهاز";
                }
                return;
            }

            if (t.Kind == Kind.Appx)
            {
                if (!AppxReadOk)
                {
                    t.Available = false;
                    t.NotAvailable = "تعذّرت قراءة قائمة التطبيقات" + Detail(AppxError);
                    return;
                }
                if (!AppxInstalled(t.AppxPattern))
                {
                    t.Available = false;
                    if (AppxCount == 0) t.NotAvailable = "الجهاز ده مفيهوش تطبيقات حزمة أصلًا";
                    else if (Baseline.ContainsKey(t.Id)) t.NotAvailable = "اتشال قبل كده، وينفع يرجع من المتجر";
                    else t.NotAvailable = "مش مسطّب على الجهاز";
                }
                return;
            }

            if (t.Kind == Kind.Cmd && !string.IsNullOrEmpty(t.Exe))
            {
                if (t.Exe.IndexOf("\\", StringComparison.Ordinal) >= 0 && !File.Exists(t.Exe))
                {
                    t.Available = false;
                    t.NotAvailable = "الأداة اللي محتاجها مش موجودة";
                }
            }
        }

        // ---------------------------------------------------------------- apply

        public static OpResult Apply(Tweak t)
        {
            string raw = "";
            try
            {
                switch (t.Kind)
                {
                    case Kind.Reg:
                        foreach (RegVal rv in t.Values)
                            WriteValue(rv.Hive, rv.Path, rv.Name, rv.Value, rv.ValueKind);
                        raw = "كتب " + t.Values.Count + " قيمة في الرجستري";
                        if (t.Id == "news-interests")
                        {
                            // The taskbar reads the feed policy only when Explorer starts.
                            raw += "\n" + Inventory.HideFeedsForUser();
                            RestartExplorer();
                        }
                        break;

                    case Kind.Svc:
                    {
                        string outp;
                        if (!SetServiceStartRaw(t.ServiceName, t.ServiceStart, out outp))
                            return OpResult.Bad("ويندوز رفض تغيير الخدمة", outp);
                        if (string.Equals(t.ServiceStart, "Disabled", StringComparison.OrdinalIgnoreCase))
                            StopService(t.ServiceName);
                        raw = outp;
                        break;
                    }

                    case Kind.Task:
                    {
                        StringBuilder sb = new StringBuilder();
                        int ok = 0, fail = 0;
                        foreach (string task in t.Tasks)
                        {
                            string st = TaskStatus(task);
                            if (st == "missing") continue;
                            string outp;
                            if (SetTaskRaw(task, false, out outp)) ok++;
                            else { fail++; sb.AppendLine(task + ": " + outp); }
                        }
                        raw = "نجح " + ok + "، فشل " + fail + "\n" + sb;
                        break;
                    }

                    case Kind.Appx:
                        raw = RemoveAppx(t.AppxPattern);
                        RefreshAppx();
                        if (!AppxInstalled(t.AppxPattern))
                            raw = raw + "\n" + Inventory.AfterAppxRemoved(t.AppxPattern);
                        break;

                    case Kind.Cmd:
                        if (string.IsNullOrEmpty(t.Exe)) return OpResult.Bad("مفيش أمر يتنفذ", "");
                        raw = Run(t.Exe, t.Args, 600000);
                        return OpResult.Good("الأمر اتنفذ", raw);

                    case Kind.Internal:
                        raw = RunInternal(t);
                        return OpResult.Good("تم", raw);
                }

                // Read the state back from Windows instead of trusting the call.
                if (t.Kind == Kind.Task) RefreshTasks();
                bool reached = Detect(t);
                return reached
                    ? OpResult.Good("اتعمل، ومتأكد من ويندوز", raw)
                    : OpResult.Bad("الأمر اتنفذ بس ويندوز لسه زي ما هو", raw);
            }
            catch (Exception ex)
            {
                return OpResult.Bad("خطأ: " + ex.Message, raw);
            }
        }

        // ---------------------------------------------------------------- built-in one-shot actions

        static string RunInternal(Tweak t)
        {
            switch (t.Id)
            {
                case "cleanup-temp": return CleanTemp();
                case "cleanup-do": return CleanDeliveryOptimization();
                case "cleanup-componentstore": return CleanComponentStore();
            }
            return "nothing to do";
        }

        static string CleanTemp()
        {
            long bytes = 0;
            int files = 0, skipped = 0;
            DateTime cutoff = DateTime.Now.AddDays(-7);
            List<string> roots = new List<string>();
            roots.Add(System.IO.Path.GetTempPath());
            string winTemp = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
            if (Directory.Exists(winTemp) && !roots.Contains(winTemp)) roots.Add(winTemp);

            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                string[] entries;
                try { entries = Directory.GetFileSystemEntries(root); }
                catch { continue; }
                foreach (string path in entries)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(path);
                        if (Directory.Exists(path))
                        {
                            DirectoryInfo di = new DirectoryInfo(path);
                            if (di.LastWriteTime > cutoff) continue;
                            long size = DirSize(di);
                            di.Delete(true);
                            bytes += size;
                            files++;
                        }
                        else if (fi.LastWriteTime <= cutoff)
                        {
                            bytes += fi.Length;
                            fi.Delete();
                            files++;
                        }
                    }
                    catch { skipped++; }
                }
            }
            return "freed " + (bytes / 1048576) + " MB (" + files + " items" +
                   (skipped > 0 ? ", " + skipped + " in use" : "") + ")";
        }

        static long DirSize(DirectoryInfo d)
        {
            long total = 0;
            try
            {
                foreach (FileInfo f in d.GetFiles()) { try { total += f.Length; } catch { } }
                foreach (DirectoryInfo s in d.GetDirectories()) total += DirSize(s);
            }
            catch { }
            return total;
        }

        static string CleanDeliveryOptimization()
        {
            const string script =
                "$ErrorActionPreference='SilentlyContinue'\n" +
                "if(Get-Command Delete-DeliveryOptimizationCache -ErrorAction SilentlyContinue){\n" +
                "  Delete-DeliveryOptimizationCache -Force\n" +
                "  'ok'\n" +
                "} else { 'not available on this build' }\n";
            return RunPowerShell(script, 120000);
        }

        static string CleanComponentStore()
        {
            string outp = Run(Sys32("dism.exe"), "/Online /Cleanup-Image /StartComponentCleanup", 2400000);
            if (outp.ToLowerInvariant().Contains("completed successfully")) return "done";
            string last = outp.Length > 400 ? outp.Substring(outp.Length - 400) : outp;
            return last.Replace("\r", " ").Replace("\n", " ");
        }

        // ---------------------------------------------------------------- baseline + snapshots

        public static void LoadBaseline()
        {
            Baseline.Clear();
            if (!File.Exists(BaselineFile)) return;
            foreach (string line in File.ReadAllLines(BaselineFile))
            {
                Entry e = EntryFromLine(line);
                if (e == null) continue;
                if (!Baseline.ContainsKey(e.ItemId)) Baseline[e.ItemId] = new List<Entry>();
                Baseline[e.ItemId].Add(e);
            }
        }

        public static void SaveBaseline()
        {
            Directory.CreateDirectory(BaseDir);
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, List<Entry>> kv in Baseline)
                foreach (Entry e in kv.Value)
                    lines.Add(LineFromEntry(e));
            File.WriteAllLines(BaselineFile, lines.ToArray(), new UTF8Encoding(false));
        }

        public static bool HasBaseline(string id)
        {
            return Baseline.ContainsKey(id);
        }

        public static void RememberOriginal(Tweak t)
        {
            if (Baseline.ContainsKey(t.Id)) return;
            List<Entry> captured = Capture(t);
            if (captured.Count == 0) return;
            Baseline[t.Id] = captured;
        }

        public static bool RevertToOriginal(Tweak t)
        {
            List<Entry> entries;
            if (!Baseline.TryGetValue(t.Id, out entries) || entries.Count == 0) return false;
            bool all = true;
            foreach (Entry e in entries)
                if (!Restore(e)) all = false;
            if (t.Id == "news-interests") RestartExplorer();
            return all;
        }

        public static string NewSnapshotFolder()
        {
            Directory.CreateDirectory(SnapDir);
            string name = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string dir = System.IO.Path.Combine(SnapDir, name);
            int i = 2;
            while (Directory.Exists(dir)) dir = System.IO.Path.Combine(SnapDir, name + "-" + i++);
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static void SaveSnapshot(string dir, List<Entry> entries, string log)
        {
            List<string> lines = new List<string>();
            foreach (Entry e in entries) lines.Add(LineFromEntry(e));
            File.WriteAllLines(System.IO.Path.Combine(dir, "state.tsv"), lines.ToArray(), new UTF8Encoding(false));
            File.WriteAllText(System.IO.Path.Combine(dir, "log.txt"), log, new UTF8Encoding(false));
        }

        public static List<string> ListSnapshots()
        {
            List<string> list = new List<string>();
            if (!Directory.Exists(SnapDir)) return list;
            string[] dirs = Directory.GetDirectories(SnapDir);
            Array.Sort(dirs);
            Array.Reverse(dirs);
            foreach (string d in dirs)
                if (File.Exists(System.IO.Path.Combine(d, "state.tsv"))) list.Add(d);
            return list;
        }

        public static int RestoreSnapshot(string dir, out int failed)
        {
            failed = 0;
            int done = 0;
            string file = System.IO.Path.Combine(dir, "state.tsv");
            if (!File.Exists(file)) return 0;
            bool feeds = false;
            foreach (string line in File.ReadAllLines(file))
            {
                Entry e = EntryFromLine(line);
                if (e == null) continue;
                if (Restore(e)) done++; else failed++;
                if (e.Path == Inventory.FeedsPolicy) feeds = true;
            }
            if (feeds) RestartExplorer();
            try { File.WriteAllText(System.IO.Path.Combine(dir, "undone.txt"), DateTime.Now.ToString("s")); } catch { }
            return done;
        }

        static string Clean(string s)
        {
            if (s == null) return "";
            return s.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }

        static string LineFromEntry(Entry e)
        {
            string[] f = new string[]
            {
                Clean(e.ItemId), Clean(e.Type), Clean(e.Hive), Clean(e.Path), Clean(e.Name),
                Clean(e.KindName), e.Existed ? "1" : "0", Clean(e.ValueB64),
                Clean(e.ServiceStart), Clean(e.TaskPath), Clean(e.TaskStatus), Clean(e.AppxName)
            };
            return string.Join("\t", f);
        }

        static Entry EntryFromLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            string[] f = line.Split('\t');
            if (f.Length < 12) return null;
            Entry e = new Entry();
            e.ItemId = f[0];
            e.Type = f[1];
            e.Hive = f[2];
            e.Path = f[3];
            e.Name = f[4];
            e.KindName = f[5];
            e.Existed = f[6] == "1";
            e.ValueB64 = f[7];
            e.ServiceStart = f[8];
            e.TaskPath = f[9];
            e.TaskStatus = f[10];
            e.AppxName = f[11];
            return e;
        }

        // ---------------------------------------------------------------- system restore

        /// <summary>Empty when System Restore can make a point, otherwise the reason it cannot.</summary>
        public static string RestoreBlockedReason()
        {
            try
            {
                object v;
                RegistryValueKind k;
                if (ReadValue(RegistryHive.LocalMachine,
                        @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore", "DisableSR", out v, out k)
                    && Convert.ToInt32(v, CultureInfo.InvariantCulture) == 1)
                    return "System Restore متقفل على الجهاز";
                if (ReadValue(RegistryHive.LocalMachine,
                        @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", "DisableSR", out v, out k)
                    && Convert.ToInt32(v, CultureInfo.InvariantCulture) == 1)
                    return "System Restore متقفل بسياسة";
                if (!ServiceExists("SDRSVC")) return "خدمة System Restore مش موجودة";
            }
            catch { }
            return "";
        }

        public static string CreateRestorePoint()
        {
            string blocked = RestoreBlockedReason();
            if (blocked.Length > 0) return "skipped: " + blocked;

            const string script =
                "$ErrorActionPreference='Stop'\n" +
                "try {\n" +
                "  Checkpoint-Computer -Description 'ANIR Trim' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction Stop\n" +
                "  'ok'\n" +
                "} catch {\n" +
                "  'error: ' + $_.Exception.Message\n" +
                "}\n";
            string outp = RunPowerShell(script, 180000);
            if (outp.Trim().Equals("ok", StringComparison.OrdinalIgnoreCase)) return "ok";
            return outp.Trim();
        }
    }
}
