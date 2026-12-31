using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace AnirTrim
{
    public class MainForm : Form
    {
        // colours: green safe, orange careful, red locked
        static readonly Color GreenBack = Color.FromArgb(234, 246, 236);
        static readonly Color OrangeBack = Color.FromArgb(255, 244, 224);
        static readonly Color RedBack = Color.FromArgb(253, 232, 232);
        static readonly Color GreenText = Color.FromArgb(24, 116, 52);
        static readonly Color OrangeText = Color.FromArgb(150, 88, 0);
        static readonly Color RedText = Color.FromArgb(176, 36, 30);
        static readonly Color Ink = Color.FromArgb(32, 32, 40);
        static readonly Color Dim = Color.FromArgb(120, 120, 130);

        readonly List<Tweak> items = new List<Tweak>();
        readonly Dictionary<Cat, ListView> invLists = new Dictionary<Cat, ListView>();
        readonly Dictionary<Cat, List<InvItem>> invData = new Dictionary<Cat, List<InvItem>>();
        readonly Dictionary<Cat, bool> loaded = new Dictionary<Cat, bool>();
        readonly Dictionary<string, int> iconCache = new Dictionary<string, int>();

        ImageList icons;
        ListView lvCurated;
        ListView lvKept;
        TabControl tabs;
        Label lblHead, lblSub, lblStatus;
        Label lblDTitle, lblDRisk;
        TextBox txtWhat, txtEffect, txtUndo;
        Button btnApply, btnUndo, btnRescan, btnFolder, btnRestore, btnRec, btnNone, btnDiag;
        ComboBox cboSnapshots;
        bool suppressCheck;
        bool ready;

        public MainForm()
        {
            Text = S.AppTitle;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1120, 720);
            MinimumSize = new Size(940, 600);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(246, 247, 249);
            Icon = AppIcon.Get();

            SysInfo.Load();
            Engine.LoadBaseline();

            BuildUi();
            Load += delegate { InitialScan(); };
        }

        // ------------------------------------------------------------------ ui

        void BuildUi()
        {
            icons = new ImageList();
            icons.ImageSize = new Size(20, 20);
            icons.ColorDepth = ColorDepth.Depth32Bit;

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 82;
            header.Padding = new Padding(16, 10, 16, 4);
            header.BackColor = Color.White;

            lblHead = new Label();
            lblHead.Text = S.Head;
            lblHead.Font = new Font("Segoe UI Semibold", 15f);
            lblHead.AutoSize = false;
            lblHead.Dock = DockStyle.Top;
            lblHead.Height = 30;
            lblHead.TextAlign = ContentAlignment.MiddleRight;

            lblSub = new Label();
            lblSub.AutoSize = false;
            lblSub.Dock = DockStyle.Bottom;
            lblSub.Height = 42;
            lblSub.ForeColor = Color.FromArgb(70, 70, 80);
            lblSub.Text = S.Loading;
            lblSub.TextAlign = ContentAlignment.MiddleRight;
            header.Controls.Add(lblHead);
            header.Controls.Add(lblSub);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 96;
            bottom.Padding = new Padding(16, 6, 16, 8);
            bottom.BackColor = Color.White;

            lblStatus = new Label();
            lblStatus.Dock = DockStyle.Top;
            lblStatus.Height = 40;
            lblStatus.ForeColor = Color.FromArgb(60, 60, 70);
            lblStatus.Text = S.StatusIntro + S.DblClickHint;
            lblStatus.TextAlign = ContentAlignment.MiddleRight;

            btnApply = MakeButton(S.BtnApply, 150);
            btnApply.Font = new Font("Segoe UI Semibold", 9.5f);
            btnApply.Click += delegate { ApplyChanges(); };

            btnUndo = MakeButton(S.BtnUndo, 100);
            btnUndo.Click += delegate { UndoLast(); };

            btnRestore = MakeButton(S.BtnRestore, 110);
            btnRestore.Click += delegate { MakeRestorePoint(); };

            btnRec = MakeButton(S.BtnRecommended, 145);
            btnRec.Click += delegate { SelectDefaults(); };

            btnNone = MakeButton(S.BtnClear, 95);
            btnNone.Click += delegate { ClearTicks(); };

            btnRescan = MakeButton(S.BtnRescan, 80);
            btnRescan.Click += delegate { InitialScan(); };

            btnDiag = MakeButton(S.BtnDiagnose, 120);
            btnDiag.Click += delegate { RunDiagnostics(); };

            btnFolder = MakeButton(S.BtnSnapshots, 90);
            btnFolder.Click += delegate { OpenFolder(); };

            cboSnapshots = new ComboBox();
            cboSnapshots.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSnapshots.Width = 160;

            TableLayoutPanel bottomLayout = new TableLayoutPanel();
            bottomLayout.Dock = DockStyle.Fill;
            bottomLayout.ColumnCount = 1;
            bottomLayout.RowCount = 2;
            bottomLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            bottomLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.FlowDirection = FlowDirection.LeftToRight;
            bar.WrapContents = false;
            bar.Controls.Add(btnRec);
            bar.Controls.Add(btnNone);
            bar.Controls.Add(btnRescan);
            bar.Controls.Add(btnDiag);
            bar.Controls.Add(Spacer(10));
            bar.Controls.Add(cboSnapshots);
            bar.Controls.Add(btnUndo);
            bar.Controls.Add(btnRestore);
            bar.Controls.Add(btnFolder);
            bar.Controls.Add(Spacer(10));
            bar.Controls.Add(btnApply);

            bottomLayout.Controls.Add(lblStatus, 0, 0);
            bottomLayout.Controls.Add(bar, 0, 1);
            bottom.Controls.Add(bottomLayout);

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Padding = new Point(14, 6);
            tabs.SelectedIndexChanged += delegate { EnsureTabLoaded(); };

            tabs.TabPages.Add(BuildCuratedTab());
            tabs.TabPages.Add(BuildInvTab(Cat.Program, S.TabPrograms));
            tabs.TabPages.Add(BuildInvTab(Cat.Appx, S.TabApps));
            tabs.TabPages.Add(BuildInvTab(Cat.Service, S.TabServices));
            tabs.TabPages.Add(BuildInvTab(Cat.Task, S.TabTasks));
            tabs.TabPages.Add(BuildInvTab(Cat.Feature, S.TabFeatures));
            tabs.TabPages.Add(BuildInvTab(Cat.Startup, S.TabStartup));
            tabs.TabPages.Add(BuildKeptTab());

            Controls.Add(tabs);
            Controls.Add(bottom);
            Controls.Add(header);
        }

        TabPage BuildCuratedTab()
        {
            TabPage p = new TabPage(S.TabCurated);
            p.BackColor = Color.FromArgb(246, 247, 249);
            p.Padding = new Padding(8);

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Vertical;
            split.FixedPanel = FixedPanel.Panel2;
            split.Size = new Size(1100, 640);
            try { split.SplitterDistance = 640; } catch { }
            Shown += delegate { try { split.SplitterDistance = 640; } catch { } };

            lvCurated = NewList();
            lvCurated.ItemCheck += CuratedCheck;
            lvCurated.SelectedIndexChanged += delegate { ShowDetails(); };
            lvCurated.DoubleClick += ToggleRow;
            split.Panel1.Controls.Add(lvCurated);
            split.Panel2.Controls.Add(BuildDetails());
            p.Controls.Add(split);
            return p;
        }

        TabPage BuildInvTab(Cat cat, string title)
        {
            TabPage p = new TabPage(title);
            p.BackColor = Color.FromArgb(246, 247, 249);
            p.Padding = new Padding(8);

            ListView lv = NewList();
            lv.ItemCheck += InventoryCheck;
            lv.DoubleClick += ToggleRow;
            invLists[cat] = lv;
            loaded[cat] = false;
            p.Controls.Add(lv);
            p.Tag = cat;
            return p;
        }

        TabPage BuildKeptTab()
        {
            TabPage p = new TabPage(S.TabKept);
            p.BackColor = Color.FromArgb(246, 247, 249);
            p.Padding = new Padding(8);
            lvKept = new ListView();
            lvKept.Dock = DockStyle.Fill;
            lvKept.View = View.Details;
            lvKept.FullRowSelect = true;
            lvKept.BorderStyle = BorderStyle.None;
            lvKept.SmallImageList = icons;
            lvKept.RightToLeft = RightToLeft.Yes;
            lvKept.Columns.Add(S.ColArea, 240);
            lvKept.Columns.Add(S.ColKeepWhy, 700);
            foreach (ColumnHeader c in lvKept.Columns) c.TextAlign = HorizontalAlignment.Right;
            p.Controls.Add(lvKept);
            return p;
        }

        ListView NewList()
        {
            ListView lv = new ListView();
            lv.Dock = DockStyle.Fill;
            lv.View = View.Details;
            lv.CheckBoxes = true;
            lv.FullRowSelect = true;
            lv.MultiSelect = false;
            lv.HideSelection = false;
            lv.ShowGroups = true;
            lv.BorderStyle = BorderStyle.None;
            lv.SmallImageList = icons;
            lv.RightToLeft = RightToLeft.Yes;
            lv.Columns.Add(S.ColName, 330);
            lv.Columns.Add(S.ColFrom, 95);
            lv.Columns.Add(S.ColRisk, 80);
            lv.Columns.Add(S.ColState, 105);
            lv.Columns.Add(S.ColWhy, 330);
            foreach (ColumnHeader c in lv.Columns) c.TextAlign = HorizontalAlignment.Right;
            lv.Resize += delegate { LayoutColumns(lv); };
            return lv;
        }

        void LayoutColumns(ListView lv)
        {
            int w = lv.ClientSize.Width;
            if (w < 400) return;
            lv.Columns[0].Width = Math.Max(220, w - 640);
            lv.Columns[1].Width = 95;
            lv.Columns[2].Width = 80;
            lv.Columns[3].Width = 105;
            lv.Columns[4].Width = Math.Max(220, w - lv.Columns[0].Width - 280);
        }

        Control BuildDetails()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = 1;
            t.Padding = new Padding(10, 4, 6, 4);
            t.BackColor = Color.FromArgb(246, 247, 249);

            t.RowCount = 8;
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 32));

            lblDTitle = new Label();
            lblDTitle.Dock = DockStyle.Fill;
            lblDTitle.Font = new Font("Segoe UI Semibold", 11.5f);
            lblDTitle.Text = S.DetailsEmpty;
            lblDTitle.TextAlign = ContentAlignment.MiddleRight;
            t.Controls.Add(lblDTitle, 0, 0);

            lblDRisk = new Label();
            lblDRisk.Dock = DockStyle.Fill;
            lblDRisk.ForeColor = Dim;
            lblDRisk.TextAlign = ContentAlignment.MiddleRight;
            t.Controls.Add(lblDRisk, 0, 1);

            t.Controls.Add(Header(S.DetailsWhat), 0, 2);
            txtWhat = DetailBox();
            t.Controls.Add(txtWhat, 0, 3);

            t.Controls.Add(Header(S.DetailsEffect), 0, 4);
            txtEffect = DetailBox();
            t.Controls.Add(txtEffect, 0, 5);

            t.Controls.Add(Header(S.DetailsUndo), 0, 6);
            txtUndo = DetailBox();
            t.Controls.Add(txtUndo, 0, 7);

            return t;
        }

        static Label Header(string s)
        {
            Label l = new Label();
            l.Text = s;
            l.Dock = DockStyle.Fill;
            l.Font = new Font("Segoe UI Semibold", 8.5f);
            l.ForeColor = Color.FromArgb(110, 110, 120);
            return l;
        }

        static TextBox DetailBox()
        {
            TextBox b = new TextBox();
            b.Multiline = true;
            b.ReadOnly = true;
            b.WordWrap = true;
            b.ScrollBars = ScrollBars.Vertical;
            b.BorderStyle = BorderStyle.FixedSingle;
            b.BackColor = Color.White;
            b.Dock = DockStyle.Fill;
            b.RightToLeft = RightToLeft.Yes;
            b.TextAlign = HorizontalAlignment.Right;
            return b;
        }

        static Button MakeButton(string text, int width)
        {
            Button b = new Button();
            b.Text = text;
            b.Width = width;
            b.Height = 30;
            b.FlatStyle = FlatStyle.System;
            return b;
        }

        static Control Spacer(int w)
        {
            Panel p = new Panel();
            p.Width = w;
            p.Height = 10;
            return p;
        }

        // ------------------------------------------------------------------ icons

        int IconFor(string key, Image img)
        {
            if (key != null && iconCache.ContainsKey(key)) return iconCache[key];
            icons.Images.Add(img);
            int idx = icons.Images.Count - 1;
            if (key != null) iconCache[key] = idx;
            return idx;
        }

        int LetterIcon(string name, string origin)
        {
            string letter = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();
            Color c = origin == "Microsoft" ? Color.FromArgb(16, 110, 190)
                : origin == "Third-party" ? Color.FromArgb(122, 90, 200)
                : Color.FromArgb(70, 90, 110);
            return IconFor("letter:" + letter + ":" + origin, Glyphs.Circle(letter, c));
        }

        int IconForInv(InvItem it)
        {
            if (it.Cat == Cat.Appx && !string.IsNullOrEmpty(it.IconPath))
            {
                string k = "appx:" + it.IconPath;
                if (iconCache.ContainsKey(k)) return iconCache[k];
                Image img = Glyphs.FromPng(it.IconPath);
                if (img != null) return IconFor(k, img);
            }
            if (!string.IsNullOrEmpty(it.IconPath) && (it.Cat == Cat.Program || it.Cat == Cat.Startup))
            {
                string k = "exe:" + it.IconPath;
                if (iconCache.ContainsKey(k)) return iconCache[k];
                Image img = Glyphs.FromExe(it.IconPath);
                if (img != null) return IconFor(k, img);
            }
            if (it.Cat == Cat.Service) return IconFor("svc", Glyphs.Circle("S", Color.FromArgb(70, 90, 110)));
            if (it.Cat == Cat.Task) return IconFor("task", Glyphs.Circle("T", Color.FromArgb(150, 110, 20)));
            if (it.Cat == Cat.Feature) return IconFor("feat", Glyphs.Square("F", Color.FromArgb(80, 80, 140)));
            if (it.Cat == Cat.Startup) return IconFor("start", Glyphs.Circle("^", Color.FromArgb(40, 120, 120)));
            return LetterIcon(it.Name, it.Origin);
        }

        // ------------------------------------------------------------------ rows

        static Color BackFor(Risk r)
        {
            if (r == Risk.High) return RedBack;
            if (r == Risk.Medium) return OrangeBack;
            return GreenBack;
        }

        static Color TextFor(Risk r)
        {
            if (r == Risk.High) return RedText;
            if (r == Risk.Medium) return OrangeText;
            return GreenText;
        }

        static string RiskWord(Risk r, bool locked)
        {
            if (locked) return S.RiskLocked;
            if (r == Risk.Medium) return S.RiskCareful;
            return S.RiskSafe;
        }

        ListViewItem AddRow(ListView lv, int icon, string name, string origin, Risk risk, bool locked,
                            string state, string why, object tag, bool checkable)
        {
            ListViewItem row = new ListViewItem(name, icon);
            row.SubItems.Add(S.Origin(origin));
            row.SubItems.Add(RiskWord(risk, locked));
            row.SubItems.Add(state);
            row.SubItems.Add(why);
            row.UseItemStyleForSubItems = false;
            row.BackColor = BackFor(risk);
            row.SubItems[0].BackColor = row.BackColor;
            row.SubItems[1].BackColor = row.BackColor;
            row.SubItems[2].BackColor = row.BackColor;
            row.SubItems[3].BackColor = row.BackColor;
            row.SubItems[4].BackColor = row.BackColor;
            row.SubItems[2].ForeColor = TextFor(risk);
            row.SubItems[0].ForeColor = locked ? Dim : Ink;
            row.SubItems[1].ForeColor = Dim;
            row.SubItems[3].ForeColor = Dim;
            row.SubItems[4].ForeColor = locked ? TextFor(risk) : Color.FromArgb(70, 70, 80);
            row.Tag = tag;
            row.Checked = false;
            if (!checkable) row.ForeColor = Dim;
            lv.Items.Add(row);
            return row;
        }

        // ------------------------------------------------------------------ scan

        void InitialScan()
        {
            Cursor = Cursors.WaitCursor;
            lblSub.Text = S.Loading;
            SetStatus(S.StatusReading);
            Application.DoEvents();

            if (items.Count == 0)
            {
                items.AddRange(Catalog.Build());
                ArData.Apply(items);
            }

            if (!SysInfo.IsWindows10)
            {
                Cursor = Cursors.Default;
                MessageBox.Show(this,
                    S.F(S.NotWin10, SysInfo.Describe()),
                    S.MsgTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
                Close();
                return;
            }

            if (!SysInfo.IsAdmin)
            {
                Cursor = Cursors.Default;
                Msg(S.NotAdmin, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }

            // Being "administrator" in the token is not the same as being able to write.
            string probeError;
            if (!Engine.AdminProbe(out probeError))
            {
                Cursor = Cursors.Default;
                Msg("البرنامج فاتح بصلاحيات ناقصة:\r\n" + probeError +
                    "\r\n\r\nمن غير صلاحيات أدمن مش هينفع يشيل تطبيقات ولا يقفل خدمات.\r\n" +
                    "اقفل البرنامج وافتحه بـ Run as administrator.\r\n\r\nمفيش أي حاجة اتغيرت.",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }

            Engine.RefreshAppx();
            Engine.RefreshTasks();
            BuildCuratedRows();
            RefreshCuratedStates();

            ready = true;
            foreach (Cat c in new List<Cat>(loaded.Keys)) loaded[c] = false;
            foreach (Cat c in new List<Cat>(invLists.Keys)) invLists[c].Items.Clear();
            EnsureTabLoaded();

            lblSub.Text = SysInfo.Describe() + S.SubLine;
            Cursor = Cursors.Default;
            UpdateApplyButton();

            string apps = Engine.AppxReadOk ? Engine.AppxCount + " تطبيق" : "تعذّرت القراءة";
            string tasks = Engine.TaskReadOk ? Engine.TaskCount + " مهمة" : "تعذّرت القراءة";
            string head = "أدمن: " + (SysInfo.IsAdmin ? "أيوه" : "لأ") + "  ·  تطبيقات: " + apps + "  ·  مهام: " + tasks;

            if (!Engine.AppxReadOk || !Engine.TaskReadOk)
            {
                string err = Engine.AppxReadOk ? Engine.TaskError : Engine.AppxError;
                if (!string.IsNullOrEmpty(err) && err.Length > 90) err = err.Substring(0, 90) + "...";
                SetStatus(head + "  ·  " + err + "  ·  اضغط «" + S.BtnDiagnose + "»");
            }
            else if (Engine.AppxCount == 0)
            {
                SetStatus(head + "  ·  الجهاز ده مفيهوش تطبيقات حزمة أصلًا، فقايمة التطبيقات فاضية بحق.");
            }
            else
            {
                SetStatus(head + "  ·  " + S.StatusReady);
            }
        }

        void EnsureTabLoaded()
        {
            if (!ready) return;
            TabPage p = tabs.SelectedTab;
            if (p == null || p.Tag == null) return;
            Cat cat = (Cat)p.Tag;
            if (loaded.ContainsKey(cat) && loaded[cat]) return;
            LoadInventory(cat);
        }

        void LoadInventory(Cat cat)
        {
            Cursor = Cursors.WaitCursor;
            SetStatus(S.StatusReading2 + CatName(cat));
            Application.DoEvents();

            List<InvItem> data;
            if (cat == Cat.Program) data = Inventory.Programs();
            else if (cat == Cat.Appx) data = Inventory.Apps();
            else if (cat == Cat.Service) data = Inventory.Services();
            else if (cat == Cat.Task) data = Inventory.Tasks();
            else if (cat == Cat.Feature) data = Inventory.Features();
            else data = Inventory.Startup();

            invData[cat] = data;
            ListView lv = invLists[cat];
            lv.BeginUpdate();
            lv.Items.Clear();
            lv.Groups.Clear();

            ListViewGroup grpSys = new ListViewGroup("ويندوز ومايكروسوفت");
            ListViewGroup grpThird = new ListViewGroup("طرف تالت");
            lv.Groups.Add(grpSys);
            lv.Groups.Add(grpThird);

            suppressCheck = true;
            foreach (InvItem it in data)
            {
                bool locked = !it.Actionable;
                string state = StateAr(it.State);
                ListViewItem row = AddRow(lv, IconForInv(it), it.Name, it.Origin, it.Risk, locked,
                    state, WhyFor(it), it, !locked);
                row.Group = it.Origin == "Third-party" ? grpThird : grpSys;
            }
            suppressCheck = false;
            lv.EndUpdate();

            if (cat == Cat.Appx && data.Count == 0)
            {
                InvItem info = new InvItem();
                info.Cat = Cat.Appx;
                info.Key = "none";
                info.Name = Engine.AppxReadOk
                    ? "الجهاز ده مفيهوش تطبيقات حزمة"
                    : "تعذّرت قراءة قائمة التطبيقات";
                info.Detail = Engine.AppxReadOk ? "" : Engine.AppxError;
                info.State = Engine.AppxReadOk ? "0" : "خطأ";
                info.Risk = Risk.Low;
                info.Actionable = false;
                info.Why = Engine.AppxReadOk
                    ? "النسخة اللي على الجهاز اتشالت منها تطبيقات ويندوز وقت البناء."
                    : "شغّل «" + S.BtnDiagnose + "» وابعتلي النتيجة.";
                ListViewItem row = AddRow(lv, IconForInv(info), info.Name, "ويندوز", Risk.Low, true,
                    info.State, info.Why, info, false);
                row.Group = grpSys;
            }

            loaded[cat] = true;
            Cursor = Cursors.Default;
            SetStatus(S.F(S.StatusCountItems, data.Count, CatName(cat)));
            UpdateApplyButton();
        }

        static string WhyFor(InvItem it)
        {
            if (!it.Actionable)
            {
                if (it.Cat == Cat.Service) return S.WhyLockedService;
                if (it.Cat == Cat.Task) return S.WhyLockedTask;
                if (it.Cat == Cat.Appx) return S.WhyLockedApp;
                if (it.Cat == Cat.Feature) return S.WhyLockedFeature;
                if (it.Cat == Cat.Program) return S.WhyLockedProgram;
                return S.WhyLockedOther;
            }
            switch (it.Cat)
            {
                case Cat.Service:
                    return it.Risk == Risk.Low ? S.WhyNothingNeeds : S.WhyServiceCareful;
                case Cat.Task:
                    return it.Risk == Risk.Low ? S.WhyTelemetry : S.WhyTaskCareful;
                case Cat.Feature:
                    return S.WhyFeature;
                case Cat.Appx:
                    return it.Risk == Risk.Low ? S.WhyJunkApp : S.WhyAppOneWay;
                case Cat.Program:
                    return S.WhyProgram;
                case Cat.Startup:
                    return S.WhyStartup;
            }
            return "";
        }

        static string StateAr(string state)
        {
            if (state == null) return "";
            switch (state.ToLowerInvariant())
            {
                case "installed": return S.StateInstalled;
                case "disabled": return S.StateDisabled;
                case "enabled": return S.StateEnabled;
                case "automatic": return S.StateAuto;
                case "manual": return S.StateManual;
                case "boot": return S.StateBoot;
                case "no uninstaller": return S.StateNoUninstaller;
                case "starts with windows": return S.StateStarts;
                case "optional windows feature": return S.StateOptionalFeature;
                case "ready": return S.StateEnabled;
                case "running": return S.StateEnabled;
                case "queued": return S.StateEnabled;
                case "unknown": return "";
            }
            return state;
        }

        static string CatName(Cat c)
        {
            switch (c)
            {
                case Cat.Program: return S.TabPrograms;
                case Cat.Appx: return S.TabApps;
                case Cat.Service: return S.TabServices;
                case Cat.Task: return S.TabTasks;
                case Cat.Feature: return S.TabFeatures;
                case Cat.Startup: return S.TabStartup;
            }
            return "";
        }

        DialogResult Msg(string text, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            try
            {
                return MessageBox.Show(this, text, S.MsgTitle, buttons, icon,
                    MessageBoxDefaultButton.Button1,
                    MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            }
            catch
            {
                return MessageBox.Show(this, text, S.MsgTitle, buttons, icon);
            }
        }

        void BuildCuratedRows()
        {
            lvCurated.BeginUpdate();
            lvCurated.Items.Clear();
            lvCurated.Groups.Clear();

            List<string> order = new List<string> { G.Privacy, G.Ads, G.Search, G.Svc, G.Apps, G.Perf, G.Clean };
            Dictionary<string, ListViewGroup> groups = new Dictionary<string, ListViewGroup>();
            foreach (string g in order)
            {
                ListViewGroup grp = new ListViewGroup(GroupAr(g));
                lvCurated.Groups.Add(grp);
                groups[g] = grp;
            }

            suppressCheck = true;
            bool appsHere = Engine.AppxReadOk && Engine.AppxCount > 0;
            foreach (Tweak t in items)
            {
                if (t.Kind == Kind.Info) continue;
                if (t.Kind == Kind.Appx && !appsHere) continue;   // one line instead of thirty

                string origin = t.Group == G.Apps ? "Microsoft" : "Windows";
                ListViewItem row = AddRow(lvCurated, LetterIcon(t.Title, origin), t.Title, origin,
                    t.Risk, false, "", WhyForTweak(t), t, true);
                if (groups.ContainsKey(t.Group)) row.Group = groups[t.Group];
            }

            if (!appsHere && groups.ContainsKey(G.Apps))
            {
                string why = Engine.AppxReadOk
                    ? "النسخة اللي على الجهاز مفيهاش تطبيقات ويندوز المدمجة أصلًا."
                    : "البرنامج مش قادر يقرا قائمة التطبيقات: " + Engine.AppxError;
                ListViewItem info = AddRow(lvCurated, LetterIcon("تطبيقات", "Windows"),
                    Engine.AppxReadOk ? "الجهاز ده مفيهوش تطبيقات حزمة" : "تعذّرت قراءة قائمة التطبيقات",
                    "ويندوز", Risk.Low, true, Engine.AppxReadOk ? "0" : "خطأ", why, null, false);
                info.Group = groups[G.Apps];
            }
            suppressCheck = false;
            lvCurated.EndUpdate();

            lvKept.BeginUpdate();
            lvKept.Items.Clear();
            foreach (Tweak t in items)
            {
                if (t.Kind != Kind.Info) continue;
                ListViewItem row = new ListViewItem(t.Title, IconFor("kept", Glyphs.Circle("K", Color.FromArgb(70, 90, 110))));
                row.SubItems.Add(t.What);
                row.Tag = t;
                lvKept.Items.Add(row);
            }
            lvKept.EndUpdate();
        }

        static string GroupAr(string g)
        {
            if (g == G.Privacy) return "الخصوصية والتليمتري";
            if (g == G.Ads) return "الإعلانات والاقتراحات";
            if (g == G.Search) return "البحث وStart وشريط المهام";
            if (g == G.Svc) return "خدمات في الخلفية";
            if (g == G.Apps) return "تطبيقات ويندوز المدمجة";
            if (g == G.Perf) return "الجهاز ده: ٤ جيجا رام وهارد ديسك";
            if (g == G.Clean) return "تنظيف مرة واحدة";
            return g;
        }

        static string WhyForTweak(Tweak t)
        {
            if (t.Kind == Kind.Appx) return t.DefaultOn ? S.WhyJunkApp : S.WhyAppOneWay;
            if (t.Kind == Kind.Internal) return "تنظيف مرة واحدة";
            if (t.Kind == Kind.Cmd) return "اتجاه واحد، إعداد ويندوز";
            if (t.Risk == Risk.Medium) return S.WhyServiceCareful;
            return S.WhyStartup;
        }

        void RefreshCuratedStates()
        {
            suppressCheck = true;
            foreach (ListViewItem row in lvCurated.Items)
            {
                Tweak t = row.Tag as Tweak;
                if (t == null) continue;

                Engine.CheckAvailability(t);
                t.Applied = t.Available && Engine.Detect(t);
                if (!t.Applied && t.Available && t.Kind != Kind.Internal && t.Kind != Kind.Cmd) Engine.RememberOriginal(t);

                row.Checked = t.Applied;
                if (!t.Available)
                {
                    row.SubItems[3].Text = S.StateNotHere;
                    row.SubItems[4].Text = t.NotAvailable;
                    row.SubItems[0].ForeColor = Dim;
                }
                else if (t.Kind == Kind.Internal || t.Kind == Kind.Cmd)
                {
                    row.SubItems[3].Text = S.StateOneShot;
                }
                else if (t.Applied)
                {
                    row.SubItems[3].Text = S.StateApplied;
                }
                else
                {
                    row.SubItems[3].Text = S.StateNotApplied;
                }
            }
            suppressCheck = false;
            Engine.SaveBaseline();
            RefreshSnapshots();
            UpdateApplyButton();
        }

        void RefreshSnapshots()
        {
            cboSnapshots.Items.Clear();
            List<string> snaps = Engine.ListSnapshots();
            foreach (string s in snaps) cboSnapshots.Items.Add(Path.GetFileName(s));
            if (cboSnapshots.Items.Count > 0) cboSnapshots.SelectedIndex = 0;
        }

        void ShowDetails()
        {
            Tweak t = null;
            if (lvCurated.SelectedItems.Count > 0) t = lvCurated.SelectedItems[0].Tag as Tweak;
            if (t == null)
            {
                lblDTitle.Text = S.DetailsEmpty;
                lblDRisk.Text = "";
                txtWhat.Text = "";
                txtEffect.Text = "";
                txtUndo.Text = "";
                return;
            }

            lblDTitle.Text = t.Title;

            string risk = t.Risk == Risk.Medium ? "برتقالي: بيترجع، ممكن يأثر على ميزة"
                : "أخضر: آمن، بيرجع بضغطة";
            if (!t.Available) risk = S.StateNotHere + " - " + t.NotAvailable;
            else if (t.Applied) risk += "   ·   " + S.StateApplied;
            if (!string.IsNullOrEmpty(t.Note)) risk += "   ·   " + t.Note;

            lblDRisk.Text = risk;
            lblDRisk.ForeColor = TextFor(t.Risk);

            txtWhat.Text = t.What;
            txtEffect.Text = t.Effect;
            txtUndo.Text = t.Undoable
                ? t.UndoNote + "\r\n\r\n" + S.UndoHint
                : S.OneWayPrefix + t.UndoNote;
        }

        // ------------------------------------------------------------------ checks

        void CuratedCheck(object sender, ItemCheckEventArgs e)
        {
            if (suppressCheck) return;
            Tweak t = lvCurated.Items[e.Index].Tag as Tweak;
            if (t == null) return;

            if (!t.Available)
            {
                e.NewValue = CheckState.Unchecked;
                SetStatus(t.Title + S.StatusNotHere);
                return;
            }
            BeginInvoke((MethodInvoker)delegate { UpdateApplyButton(); });
        }

        void InventoryCheck(object sender, ItemCheckEventArgs e)
        {
            if (suppressCheck) return;
            ListView lv = sender as ListView;
            if (lv == null) return;
            InvItem it = lv.Items[e.Index].Tag as InvItem;
            if (it == null) return;

            if (!it.Actionable)
            {
                e.NewValue = CheckState.Unchecked;
                SetStatus(it.Name + S.StatusLockedNote + WhyFor(it));
                return;
            }
            BeginInvoke((MethodInvoker)delegate { UpdateApplyButton(); });
        }

        void UpdateApplyButton()
        {
            int n = PendingCount();
            btnApply.Text = n == 0 ? S.BtnApply : S.F(S.BtnApplyN, n);
        }

        int PendingCount()
        {
            int n = 0;
            foreach (ListViewItem row in lvCurated.Items)
            {
                Tweak t = row.Tag as Tweak;
                if (t == null || !t.Available) continue;
                if (row.Checked != t.Applied) n++;
            }
            foreach (KeyValuePair<Cat, ListView> kv in invLists)
            {
                foreach (ListViewItem row in kv.Value.Items)
                {
                    InvItem it = row.Tag as InvItem;
                    if (it == null || !it.Actionable) continue;
                    if (row.Checked && !Inventory.AlreadyOff(it)) n++;
                }
            }
            return n;
        }

        void SelectDefaults()
        {
            suppressCheck = true;
            foreach (ListViewItem row in lvCurated.Items)
            {
                Tweak t = row.Tag as Tweak;
                if (t == null || !t.Available) continue;
                if (t.Kind == Kind.Internal || t.Kind == Kind.Cmd) continue;
                row.Checked = t.DefaultOn || t.Applied;
            }
            suppressCheck = false;
            UpdateApplyButton();
            SetStatus(S.StatusRecommended);
        }

        void ClearTicks()
        {
            suppressCheck = true;
            foreach (ListViewItem row in lvCurated.Items) row.Checked = false;
            foreach (KeyValuePair<Cat, ListView> kv in invLists)
                foreach (ListViewItem row in kv.Value.Items) row.Checked = false;
            suppressCheck = false;
            UpdateApplyButton();
            SetStatus(S.StatusCleared);
        }

        // ------------------------------------------------------------------ apply / undo

        void ApplyChanges()
        {
            List<Tweak> toApply = new List<Tweak>();
            List<Tweak> toRevert = new List<Tweak>();
            List<Tweak> stuck = new List<Tweak>();
            List<InvItem> inv = new List<InvItem>();

            foreach (ListViewItem row in lvCurated.Items)
            {
                Tweak t = row.Tag as Tweak;
                if (t == null || !t.Available) continue;
                if (t.Kind == Kind.Internal || t.Kind == Kind.Cmd)
                {
                    if (row.Checked) toApply.Add(t);
                    continue;
                }
                if (row.Checked && !t.Applied) toApply.Add(t);
                else if (!row.Checked && t.Applied)
                {
                    if (t.Undoable) toRevert.Add(t);
                    else stuck.Add(t);
                }
            }

            foreach (KeyValuePair<Cat, ListView> kv in invLists)
                foreach (ListViewItem row in kv.Value.Items)
                {
                    InvItem it = row.Tag as InvItem;
                    if (it == null || !it.Actionable) continue;
                    if (row.Checked && !Inventory.AlreadyOff(it)) inv.Add(it);
                }

            if (toApply.Count == 0 && toRevert.Count == 0 && inv.Count == 0)
            {
                if (stuck.Count > 0)
                    Msg(S.F(S.OneWayStuck, Bullets(null, stuck), stuck[0].UndoNote),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    Msg(S.NothingTicked, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            StringBuilder msg = new StringBuilder();
            msg.AppendLine(S.F(S.ConfirmHead, toApply.Count + toRevert.Count + inv.Count, SysInfo.Describe()));
            if (toApply.Count > 0) msg.AppendLine(S.F(S.ConfirmApply, toApply.Count, Bullets(toApply, null)));
            if (inv.Count > 0) msg.AppendLine(S.F(S.ConfirmInv, inv.Count, BulletsInv(inv)));
            if (toRevert.Count > 0) msg.AppendLine(S.F(S.ConfirmRevert, toRevert.Count, Bullets(toRevert, null)));
            if (stuck.Count > 0) msg.AppendLine(S.F(S.ConfirmStuck, stuck.Count, Bullets(null, stuck)));

            int programs = 0, apps = 0;
            foreach (InvItem it in inv)
            {
                if (it.Cat == Cat.Program) programs++;
                if (it.Cat == Cat.Appx) apps++;
            }
            if (apps > 0)
                msg.AppendLine("\nشيل " + apps + " تطبيق بياخد وقت على هارد ديسك. الشاشة هتفضل شغالة وبتوريك كل خطوة.");
            if (programs > 0)
                msg.AppendLine("\n" + programs + " برنامج هيفتح برنامج الإزالة بتاعه، ولازم تكمله بنفسك. لو كتير، اعملهم واحدة واحدة.");

            msg.AppendLine(S.ConfirmTail);

            if (Msg(msg.ToString(), MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return;

            SetBusy(true);
            Cursor = Cursors.WaitCursor;

            string dir = Engine.NewSnapshotFolder();
            List<Entry> before = new List<Entry>();
            foreach (Tweak t in toApply)
            {
                try { before.AddRange(Engine.Capture(t)); }
                catch { }
            }
            foreach (InvItem it in inv)
            {
                try { before.AddRange(Inventory.Capture(it)); }
                catch { }
            }

            Cursor = Cursors.Default;
            List<ResultRow> results;
            using (ApplyForm f = new ApplyForm(toApply, toRevert, inv, dir, before))
            {
                f.ShowDialog(this);
                results = f.Results;
            }

            Engine.RefreshAppx();
            Engine.RefreshTasks();
            RefreshCuratedStates();
            foreach (Cat c in new List<Cat>(loaded.Keys))
                if (loaded[c]) { loaded[c] = false; LoadInventory(c); }

            SetBusy(false);
            Cursor = Cursors.Default;

            int ok = 0, fail = 0;
            foreach (ResultRow r in results)
            {
                if (r.Item == "نقطة الاستعادة") continue;
                if (r.Ok) ok++; else fail++;
            }

            SetStatus(S.F(S.DoneHead, ok, fail > 0 ? S.F(S.DoneFail, fail) : ""));
            using (ResultsForm f = new ResultsForm("نتيجة التطبيق  ·  " + ok + " تم، " + fail + " فشل", results))
                f.ShowDialog(this);
        }

        void UndoLast()
        {
            string chosen = cboSnapshots.SelectedItem as string;
            string dir = null;
            List<string> snaps = Engine.ListSnapshots();
            foreach (string s in snaps)
                if (Path.GetFileName(s) == chosen) dir = s;
            if (dir == null && snaps.Count > 0) dir = snaps[0];

            if (dir == null)
            {
                Msg(S.NoSnapshot, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (Msg(S.F(S.UndoConfirm, Path.GetFileName(dir)),
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return;

            SetBusy(true);
            Cursor = Cursors.WaitCursor;
            int failed;
            int done = Engine.RestoreSnapshot(dir, out failed);
            Engine.RefreshAppx();
            Engine.RefreshTasks();
            RefreshCuratedStates();
            foreach (Cat c in new List<Cat>(loaded.Keys))
                if (loaded[c]) { loaded[c] = false; LoadInventory(c); }
            SetBusy(false);
            Cursor = Cursors.Default;

            Msg(S.F(S.UndoDone, done, failed > 0 ? S.F(S.UndoFailPart, failed) : ""),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void MakeRestorePoint()
        {
            string blocked = Engine.RestoreBlockedReason();
            if (blocked.Length > 0)
            {
                Msg("مش هينفع أعمل نقطة استعادة:\r\n" + blocked +
                    "\r\n\r\nالسنابشوت المحفوظ شغال عادي، والرجوع بيه بيشتغل.",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SetBusy(true);
            Cursor = Cursors.WaitCursor;
            SetStatus(S.StatusRestorePoint);
            Application.DoEvents();
            string r = null;
            System.Threading.Thread th = new System.Threading.Thread(delegate () { r = Engine.CreateRestorePoint(); });
            th.IsBackground = true;
            th.Start();
            DateTime until = DateTime.Now.AddSeconds(150);
            while (th.IsAlive && DateTime.Now < until)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(80);
            }
            if (r == null) r = "skipped: بياخد وقت طويل";
            Cursor = Cursors.Default;
            SetBusy(false);
            SetStatus(S.StatusRPResult + r);
            Msg(r.Equals("ok", StringComparison.OrdinalIgnoreCase)
                    ? S.RPOnlyOk
                    : S.F(S.RPOnlyFail, S.RestoreSkip(r)),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        static ResultRow ToRow(string item, OpResult r)
        {
            ResultRow row = new ResultRow();
            row.Item = item;
            row.Ok = r.Ok;
            row.Verified = r.Verified;
            row.Message = r.Message;
            row.Raw = r.Raw;
            return row;
        }

        void OpenFolder()
        {
            try
            {
                Directory.CreateDirectory(Engine.BaseDir);
                Process.Start("explorer.exe", "\"" + Engine.BaseDir + "\"");
            }
            catch { }
        }

        void ToggleRow(object sender, EventArgs e)
        {
            ListView lv = sender as ListView;
            if (lv == null || lv.SelectedItems.Count == 0) return;
            ListViewItem row = lv.SelectedItems[0];

            Tweak t = row.Tag as Tweak;
            if (t != null)
            {
                if (!t.Available) { SetStatus(t.Title + S.StatusNotHere); return; }
                row.Checked = !row.Checked;
                UpdateApplyButton();
                return;
            }

            InvItem it = row.Tag as InvItem;
            if (it != null)
            {
                if (!it.Actionable) { SetStatus(it.Name + S.StatusLockedNote + WhyFor(it)); return; }
                row.Checked = !row.Checked;
                UpdateApplyButton();
            }
        }

        void RunDiagnostics()
        {
            SetBusy(true);
            Cursor = Cursors.WaitCursor;
            SetStatus("بيختبر الجهاز...");
            Application.DoEvents();

            List<Diagnostics.Row> rows = null;
            System.Threading.Thread th = new System.Threading.Thread(delegate () { rows = Diagnostics.Run(); });
            th.IsBackground = true;
            th.Start();
            while (th.IsAlive)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(80);
            }

            Cursor = Cursors.Default;
            SetBusy(false);
            SetStatus("خلص التشخيص.");

            if (rows == null)
            {
                rows = new List<Diagnostics.Row>();
                Diagnostics.Row bad = new Diagnostics.Row();
                bad.Check = "التشخيص نفسه";
                bad.Ok = false;
                bad.Detail = "الاختبار وقع قبل ما يخلص. جرّب تاني، ولو اتكرر ابعتلي التقرير.";
                rows.Add(bad);
            }

            List<ResultRow> list = new List<ResultRow>();
            foreach (Diagnostics.Row r in rows)
            {
                ResultRow row = new ResultRow();
                row.Item = r.Check;
                row.Ok = r.Ok;
                row.Message = r.Detail;
                list.Add(row);
            }

            try
            {
                Directory.CreateDirectory(Engine.BaseDir);
                File.WriteAllText(
                    Path.Combine(Engine.BaseDir, "diagnose-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt"),
                    Diagnostics.Report(rows), new UTF8Encoding(true));
            }
            catch { }

            using (ResultsForm f = new ResultsForm("تشخيص الجهاز", list))
                f.ShowDialog(this);
        }

        void SetBusy(bool busy)
        {
            btnApply.Enabled = !busy;
            btnUndo.Enabled = !busy;
            btnRestore.Enabled = !busy;
            btnRec.Enabled = !busy;
            btnNone.Enabled = !busy;
            btnRescan.Enabled = !busy;
            tabs.Enabled = !busy;
        }

        void SetStatus(string s)
        {
            lblStatus.Text = s;
            lblStatus.Refresh();
        }

        static string Bullets(List<Tweak> list, List<Tweak> extra)
        {
            StringBuilder b = new StringBuilder();
            int n = 0;
            if (list != null)
                foreach (Tweak t in list)
                {
                    if (n++ >= 20) { b.AppendLine(S.F(S.More, list.Count - 20)); break; }
                    b.AppendLine("   - " + t.Title);
                }
            if (extra != null)
                foreach (Tweak t in extra)
                {
                    if (n++ >= 20) { b.AppendLine(S.F(S.More, extra.Count - 20)); break; }
                    b.AppendLine("   - " + t.Title);
                }
            return b.ToString();
        }

        static string BulletsInv(List<InvItem> list)
        {
            StringBuilder b = new StringBuilder();
            int n = 0;
            foreach (InvItem it in list)
            {
                if (n++ >= 20) { b.AppendLine(S.F(S.More, list.Count - 20)); break; }
                b.AppendLine("   - " + it.Name);
            }
            return b.ToString();
        }
    }
}
