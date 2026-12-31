using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace AnirTrim
{
    /// <summary>Runs the changes on a worker thread so the window never freezes, and reports every step.</summary>
    public class ApplyForm : Form
    {
        public readonly List<ResultRow> Results = new List<ResultRow>();

        readonly List<Tweak> toApply;
        readonly List<Tweak> toRevert;
        readonly List<InvItem> inv;
        readonly string dir;
        readonly List<Entry> before;
        readonly StringBuilder log = new StringBuilder();
        readonly int total;

        Label lblNow;
        Label lblCount;
        ProgressBar bar;
        ListBox feed;
        Button btnCancel;
        volatile bool cancel;
        volatile bool running;

        public ApplyForm(List<Tweak> toApply, List<Tweak> toRevert, List<InvItem> inv, string dir, List<Entry> before)
        {
            this.toApply = toApply;
            this.toRevert = toRevert;
            this.inv = inv;
            this.dir = dir;
            this.before = before;
            this.total = toApply.Count + inv.Count + toRevert.Count;

            Text = "بيطبّق التغييرات";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(620, 430);
            MinimumSize = new Size(520, 360);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ControlBox = false;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(246, 247, 249);

            lblNow = new Label();
            lblNow.Dock = DockStyle.Top;
            lblNow.Height = 34;
            lblNow.TextAlign = ContentAlignment.MiddleRight;
            lblNow.Font = new Font("Segoe UI Semibold", 10f);
            lblNow.Text = "بادي...";
            lblNow.Padding = new Padding(8, 0, 8, 0);

            lblCount = new Label();
            lblCount.Dock = DockStyle.Top;
            lblCount.Height = 24;
            lblCount.TextAlign = ContentAlignment.MiddleRight;
            lblCount.ForeColor = Color.FromArgb(90, 90, 100);
            lblCount.Text = "0 من " + total;
            lblCount.Padding = new Padding(8, 0, 8, 0);

            bar = new ProgressBar();
            bar.Dock = DockStyle.Top;
            bar.Height = 14;
            bar.Maximum = Math.Max(1, total);
            bar.Style = ProgressBarStyle.Continuous;

            feed = new ListBox();
            feed.Dock = DockStyle.Fill;
            feed.BorderStyle = BorderStyle.FixedSingle;
            feed.RightToLeft = RightToLeft.Yes;
            feed.HorizontalScrollbar = true;

            Panel barHost = new Panel();
            barHost.Dock = DockStyle.Top;
            barHost.Height = 26;
            barHost.Padding = new Padding(8, 6, 8, 6);
            barHost.Controls.Add(bar);

            Panel cancelHost = new Panel();
            cancelHost.Dock = DockStyle.Bottom;
            cancelHost.Height = 52;
            cancelHost.BackColor = Color.White;
            cancelHost.Padding = new Padding(10, 10, 10, 10);

            btnCancel = new Button();
            btnCancel.Text = "إلغاء";
            btnCancel.Width = 100;
            btnCancel.Height = 30;
            btnCancel.FlatStyle = FlatStyle.System;
            btnCancel.Dock = DockStyle.Left;
            btnCancel.Click += delegate
            {
                cancel = true;
                btnCancel.Enabled = false;
                lblNow.Text = "بيوقف بعد الخطوة الحالية...";
            };
            cancelHost.Controls.Add(btnCancel);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(8, 0, 8, 4);
            body.Controls.Add(feed);

            Controls.Add(body);
            Controls.Add(barHost);
            Controls.Add(lblCount);
            Controls.Add(lblNow);
            Controls.Add(cancelHost);

            FormClosing += delegate (object sender, FormClosingEventArgs e)
            {
                // Never let the window close while the changes are still running:
                // the caller would carry on while the work continues in the background.
                if (running && DialogResult != DialogResult.OK)
                {
                    e.Cancel = true;
                    cancel = true;
                    btnCancel.Enabled = false;
                    lblNow.Text = "بيوقف بعد الخطوة الحالية...";
                }
            };

            Shown += delegate
            {
                running = true;
                Thread th = new Thread(Work);
                th.IsBackground = true;
                th.Start();
            };
        }

        void Note(string text)
        {
            try
            {
                Invoke((MethodInvoker)delegate
                {
                    feed.Items.Add(text);
                    feed.TopIndex = Math.Max(0, feed.Items.Count - 1);
                });
            }
            catch { }
        }

        void Step(int done, string what)
        {
            try
            {
                Invoke((MethodInvoker)delegate
                {
                    lblNow.Text = what;
                    lblCount.Text = done + " من " + total;
                    bar.Value = Math.Min(bar.Maximum, done);
                });
            }
            catch { }
        }

        void Marquee(bool on)
        {
            try
            {
                Invoke((MethodInvoker)delegate
                {
                    bar.Style = on ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
                });
            }
            catch { }
        }

        void Add(string item, OpResult r)
        {
            ResultRow row = new ResultRow();
            row.Item = item;
            row.Ok = r.Ok;
            row.Verified = r.Verified;
            row.Message = r.Message;
            row.Raw = r.Raw;
            Results.Add(row);
            Note((r.Ok ? (r.Verified ? "✔ " : "• ") : "✘ ") + item + "  —  " + r.Message);
        }

        void Work()
        {
            int done = 0;
            try
            {
                log.AppendLine("ANIR Trim " + DateTime.Now.ToString("s"));
                log.AppendLine(SysInfo.Describe());

                string blocked = Engine.RestoreBlockedReason();
                string rp;
                if (blocked.Length > 0)
                {
                    rp = "skipped: " + blocked;
                }
                else
                {
                    Step(0, "بيعمل نقطة استعادة... (دوس «إلغاء» تتخطى الخطوة دي)");
                    Marquee(true);
                    rp = Engine.CreateRestorePoint();
                    Marquee(false);
                    if (cancel)
                    {
                        // Cancel during the restore point only skips it; the changes still run.
                        cancel = false;
                        btnCancel.Enabled = true;
                        rp = "skipped: اتخطت منك";
                        Note("• نقطة الاستعادة اتخطت، التغييرات هتتنفذ عادي");
                    }
                }
                log.AppendLine("restore point: " + rp);

                ResultRow rpRow = new ResultRow();
                rpRow.Item = "نقطة الاستعادة";
                if (rp.Equals("ok", StringComparison.OrdinalIgnoreCase))
                {
                    rpRow.Ok = true;
                    rpRow.Message = "اتعملت";
                }
                else if (rp.StartsWith("skipped", StringComparison.OrdinalIgnoreCase))
                {
                    rpRow.Ok = true;
                    rpRow.Verified = false;
                    int c = rp.IndexOf(':');
                    rpRow.Message = "اتخطت: " + S.RestoreSkip(c > 0 ? rp.Substring(c + 1).Trim() : rp);
                }
                else
                {
                    rpRow.Ok = false;
                    rpRow.Message = "مش اتعملت";
                    rpRow.Raw = rp;
                }
                Results.Add(rpRow);
                Note(rpRow.Ok ? "• نقطة الاستعادة: " + rpRow.Message : "✘ نقطة الاستعادة: " + rpRow.Message);

                foreach (Tweak t in toApply)
                {
                    if (cancel) break;
                    Step(done, S.StatusApplying + t.Title);
                    OpResult r;
                    try { r = Engine.Apply(t); }
                    catch (Exception ex) { r = OpResult.Bad("خطأ: " + ex.Message, ""); }
                    log.AppendLine("apply\t" + t.Id + "\t" + (r.Ok ? "OK" : "FAIL") + "\t" + r.Message + "\t" + r.Raw);
                    Add(t.Title, r);
                    done++;
                }

                foreach (InvItem it in inv)
                {
                    if (cancel) break;
                    Step(done, S.StatusApplying + it.Name);
                    OpResult r;
                    try { r = Inventory.Act(it); }
                    catch (Exception ex) { r = OpResult.Bad("خطأ: " + ex.Message, ""); }
                    log.AppendLine("inv\t" + it.Cat + "\t" + it.Key + "\t" + (r.Ok ? "OK" : "FAIL") + "\t" + r.Message + "\t" + r.Raw);
                    Add(it.Name, r);
                    done++;
                }

                foreach (Tweak t in toRevert)
                {
                    if (cancel) break;
                    Step(done, S.StatusReverting + t.Title);
                    bool ok;
                    try { ok = Engine.RevertToOriginal(t); } catch { ok = false; }
                    log.AppendLine("revert\t" + t.Id + "\t" + (ok ? "OK" : "FAIL"));
                    ResultRow row = new ResultRow();
                    row.Item = t.Title;
                    row.Ok = ok;
                    row.Message = ok ? "رجع" : "مقدرتش أرجّعه";
                    Results.Add(row);
                    Note((ok ? "✔ " : "✘ ") + t.Title);
                    done++;
                }

                Engine.SaveSnapshot(dir, before, log.ToString());
                Step(total, cancel ? "اتوقف" : "خلص");
            }
            catch (Exception ex)
            {
                log.AppendLine("fatal: " + ex);
                ResultRow row = new ResultRow();
                row.Item = "التطبيق نفسه";
                row.Ok = false;
                row.Message = "وقفت على خطأ: " + ex.Message;
                Results.Add(row);
            }
            finally
            {
                running = false;
                try { Invoke((MethodInvoker)delegate { DialogResult = DialogResult.OK; Close(); }); }
                catch { }
            }
        }
    }
}
