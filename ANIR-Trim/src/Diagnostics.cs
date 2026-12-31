using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace AnirTrim
{
    /// <summary>Checks that prove whether this program can actually change this PC.</summary>
    public static class Diagnostics
    {
        public class Row
        {
            public string Check = "";
            public bool Ok;
            public string Detail = "";
        }

        public static List<Row> Run()
        {
            List<Row> rows = new List<Row>();

            rows.Add(Version());
            rows.Add(Admin());
            rows.Add(RegProbe(RegistryHive.LocalMachine, @"SOFTWARE\AnirTrimProbe", "HKLM (كل الجهاز)"));
            rows.Add(RegProbe(RegistryHive.CurrentUser, @"SOFTWARE\AnirTrimProbe", "HKCU (المستخدم)"));
            rows.Add(Sc());
            rows.Add(Schtasks());
            rows.Add(PowerShell());
            rows.Add(Appx());
            rows.Add(Tasks());
            rows.Add(Restore());
            rows.Add(Dism());
            rows.Add(Store());
            rows.Add(Dump());
            return rows;
        }

        static Row Version()
        {
            Row r = new Row();
            r.Check = "نظام التشغيل";
            r.Ok = SysInfo.IsWindows10;
            r.Detail = SysInfo.Describe();
            return r;
        }

        static Row Admin()
        {
            Row r = new Row();
            r.Check = "صلاحيات الأدمن";
            r.Ok = SysInfo.IsAdmin;
            try
            {
                r.Detail = WindowsIdentity.GetCurrent().Name + (r.Ok ? "  (أدمن كامل)" : "  (من غير صلاحيات)");
            }
            catch { r.Detail = r.Ok ? "أدمن" : "مش أدمن"; }
            return r;
        }

        static Row RegProbe(RegistryHive hive, string path, string label)
        {
            Row r = new Row();
            r.Check = "كتابة وقراءة في " + label;
            const string name = "ProbeValue";
            try
            {
                Engine.WriteValue(hive, path, name, 4242, RegistryValueKind.DWord);
                object v;
                RegistryValueKind k;
                bool read = Engine.ReadValue(hive, path, name, out v, out k);
                bool same = read && Convert.ToInt32(v, CultureInfo.InvariantCulture) == 4242;
                Engine.DeleteValue(hive, path, name);
                r.Ok = same;
                r.Detail = same ? "كتب وقرأ ومسح" : "كتب بس القراءة رجعت غلط";
            }
            catch (Exception ex)
            {
                r.Ok = false;
                r.Detail = ex.Message;
            }
            return r;
        }

        static Row Sc()
        {
            Row r = new Row();
            r.Check = "أداة الخدمات sc.exe";
            string outp;
            int code = Engine.RunEx("sc.exe", "query DiagTrack", 20000, out outp);
            r.Ok = code == 0;
            r.Detail = "كود الخروج " + code + "  ·  " + First(outp, 160);
            return r;
        }

        static Row Schtasks()
        {
            Row r = new Row();
            r.Check = "أداة المهام schtasks.exe";
            string outp;
            int code = Engine.RunEx("schtasks.exe", "/Query /FO CSV", 60000, out outp);
            int lines = outp.Split('\n').Length;
            r.Ok = code == 0 && lines > 3;
            r.Detail = "كود الخروج " + code + "  ·  " + lines + " سطر";
            return r;
        }

        static Row PowerShell()
        {
            Row r = new Row();
            r.Check = "PowerShell";
            string outp = Engine.RunPowerShell("$PSVersionTable.PSVersion.ToString()", 60000).Trim();
            r.Ok = outp.Length > 0 && outp.IndexOf("error", StringComparison.OrdinalIgnoreCase) < 0;
            r.Detail = outp.Length > 0 ? outp : "مفيش رد";
            return r;
        }

        static Row Appx()
        {
            Row r = new Row();
            r.Check = "قراءة تطبيقات ويندوز";
            Engine.RefreshAppx();
            r.Ok = Engine.AppxReadOk;
            r.Detail = Engine.AppxReadOk
                ? Engine.AppxCount + " حزمة مقروءة"
                : "فشلت القراءة: " + Engine.AppxError;
            return r;
        }

        static Row Tasks()
        {
            Row r = new Row();
            r.Check = "قراءة حالة المهام";
            Engine.RefreshTasks();
            r.Ok = Engine.TaskReadOk;
            r.Detail = Engine.TaskReadOk
                ? Engine.TaskCount + " مهمة مقروءة"
                : "فشلت القراءة: " + Engine.TaskError;
            return r;
        }

        static Row Restore()
        {
            Row r = new Row();
            r.Check = "System Restore";
            string blocked = Engine.RestoreBlockedReason();
            r.Ok = blocked.Length == 0;
            r.Detail = blocked.Length == 0 ? "شغال، ينفع نعمل نقطة استعادة" : blocked;
            return r;
        }

        static Row Store()
        {
            Row r = new Row();
            r.Check = "مجلد تطبيقات ويندوز";
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string apps = Path.Combine(win, "Program Files", "WindowsApps");
            if (!Directory.Exists(apps)) apps = @"C:\Program Files\WindowsApps";
            int n = 0;
            try { if (Directory.Exists(apps)) n = Directory.GetDirectories(apps).Length; } catch { }
            r.Ok = true;
            r.Detail = Directory.Exists(apps)
                ? "موجود وفيه " + n + " فولدر"
                : "مش موجود، يعني النسخة دي اتشالت منها التطبيقات وقت البناء";
            return r;
        }

        static Row Dump()
        {
            Row r = new Row();
            r.Check = "حفظ قائمة التطبيقات المقروءة";
            try
            {
                Directory.CreateDirectory(Engine.BaseDir);
                string file = Path.Combine(Engine.BaseDir, "appx-dump-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
                Engine.WritePackageDump(file);
                r.Ok = Engine.Packages.Count > 0;
                r.Detail = Engine.Packages.Count + " حزمة  ·  " + file;
            }
            catch (Exception ex)
            {
                r.Ok = false;
                r.Detail = ex.Message;
            }
            return r;
        }

        static Row Dism()
        {
            Row r = new Row();
            r.Check = "أداة المكونات dism.exe";
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string exe = Path.Combine(win, "System32", "dism.exe");
            r.Ok = File.Exists(exe);
            r.Detail = r.Ok ? exe : "مش موجود";
            return r;
        }

        static string First(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.Replace("\r", " ").Replace("\n", " | ");
            return text.Length > max ? text.Substring(0, max) : text;
        }

        public static string Report(List<Row> rows)
        {
            StringBuilder b = new StringBuilder();
            b.AppendLine("ANIR Trim - " + DateTime.Now.ToString("s"));
            b.AppendLine(SysInfo.Describe());
            b.AppendLine();
            foreach (Row r in rows)
                b.AppendLine((r.Ok ? "[OK]   " : "[FAIL] ") + r.Check + " :: " + r.Detail);

            b.AppendLine();
            b.AppendLine("--- packages read (" + Engine.Packages.Count + ") ---");
            int n = 0;
            foreach (AppxMatcher.Package p in Engine.Packages)
            {
                if (n++ >= 400) { b.AppendLine("..."); break; }
                b.AppendLine(p.Name + "\t" + p.Full);
            }
            return b.ToString();
        }
    }
}
