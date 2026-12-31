using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace AnirTrim
{
    /// <summary>Changes one harmless real thing on this PC and puts it back, to prove the program can act.</summary>
    public static class SelfTest
    {
        public static List<ResultRow> Run()
        {
            List<ResultRow> rows = new List<ResultRow>();
            rows.Add(Check("صلاحيات الأدمن", SysInfo.IsAdmin, SysInfo.IsAdmin ? "أدمن كامل" : "مش أدمن، كل حاجة تحتاج أدمن هتفشل"));

            rows.Add(Registry());
            rows.Add(Service());
            rows.Add(Task());
            rows.Add(Appx());
            return rows;
        }

        static ResultRow Check(string item, bool ok, string message)
        {
            ResultRow r = new ResultRow();
            r.Item = item;
            r.Ok = ok;
            r.Message = message;
            return r;
        }

        static ResultRow Registry()
        {
            const string path = @"SOFTWARE\AnirTrimSelfTest";
            const string name = "Probe";
            try
            {
                Engine.WriteValue(RegistryHive.LocalMachine, path, name, 777, RegistryValueKind.DWord);
                object v;
                RegistryValueKind k;
                bool read = Engine.ReadValue(RegistryHive.LocalMachine, path, name, out v, out k);
                bool ok = read && Convert.ToInt32(v) == 777;
                Engine.DeleteValue(RegistryHive.LocalMachine, path, name);
                return Check("كتابة في رجستري الجهاز (HKLM)", ok,
                    ok ? "كتب وقرأ ومسح بنجاح" : "الكتابة اتنفذت والقراءة رجعت " + (read ? Convert.ToString(v) : "مفيش قيمة"));
            }
            catch (Exception ex)
            {
                return Check("كتابة في رجستري الجهاز (HKLM)", false, ex.Message);
            }
        }

        static ResultRow Service()
        {
            string[] candidates = { "RetailDemo", "Fax", "WMPNetworkSvc", "DiagTrack", "dmwappushservice" };
            string name = null;
            foreach (string c in candidates)
                if (Engine.ServiceExists(c)) { name = c; break; }

            if (name == null)
                return Check("قفل خدمة حقيقية", false, "مفيش خدمة تجريبية على الجهاز، مش قادر أختبر");

            string before = Engine.GetServiceStart(name);
            if (string.Equals(before, "Disabled", StringComparison.OrdinalIgnoreCase))
                return Check("قفل خدمة حقيقية", true, "الخدمة " + name + " مقفولة أصلًا، اتخطيناها");

            try
            {
                string outp;
                bool sent = Engine.SetServiceStartRaw(name, "Disabled", out outp);
                bool off = string.Equals(Engine.GetServiceStart(name), "Disabled", StringComparison.OrdinalIgnoreCase);

                // Put it back exactly as it was, whatever happened.
                string back;
                Engine.SetServiceStartRaw(name, before, out back);
                bool restored = string.Equals(Engine.GetServiceStart(name), before, StringComparison.OrdinalIgnoreCase);

                bool ok = sent && off && restored;
                return Check("قفل خدمة حقيقية (" + name + ")", ok,
                    (off ? "الخدمة اتقفلت فعلاً" : "الخدمة مجابتش معايا") +
                    (restored ? "، ورجعت " + before : "، ومقدرتش أرجّعها") +
                    "  ·  " + Trim(outp));
            }
            catch (Exception ex)
            {
                return Check("قفل خدمة حقيقية (" + name + ")", false, ex.Message);
            }
        }

        static ResultRow Task()
        {
            Engine.RefreshTasks();
            string target = null;
            foreach (string t in new string[]
            {
                @"\Microsoft\Windows\Application Experience\ProgramDataUpdater",
                @"\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector"
            })
            {
                if (Engine.TaskStatus(t) == "enabled") { target = t; break; }
            }

            if (target == null)
                return Check("قفل مهمة حقيقية", false, "مفيش مهمة تجريبية موجودة، مش قادر أختبر");

            try
            {
                string outp;
                bool sent = Engine.SetTaskRaw(target, false, out outp);
                Engine.RefreshTasks();
                bool off = Engine.TaskStatus(target) == "disabled";

                string back;
                Engine.SetTaskRaw(target, true, out back);
                Engine.RefreshTasks();
                bool restored = Engine.TaskStatus(target) == "enabled";

                bool ok = sent && off && restored;
                return Check("قفل مهمة حقيقية", ok,
                    (off ? "المهمة اتقفلت فعلاً" : "المهمة مجابتش معايا") +
                    (restored ? "، ورجعت شغالة" : "، ومقدرتش أرجّعها") +
                    "  ·  " + Trim(outp));
            }
            catch (Exception ex)
            {
                return Check("قفل مهمة حقيقية", false, ex.Message);
            }
        }

        static ResultRow Appx()
        {
            Engine.RefreshAppx();
            bool ok = Engine.AppxCount > 5;
            return Check("قراءة تطبيقات ويندوز", ok,
                Engine.AppxCount + " حزمة مقروءة" + (ok ? "" : "  ·  لو الرقم ده صفر، مش هينفع يشيل أي تطبيق"));
        }

        static string Trim(string s)
        {
            if (string.IsNullOrEmpty(s)) return "مفيش رد من ويندوز";
            s = s.Replace("\r", " ").Replace("\n", " | ");
            return s.Length > 200 ? s.Substring(0, 200) : s;
        }

        public static string Report(List<ResultRow> rows)
        {
            StringBuilder b = new StringBuilder();
            b.AppendLine("ANIR Trim self test - " + DateTime.Now.ToString("s"));
            b.AppendLine(SysInfo.Describe());
            b.AppendLine();
            foreach (ResultRow r in rows)
                b.AppendLine((r.Ok ? "[OK]   " : "[FAIL] ") + r.Item + " :: " + r.Message);
            return b.ToString();
        }

        public static void SaveReport(List<ResultRow> rows)
        {
            try
            {
                Directory.CreateDirectory(Engine.BaseDir);
                File.WriteAllText(
                    Path.Combine(Engine.BaseDir, "selftest-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt"),
                    Report(rows), new UTF8Encoding(true));
            }
            catch { }
        }
    }
}
