using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace MathMan
{
    /// <summary>
    /// رسائل ولي الأمر على واتساب برابط wa.me جاهز بالرسالة.
    /// مفيش إرسال تلقائي — البرنامج بيفتح واتساب والرسالة مكتوبة، وانت بتضغط إرسال.
    /// </summary>
    public class FrmParentMessages : Form
    {
        private const int ModeMoney = 0;
        private const int ModeAbsent = 1;
        private const int ModePresent = 2;
        private const int ModeBehavior = 3;
        private const int ModeGrades = 4;

        private ComboBox cmbMode, cmbMonth, cmbYear, cmbExam;
        private Label lblMonth, lblYear, lblExam;
        private TextBox txtTemplate, txtSearch;
        private DataGridView grid;
        private Label lblCount;

        private readonly List<Row> rows = new List<Row>();
        private readonly List<SubsDb.ExamInfo> exams = new List<SubsDb.ExamInfo>();

        private sealed class Row
        {
            public int StudentID;
            public string StudentName = "";
            public string Phone = "";
            public string Details = "";
            public decimal Amount;
            public decimal Degree;
            public decimal MaxDegree;
            public string ExamName = "";
            public bool Sent;
        }

        public FrmParentMessages()
        {
            UiTheme.Apply(this, "رسائل ولي الأمر");
            MinimumSize = new Size(980, 620);
            WindowState = FormWindowState.Maximized;
            BuildUi();
            LoadExams();
            ApplyDefaultTemplate();
            Reload();
        }

        private int Mode { get { return cmbMode.SelectedIndex; } }

        private void BuildUi()
        {
            SuspendLayout();

            grid = UiTheme.Grid();
            grid.Columns.Add(MakeColumn("الطالب", "StudentName", 28));
            grid.Columns.Add(MakeColumn("رقم ولي الأمر", "Phone", 16));
            grid.Columns.Add(MakeColumn("التفاصيل", "Details", 28));
            grid.Columns.Add(MakeColumn("الحالة", "Status", 12));

            grid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0) OpenWhatsApp(e.RowIndex);
            };

            Controls.Add(grid);
            Controls.Add(BuildTemplateBar());
            Controls.Add(BuildBottomBar());
            Controls.Add(BuildToolbar());
            Controls.Add(UiTheme.Header("رسائل ولي الأمر",
                "اختار نوع الرسالة، عدّل النص لو عايز، وبعدها افتح واتساب لكل ولي أمر"));

            ResumeLayout(true);
        }

        private static DataGridViewTextBoxColumn MakeColumn(string header, string name, int weight)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.HeaderText = header;
            column.Name = name;
            column.FillWeight = weight;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            column.ReadOnly = true;
            column.DefaultCellStyle.Alignment = name == "StudentName"
                ? DataGridViewContentAlignment.MiddleRight
                : DataGridViewContentAlignment.MiddleCenter;
            return column;
        }

        private Control BuildToolbar()
        {
            FlowLayoutPanel bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = Color.White,
                Padding = new Padding(16, 11, 16, 8),
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };

            cmbMode = new ComboBox { Width = 170, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 0, 10, 0) };
            cmbMode.Items.AddRange(new object[]
            {
                "فلوس الاشتراك",
                "غياب اليوم",
                "حضور اليوم",
                "سلوك",
                "درجات امتحان"
            });
            cmbMode.SelectedIndex = ModeMoney;
            cmbMode.SelectedIndexChanged += delegate
            {
                UpdateFilterVisibility();
                ApplyDefaultTemplate();
                Reload();
            };

            lblMonth = UiTheme.Text("الشهر", 9.5F, FontStyle.Regular, UiTheme.Muted);
            cmbMonth = new ComboBox { Width = 100, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 0, 8, 0) };
            for (int i = 1; i <= 12; i++) cmbMonth.Items.Add(SubsDb.MonthLabel(i));
            cmbMonth.SelectedIndex = DateTime.Today.Month - 1;
            cmbMonth.SelectedIndexChanged += delegate { Reload(); };

            lblYear = UiTheme.Text("السنة", 9.5F, FontStyle.Regular, UiTheme.Muted);
            cmbYear = new ComboBox { Width = 84, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 0, 10, 0) };
            int year = DateTime.Today.Year;
            for (int y = year - 1; y <= year + 1; y++) cmbYear.Items.Add(y.ToString());
            cmbYear.SelectedIndex = 1;
            cmbYear.SelectedIndexChanged += delegate { Reload(); };

            lblExam = UiTheme.Text("الامتحان", 9.5F, FontStyle.Regular, UiTheme.Muted);
            cmbExam = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 0, 10, 0) };
            cmbExam.SelectedIndexChanged += delegate { Reload(); };

            txtSearch = new TextBox { Width = 180, Margin = new Padding(0, 0, 8, 0) };
            txtSearch.TextChanged += delegate { Reload(); };

            Button refresh = UiTheme.Button("تحديث", false);
            refresh.Click += delegate { LoadExams(); Reload(); };

            bar.Controls.Add(cmbMode);
            bar.Controls.Add(cmbMonth);
            bar.Controls.Add(lblMonth);
            bar.Controls.Add(cmbYear);
            bar.Controls.Add(lblYear);
            bar.Controls.Add(cmbExam);
            bar.Controls.Add(lblExam);
            bar.Controls.Add(txtSearch);
            bar.Controls.Add(UiTheme.Text("بحث", 9.5F, FontStyle.Regular, UiTheme.Muted));
            bar.Controls.Add(refresh);
            return bar;
        }

        private void UpdateFilterVisibility()
        {
            bool money = Mode == ModeMoney;
            lblMonth.Visible = money;
            cmbMonth.Visible = money;
            lblYear.Visible = money;
            cmbYear.Visible = money;

            bool grades = Mode == ModeGrades;
            lblExam.Visible = grades;
            cmbExam.Visible = grades;
        }

        private Control BuildTemplateBar()
        {
            Panel panel = new Panel { Dock = DockStyle.Top, Height = 126, BackColor = Color.White, Padding = new Padding(16, 6, 16, 10) };

            Label caption = new Label
            {
                Dock = DockStyle.Top,
                Height = 26,
                Text = "نص الرسالة — {الاسم} {المبلغ} {الشهر} {التاريخ} {الدرجة} {من} {الامتحان} بيتغيروا لوحدهم",
                Font = new Font("Segoe UI", 9F),
                ForeColor = UiTheme.Muted,
                TextAlign = ContentAlignment.MiddleLeft
            };

            txtTemplate = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Segoe UI", 11F),
                RightToLeft = RightToLeft.Yes,
                BorderStyle = BorderStyle.FixedSingle
            };

            panel.Controls.Add(txtTemplate);
            panel.Controls.Add(caption);
            return panel;
        }

        private Control BuildBottomBar()
        {
            Panel panel = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Color.White, Padding = new Padding(16, 10, 16, 10) };
            FlowLayoutPanel flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };

            Button openOne = UiTheme.Button("افتح واتساب للسطر", true);
            openOne.Click += delegate { OpenSelected(); };

            Button copy = UiTheme.Button("انسخ الرسالة", false);
            copy.Click += delegate { CopySelected(); };

            lblCount = UiTheme.Text("", 10F, FontStyle.Bold, UiTheme.Navy);

            flow.Controls.Add(openOne);
            flow.Controls.Add(copy);
            flow.Controls.Add(lblCount);
            panel.Controls.Add(flow);
            return panel;
        }

        private void ApplyDefaultTemplate()
        {
            if (txtTemplate == null || cmbMode == null) return;

            switch (Mode)
            {
                case ModeAbsent:
                    txtTemplate.Text = "حضرتك، {الاسم} لم يحضر حصة اليوم {التاريخ}. برجاء المتابعة، وشكراً.";
                    break;
                case ModePresent:
                    txtTemplate.Text = "حضرتك، {الاسم} حضر حصة اليوم {التاريخ}. شكراً لمتابعتكم.";
                    break;
                case ModeBehavior:
                    txtTemplate.Text = "حضرتك، بخصوص {الاسم}: ";
                    break;
                case ModeGrades:
                    txtTemplate.Text = "حضرتك، درجة {الاسم} في امتحان {الامتحان} هي {الدرجة} من {من}. شكراً لمتابعتكم.";
                    break;
                default:
                    txtTemplate.Text = "حضرتك، متبقي على اشتراك {الاسم} لشهر {الشهر} مبلغ {المبلغ} جنيه. شكراً لمتابعتكم.";
                    break;
            }
        }

        private void LoadExams()
        {
            if (cmbExam == null) return;

            try
            {
                exams.Clear();
                exams.AddRange(SubsDb.GetExams());

                cmbExam.Items.Clear();
                foreach (SubsDb.ExamInfo exam in exams)
                {
                    cmbExam.Items.Add(exam.ExamName + " - " + exam.ExamDate.ToString("dd/MM/yyyy"));
                }
                if (cmbExam.Items.Count > 0) cmbExam.SelectedIndex = 0;
            }
            catch
            {
            }
        }

        private int SelectedMonth { get { return cmbMonth.SelectedIndex + 1; } }

        private int SelectedYear
        {
            get
            {
                int year;
                return int.TryParse(Convert.ToString(cmbYear.SelectedItem), out year) ? year : DateTime.Today.Year;
            }
        }

        private SubsDb.ExamInfo SelectedExam
        {
            get
            {
                int index = cmbExam.SelectedIndex;
                return (index >= 0 && index < exams.Count) ? exams[index] : null;
            }
        }

        private void Reload()
        {
            if (grid == null || txtTemplate == null || cmbMonth == null || cmbYear == null) return;

            try
            {
                Cursor = Cursors.WaitCursor;

                rows.Clear();
                string search = txtSearch == null ? "" : txtSearch.Text.Trim();

                switch (Mode)
                {
                    case ModeAbsent: LoadAttendance(search, false); break;
                    case ModePresent: LoadAttendance(search, true); break;
                    case ModeGrades: LoadGrades(search); break;
                    case ModeBehavior: LoadAll(search); break;
                    default: LoadDebtors(search); break;
                }

                grid.Rows.Clear();
                foreach (Row row in rows)
                {
                    int index = grid.Rows.Add(row.StudentName, row.Phone.Length == 0 ? "بدون رقم" : row.Phone,
                        row.Details, row.Sent ? "تم" : "لم يُرسل");

                    grid.Rows[index].Tag = row;

                    if (row.Phone.Length == 0)
                        grid.Rows[index].DefaultCellStyle.ForeColor = UiTheme.Muted;
                    else if (row.Sent)
                        grid.Rows[index].DefaultCellStyle.ForeColor = UiTheme.Ok;
                }

                lblCount.Text = "عدد الرسائل: " + rows.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show("مش قادر أجيب البيانات: " + ex.Message, "خطأ",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private Dictionary<int, SubsDb.StudentContact> LoadContacts()
        {
            Dictionary<int, SubsDb.StudentContact> map = new Dictionary<int, SubsDb.StudentContact>();
            foreach (SubsDb.StudentContact contact in SubsDb.GetStudentContacts())
                map[contact.StudentID] = contact;
            return map;
        }

        private static string BestPhone(SubsDb.StudentContact contact)
        {
            if (contact == null) return "";
            if (!string.IsNullOrWhiteSpace(contact.ParentPhone)) return NormalizePhone(contact.ParentPhone);
            return NormalizePhone(contact.Phone);
        }

        private void LoadDebtors(string search)
        {
            Dictionary<int, SubsDb.StudentContact> contacts = LoadContacts();
            List<SubscriptionRow> debts = SubsDb.Query(SelectedYear, SelectedMonth, 0, null, true);

            foreach (SubscriptionRow debt in debts)
            {
                SubsDb.StudentContact contact;
                contacts.TryGetValue(debt.StudentID, out contact);

                Row row = new Row();
                row.StudentID = debt.StudentID;
                row.StudentName = debt.StudentName;
                row.Phone = BestPhone(contact);
                row.Amount = debt.Remaining;
                row.Details = "متبقي " + debt.Remaining.ToString("N2") + " ج";

                if (search.Length > 0 && row.StudentName.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                rows.Add(row);
            }
        }

        private void LoadAttendance(string search, bool present)
        {
            Dictionary<int, SubsDb.StudentContact> contacts = LoadContacts();
            HashSet<int> today = new HashSet<int>(SubsDb.GetPresentStudentIds(DateTime.Today));

            foreach (SubsDb.StudentContact contact in contacts.Values)
            {
                bool isPresent = today.Contains(contact.StudentID);
                if (present != isPresent) continue;
                if (search.Length > 0 && contact.StudentName.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;

                Row row = new Row();
                row.StudentID = contact.StudentID;
                row.StudentName = contact.StudentName;
                row.Phone = BestPhone(contact);
                row.Details = present ? "حاضر اليوم" : "غائب اليوم";
                rows.Add(row);
            }

            rows.Sort(delegate(Row a, Row b) { return string.Compare(a.StudentName, b.StudentName, StringComparison.Ordinal); });
        }

        private void LoadGrades(string search)
        {
            SubsDb.ExamInfo exam = SelectedExam;
            if (exam == null)
            {
                MessageBox.Show("مفيش امتحانات مسجلة. ضيف امتحان من شاشة الامتحانات الأول.", "تنبيه",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Dictionary<int, SubsDb.StudentContact> contacts = LoadContacts();
            Dictionary<int, decimal> degrees = SubsDb.GetExamDegrees(exam.ExamID);

            foreach (KeyValuePair<int, decimal> pair in degrees)
            {
                SubsDb.StudentContact contact;
                contacts.TryGetValue(pair.Key, out contact);

                Row row = new Row();
                row.StudentID = pair.Key;
                row.StudentName = contact == null ? "(طالب محذوف)" : contact.StudentName;
                row.Phone = BestPhone(contact);
                row.Degree = pair.Value;
                row.MaxDegree = exam.MaxDegree;
                row.ExamName = exam.ExamName;
                row.Details = pair.Value.ToString("0.##") + " من " + exam.MaxDegree.ToString("0.##");

                if (search.Length > 0 && row.StudentName.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                rows.Add(row);
            }

            rows.Sort(delegate(Row a, Row b) { return string.Compare(a.StudentName, b.StudentName, StringComparison.Ordinal); });
        }

        private void LoadAll(string search)
        {
            foreach (SubsDb.StudentContact contact in SubsDb.GetStudentContacts())
            {
                if (search.Length > 0 && contact.StudentName.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;

                Row row = new Row();
                row.StudentID = contact.StudentID;
                row.StudentName = contact.StudentName;
                row.Phone = BestPhone(contact);
                rows.Add(row);
            }
        }

        private string BuildMessage(Row row)
        {
            string text = txtTemplate.Text;
            text = text.Replace("{الاسم}", row.StudentName);
            text = text.Replace("{المبلغ}", row.Amount.ToString("N2"));
            text = text.Replace("{الشهر}", SubsDb.MonthLabel(SelectedMonth) + " " + SelectedYear);
            text = text.Replace("{التاريخ}", DateTime.Today.ToString("dd/MM/yyyy"));
            text = text.Replace("{الدرجة}", row.Degree.ToString("0.##"));
            text = text.Replace("{من}", row.MaxDegree.ToString("0.##"));
            text = text.Replace("{الامتحان}", row.ExamName);
            return text;
        }

        private Row SelectedRow()
        {
            if (grid.SelectedRows.Count == 0) return null;
            return grid.SelectedRows[0].Tag as Row;
        }

        private void OpenSelected()
        {
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("اختار طالب من الجدول الأول.", "تنبيه");
                return;
            }

            OpenWhatsApp(grid.SelectedRows[0].Index);
        }

        private void OpenWhatsApp(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= grid.Rows.Count) return;

            Row row = grid.Rows[rowIndex].Tag as Row;
            if (row == null) return;

            if (row.Phone.Length == 0)
            {
                MessageBox.Show("مالكش رقم لولي أمر " + row.StudentName + ". ضيفه من شاشة الطلاب الأول.", "تنبيه");
                return;
            }

            try
            {
                string url = "https://wa.me/" + row.Phone + "?text=" + Uri.EscapeDataString(BuildMessage(row));
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

                row.Sent = true;
                grid.Rows[rowIndex].Cells["Status"].Value = "تم";
                grid.Rows[rowIndex].DefaultCellStyle.ForeColor = UiTheme.Ok;
            }
            catch (Exception ex)
            {
                MessageBox.Show("مش قادر أفتح واتساب: " + ex.Message, "خطأ",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CopySelected()
        {
            Row row = SelectedRow();
            if (row == null)
            {
                MessageBox.Show("اختار طالب من الجدول الأول.", "تنبيه");
                return;
            }

            try
            {
                Clipboard.SetText(BuildMessage(row));
                MessageBox.Show("الرسالة اتنسخت.", "تم", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("مش قادر أنسخ: " + ex.Message, "خطأ",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static string NormalizePhone(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";

            string digits = "";
            foreach (char c in raw)
                if (c >= '0' && c <= '9') digits += c;

            if (digits.Length == 0) return "";
            if (digits.StartsWith("00")) digits = digits.Substring(2);
            if (digits.StartsWith("20")) return digits;
            if (digits.StartsWith("0")) return "20" + digits.Substring(1);
            if (digits.Length == 10 && digits.StartsWith("1")) return "20" + digits;
            return digits;
        }
    }
}
