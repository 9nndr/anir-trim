using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace AnirTrim
{
    public class ResultRow
    {
        public bool Ok;
        public bool Verified = true;
        public string Item = "";
        public string Message = "";
        public string Raw = "";
    }

    /// <summary>Shows exactly what happened, item by item, with what Windows answered.</summary>
    public class ResultsForm : Form
    {
        readonly List<ResultRow> rows;
        readonly string title;
        ListView lv;
        TextBox raw;
        Label hint;

        public ResultsForm(string title, List<ResultRow> rows)
        {
            this.rows = rows;
            this.title = title;

            Text = title;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(900, 560);
            MinimumSize = new Size(700, 420);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(246, 247, 249);

            lv = new ListView();
            lv.Dock = DockStyle.Fill;
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.BorderStyle = BorderStyle.None;
            lv.RightToLeft = RightToLeft.Yes;
            lv.Columns.Add("الحالة", 90);
            lv.Columns.Add("العنصر", 300);
            lv.Columns.Add("النتيجة", 430);
            foreach (ColumnHeader c in lv.Columns) c.TextAlign = HorizontalAlignment.Right;
            lv.SelectedIndexChanged += delegate { ShowRaw(); };
            lv.Resize += delegate
            {
                int w = lv.ClientSize.Width;
                if (w < 300) return;
                lv.Columns[0].Width = 90;
                lv.Columns[1].Width = Math.Max(160, (w - 90) / 2);
                lv.Columns[2].Width = Math.Max(160, w - 90 - lv.Columns[1].Width);
            };

            foreach (ResultRow r in rows)
            {
                string state = !r.Ok ? "فشل" : (r.Verified ? "تم" : "اتنفذ");
                ListViewItem row = new ListViewItem(state);
                row.SubItems.Add(r.Item);
                row.SubItems.Add(r.Message);
                row.UseItemStyleForSubItems = false;
                Color back = !r.Ok ? Color.FromArgb(253, 232, 232)
                    : r.Verified ? Color.FromArgb(234, 246, 236) : Color.FromArgb(255, 244, 224);
                row.BackColor = back;
                row.SubItems[0].BackColor = back;
                row.SubItems[1].BackColor = back;
                row.SubItems[2].BackColor = back;
                row.SubItems[0].ForeColor = !r.Ok ? Color.FromArgb(176, 36, 30)
                    : r.Verified ? Color.FromArgb(24, 116, 52) : Color.FromArgb(150, 88, 0);
                row.Tag = r;
                lv.Items.Add(row);
            }

            raw = new TextBox();
            raw.Multiline = true;
            raw.ReadOnly = true;
            raw.ScrollBars = ScrollBars.Vertical;
            raw.Dock = DockStyle.Fill;
            raw.BackColor = Color.White;
            raw.RightToLeft = RightToLeft.Yes;
            raw.Font = new Font("Consolas", 8.5f);

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Horizontal;
            split.Size = new Size(900, 500);
            try { split.SplitterDistance = 330; } catch { }
            Shown += delegate { try { split.SplitterDistance = 330; } catch { } };
            split.Panel1.Controls.Add(lv);
            split.Panel2.Controls.Add(raw);
            split.Panel2.Padding = new Padding(0, 6, 0, 0);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 54;
            bottom.BackColor = Color.White;
            bottom.Padding = new Padding(12, 10, 12, 10);

            Button save = new Button();
            save.Text = "احفظ التقرير";
            save.Width = 130;
            save.Height = 30;
            save.FlatStyle = FlatStyle.System;
            save.Dock = DockStyle.Left;
            save.Click += delegate { Save(); };

            Button close = new Button();
            close.Text = "اقفل";
            close.Width = 90;
            close.Height = 30;
            close.FlatStyle = FlatStyle.System;
            close.Dock = DockStyle.Right;
            close.Click += delegate { Close(); };

            hint = new Label();
            hint.Dock = DockStyle.Fill;
            hint.TextAlign = ContentAlignment.MiddleRight;
            hint.ForeColor = Color.FromArgb(90, 90, 100);
            hint.Text = "اختار صف علشان تشوف رد ويندوز نفسه. الصفوف الحمراء هي اللي فشلت.";

            bottom.Controls.Add(hint);
            bottom.Controls.Add(save);
            bottom.Controls.Add(close);

            Controls.Add(split);
            Controls.Add(bottom);

            if (lv.Items.Count > 0) lv.Items[0].Selected = true;
        }

        void ShowRaw()
        {
            if (lv.SelectedItems.Count == 0) return;
            ResultRow r = lv.SelectedItems[0].Tag as ResultRow;
            if (r == null) return;
            raw.Text = (r.Message + "\r\n\r\n" + r.Raw).Trim();
        }

        void Save()
        {
            try
            {
                string dir = Path.Combine(Engine.BaseDir, "reports");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "report-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
                StringBuilder b = new StringBuilder();
                b.AppendLine(title + " - " + DateTime.Now.ToString("s"));
                b.AppendLine(SysInfo.Describe());
                b.AppendLine();
                foreach (ResultRow r in rows)
                {
                    b.AppendLine((r.Ok ? (r.Verified ? "[تم]     " : "[اتنفذ]  ") : "[فشل]    ") + r.Item + " :: " + r.Message);
                    if (!string.IsNullOrEmpty(r.Raw)) b.AppendLine("    " + r.Raw.Replace("\r", " ").Replace("\n", " | "));
                }
                File.WriteAllText(file, b.ToString(), new UTF8Encoding(true));
                MessageBox.Show(this, "اتحفظ في:\r\n" + file, "ANIR Trim", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "مقدرتش أحفظ: " + ex.Message, "ANIR Trim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
