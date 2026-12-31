using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AnirTrim
{
    public static class AppIcon
    {
        static Icon cached;

        public static Icon Get()
        {
            if (cached != null) return cached;
            try
            {
                Bitmap b = new Bitmap(64, 64);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (GraphicsPath path = Round(new Rectangle(2, 2, 60, 60), 14))
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(22, 30, 45)))
                    using (Pen edge = new Pen(Color.FromArgb(60, 200, 120), 3f))
                    {
                        g.FillPath(fill, path);
                        g.DrawPath(edge, path);
                    }
                    using (Font f = new Font("Segoe UI", 30f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush tb = new SolidBrush(Color.White))
                    {
                        SizeF s = g.MeasureString("A", f);
                        g.DrawString("A", f, tb, (64 - s.Width) / 2f, (64 - s.Height) / 2f + 1);
                    }
                }
                cached = Icon.FromHandle(b.GetHicon());
            }
            catch { cached = SystemIcons.Application; }
            return cached;
        }

        static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // A real test: change one harmless thing, prove it changed, put it back.
            if (args != null && args.Length > 0 &&
                string.Equals(args[0], "--selftest", StringComparison.OrdinalIgnoreCase))
            {
                List<ResultRow> test = SelfTest.Run();
                SelfTest.SaveReport(test);
                using (ResultsForm f = new ResultsForm("اختبار حقيقي للبرنامج", test))
                    f.ShowDialog();
                return;
            }

            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show("ANIR Trim hit an error:\r\n\r\n" + e.Exception.Message +
                                "\r\n\r\nNothing else was changed.",
                    "ANIR Trim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                MessageBox.Show("ANIR Trim hit an error:\r\n\r\n" + (ex == null ? "unknown" : ex.Message),
                    "ANIR Trim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            SysInfo.Load();
            if (!SysInfo.IsAdmin)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath);
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    Process.Start(psi);
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "البرنامج محتاج صلاحيات الأدمن علشان يغيّر الخدمات والتطبيقات.\r\n\r\n" + ex.Message,
                        "ANIR Trim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "البرنامج مش قادر يفتح:\r\n\r\n" + ex.Message +
                    "\r\n\r\nابعتلي الرسالة دي بالظبط وأنا أصلحها. مفيش أي حاجة اتغيرت على الجهاز.",
                    "ANIR Trim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
