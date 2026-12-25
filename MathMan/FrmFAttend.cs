using MathMan.Classes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MathMan
{
    public partial class FrmFAttend : Form
    {
        private DataTable attendanceTable;

        public FrmFAttend()
        {
            InitializeComponent();

            // عنوان الفلتر (بالاسم أو الصف)
            label2.Text = "فلتــر بالإسم أو الصف :";

            // ربط الأحداث من الكود (من غير ما نعدل الـ Designer)
            this.Load += FrmFAttend_Load;
            textBox2.TextChanged += textBox2_TextChanged;
            txtDate.KeyDown += txtDate_KeyDown;

            SetupGridStyle();
            ApplyModernUi();
        }

        private void FrmFAttend_Load(object sender, EventArgs e)
        {
            // تحميل حضور النهاردة تلقائياً
            ShowDay(DateTime.Today);
        }

        private void txtDate_KeyDown(object sender, KeyEventArgs e)
        {
            // الـ txtDate Multiline فالـ Enter كان بيضيف سطر جديد
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnShowData.PerformClick();
            }
        }

        public static DataTable GetAttendanceByDate(DateTime selectedDate)
        {
            DataTable dt = new DataTable();

            using (OleDbConnection conn = new OleDbConnection(db.ConnectionString))
            {
                conn.Open();

                string query = @"
                    SELECT
                        a.ID,
                        s.StudentID,
                        s.StudentCode,
                        s.StudentName,
                        s.Grade,
                        a.AttendanceDate,
                        a.AttendanceTime,
                        a.llName,
                        a.DayName,
                        IIF(a.[Status] Is Null Or a.[Status] = '', 'حاضر', a.[Status]) AS [Status]
                    FROM
                        Attendance a
                        INNER JOIN Students s
                        ON a.StudentID = s.StudentID
                    WHERE
                        a.AttendanceDate >= ?
                        AND a.AttendanceDate < ?
                    ORDER BY
                        IIF(a.[Status] IS NULL, 0, IIF(a.[Status] = 'غائب', 1, 0)),
                        s.StudentName";

                using (OleDbCommand cmd = new OleDbCommand(query, conn))
                {
                    cmd.Parameters.Add("pDate1", OleDbType.Date).Value = selectedDate.Date;
                    cmd.Parameters.Add("pDate2", OleDbType.Date).Value = selectedDate.Date.AddDays(1);

                    using (OleDbDataAdapter da = new OleDbDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }

            return dt;
        }

        public static DataTable GetAttendanceByDate2()
        {
            DataTable dt = new DataTable();

            using (OleDbConnection conn =
                new OleDbConnection(db.ConnectionString))
            {
                conn.Open();

                string query = @"
                    SELECT
                        Attendance.ID,
                        Students.StudentID,
                        Students.StudentCode,
                        Students.StudentName,
                        Students.Grade,
                        Attendance.AttendanceDate,
                        Attendance.AttendanceTime,
                        Attendance.llName,
                        Attendance.DayName,
                        IIF(Attendance.[Status] Is Null Or Attendance.[Status] = '', 'حاضر', Attendance.[Status]) AS [Status]
                    FROM
                        Attendance
                        INNER JOIN Students
                        ON Attendance.StudentID = Students.StudentID
                    
                    ORDER BY
                        Attendance.ID DESC";

                using (OleDbCommand cmd = new OleDbCommand(query, conn))
                {


                    using (OleDbDataAdapter da = new OleDbDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }

            return dt;
        }
        public void LoadAttendance(DateTime selectedDate)
        {
            try
            {
                if (chkAll.Checked)
                {
                    attendanceTable = GetAttendanceByDate2();

                }
                else
                {
                    attendanceTable = GetAttendanceByDate(selectedDate);
                }
                dataGridView1.DataSource = null;
                dataGridView1.DataSource = attendanceTable.DefaultView;

                FormatAttendanceGrid();

                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في تحميل الحضور:\n" + ex.Message);
            }
        }

        private void SetupGridStyle()
        {
            var g = dataGridView1;

            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.GridColor = Color.FromArgb(220, 224, 230);
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.RightToLeft = RightToLeft.Yes;

            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 42;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(31, 78, 121);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font =
                new Font("Arial", 12F, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleCenter;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor =
                Color.FromArgb(31, 78, 121);
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;

            g.RowTemplate.Height = 34;
            g.DefaultCellStyle.Font = new Font("Arial", 12F, FontStyle.Regular);
            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.ForeColor = Color.FromArgb(33, 37, 41);
            g.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(0, 150, 100);
            g.DefaultCellStyle.SelectionForeColor = Color.White;

            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 244, 251);
            g.AlternatingRowsDefaultCellStyle.SelectionBackColor =
                Color.FromArgb(0, 150, 100);
            g.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.White;

            textBox2.BackColor = Color.FromArgb(255, 252, 230);
            txtDate.BackColor = Color.FromArgb(235, 244, 251);
            panel1.BackColor = Color.FromArgb(245, 247, 250);
        }

        private void FormatAttendanceGrid()
        {
            var g = dataGridView1;

            if (g.Columns.Contains("ID"))
                g.Columns["ID"].Visible = false;

            if (g.Columns.Contains("StudentID"))
                g.Columns["StudentID"].Visible = false;

            if (g.Columns.Contains("StudentCode"))
            {
                g.Columns["StudentCode"].HeaderText = "كود الطالب";
                g.Columns["StudentCode"].FillWeight = 20;
            }

            if (g.Columns.Contains("StudentName"))
            {
                g.Columns["StudentName"].HeaderText = "اسم الطالب";
                g.Columns["StudentName"].FillWeight = 40;
                g.Columns["StudentName"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleLeft;
                g.Columns["StudentName"].DefaultCellStyle.Font =
                    new Font("Arial", 12F, FontStyle.Bold);
            }

            if (g.Columns.Contains("Grade"))
            {
                g.Columns["Grade"].HeaderText = "الصــــف";
                g.Columns["Grade"].FillWeight = 20;
            }
            if (g.Columns.Contains("llName"))
            {
                g.Columns["llName"].HeaderText = "عنوان الحصة";
                g.Columns["llName"].FillWeight = 25;
            }

            if (g.Columns.Contains("DayName"))
            {
                g.Columns["DayName"].HeaderText = "اليوم";
                g.Columns["DayName"].FillWeight = 15;
            }

            if (g.Columns.Contains("AttendanceDate"))
            {
                g.Columns["AttendanceDate"].HeaderText = "التاريخ";
                g.Columns["AttendanceDate"].DefaultCellStyle.Format = "yyyy-MM-dd";
                g.Columns["AttendanceDate"].FillWeight = 20;
            }

            if (g.Columns.Contains("AttendanceTime"))
            {
                g.Columns["AttendanceTime"].HeaderText = "وقت الحضور";
                g.Columns["AttendanceTime"].DefaultCellStyle.Format = "HH:mm:ss";
                g.Columns["AttendanceTime"].DefaultCellStyle.ForeColor =
                    Color.FromArgb(0, 128, 0);
                g.Columns["AttendanceTime"].DefaultCellStyle.Font =
                    new Font("Arial", 12F, FontStyle.Bold);
                g.Columns["AttendanceTime"].FillWeight = 20;
            }

            if (g.Columns.Contains("Status"))
            {
                g.Columns["Status"].HeaderText = "الحالة";
                g.Columns["Status"].FillWeight = 15;
                g.Columns["Status"].DefaultCellStyle.Font =
                    new Font("Arial", 12F, FontStyle.Bold);
                g.Columns["Status"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;

                g.CellFormatting -= ColorStatusCell;
                g.CellFormatting += ColorStatusCell;
            }

            string[] order =
            {
                "StudentCode", "StudentName", "Grade",
                "llName", "DayName", "AttendanceDate", "AttendanceTime", "Status"
            };
            int idx = 0;
            foreach (string name in order)
            {
                if (g.Columns.Contains(name))
                    g.Columns[name].DisplayIndex = idx++;
            }

            g.ClearSelection();
        }

        private void ColorStatusCell(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.Value == null) return;
            if (e.ColumnIndex < 0 || e.ColumnIndex >= dataGridView1.Columns.Count) return;
            if (dataGridView1.Columns[e.ColumnIndex].Name != "Status") return;

            string status = Convert.ToString(e.Value);

            if (status == "حاضر")
                e.CellStyle.ForeColor = Color.FromArgb(21, 115, 71);
            else if (status == "غائب")
                e.CellStyle.ForeColor = Color.FromArgb(180, 40, 40);
            else
                e.CellStyle.ForeColor = Color.FromArgb(200, 140, 0);
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (attendanceTable == null) return;

            string text = textBox2.Text.Trim();

            if (text.Length == 0)
            {
                attendanceTable.DefaultView.RowFilter = "";
                UpdateStats();
                return;
            }

            string safe = EscapeLike(text);

            try
            {
                attendanceTable.DefaultView.RowFilter = string.Format(
                    "StudentName LIKE '%{0}%' OR Convert(Grade, 'System.String') LIKE '%{0}%'",
                    safe);
            }
            catch
            {
                attendanceTable.DefaultView.RowFilter = "";
            }
            UpdateStats();
        }

        private static string EscapeLike(string value)
        {
            var sb = new StringBuilder();
            foreach (char c in value)
            {
                switch (c)
                {
                    case '\'': sb.Append("''"); break;
                    case '[':
                    case ']':
                    case '%':
                    case '*': sb.Append("[").Append(c).Append("]"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        private void btnShowData_Click(object sender, EventArgs e)
        {
            DateTime selectedDate;

            if (!DateTime.TryParseExact(
                txtDate.Text.Trim(),
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out selectedDate))
            {
                MessageBox.Show("من فضلك أدخل التاريخ بالشكل الصحيح:\nيوم-شهر-سنة");
                txtDate.Focus();
                return;
            }

            LoadAttendance(selectedDate);
        }

        private void tsbSccner_Click(object sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                DataView view = dataGridView1.DataSource as DataView;

                if (view == null || view.Count == 0)
                {
                    MessageBox.Show(
                        "لا يوجد طلاب لعرضهم في التقرير",
                        "تنبيه",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                DataView sorted = new DataView(view.ToTable());
                sorted.Sort = "Grade, StudentName";

                dsMath ds = new dsMath();
                DataTable dt = ds.Tables["AttendanceReport"];

                foreach (DataRowView r in sorted)
                {
                    dt.Rows.Add(
                        r["Grade"],
                        r["StudentCode"],
                        r["StudentName"],
                        r["AttendanceDate"],
                        r["AttendanceTime"],
                        r["llName"],
                        r["DayName"]);
                }

                RPTFollowAttend report = new RPTFollowAttend();
                report.SetDataSource(ds);

                ReportFrm frm = new ReportFrm();
                frm.crystalReportViewer1.ReportSource = report;
                frm.Text = "تقرير الحضور حسب الصف";
                frm.crystalReportViewer1.Refresh();

                frm.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء عرض التقرير:\n\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void chkAll_CheckedChanged(object sender, EventArgs e)
        {
            datePicker.Enabled = !chkAll.Checked;
            btnPrev.Enabled = btnNext.Enabled = !chkAll.Checked;
            LoadAttendance(datePicker.Value.Date);
        }

        private void tsbRefresh_Click(object sender, EventArgs e)
        {
            textBox2.Clear();
            if (chkAll.Checked)
                chkAll.Checked = false; // يعيد التحميل من خلال الحدث
            ShowDay(DateTime.Today);
        }

        private void tsbClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        // ===================== تصميم الواجهة =====================

        private static readonly Color Navy = Color.FromArgb(21, 48, 76);
        private static readonly Color Gold = Color.FromArgb(203, 171, 73);
        private static readonly Color PageBack = Color.FromArgb(242, 244, 248);
        private static readonly Color Muted = Color.FromArgb(110, 120, 135);

        private DateTimePicker datePicker;
        private Button btnPrev, btnNext, btnToday;
        private Label lblRecords, lblStudents, lblGroups, lblStatus;

        // عرض يوم معين (يحمل البيانات مرة واحدة فقط)
        private void ShowDay(DateTime day)
        {
            if (datePicker.Value.Date != day.Date)
            {
                datePicker.Value = day.Date; // حدث ValueChanged يقوم بالتحميل
                return;
            }
            txtDate.Text = day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            LoadAttendance(day.Date);
        }

        private void UpdateStats()
        {
            if (attendanceTable == null || lblRecords == null) return;

            var rows = attendanceTable.DefaultView.Cast<DataRowView>().ToList();

            lblRecords.Text = rows.Count.ToString();
            lblStudents.Text = rows.Select(r => r["StudentID"].ToString()).Distinct().Count().ToString();
            lblGroups.Text = rows.Select(r => r["Grade"].ToString()).Where(g => g.Length > 0)
                .Distinct().Count().ToString();

            if (rows.Count > 0)
                lblStatus.Text = chkAll.Checked
                    ? "عرض كل سجلات الحضور"
                    : "حضور يوم " + datePicker.Value.ToString("yyyy-MM-dd",
                        System.Globalization.CultureInfo.InvariantCulture);
            else
                lblStatus.Text = textBox2.Text.Trim().Length > 0
                    ? "لا توجد نتائج مطابقة للبحث"
                    : "لا يوجد حضور مسجل";
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.F5: tsbRefresh.PerformClick(); return true;
                case Keys.Control | Keys.P: tsbSccner.PerformClick(); return true;
                case Keys.Control | Keys.F: textBox2.Focus(); return true;
                case Keys.Escape: Close(); return true;
                default: return base.ProcessCmdKey(ref msg, keyData);
            }
        }

        private void ApplyModernUi()
        {
            SuspendLayout();

            RightToLeftLayout = false;
            BackColor = PageBack;
            Font = new Font("Segoe UI", 10F);
            MinimumSize = new Size(1050, 640);
            WindowState = FormWindowState.Maximized;

            StyleToolbar();
            BuildFilters();
            Control stats = BuildStats();
            BuildList();

            Label header = new Label
            {
                Text = "متابعة الحضور والغياب",
                Dock = DockStyle.Top,
                Height = 64,
                Padding = new Padding(20, 0, 20, 0),
                BackColor = Navy,
                ForeColor = Gold,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            // آخر عنصر في القائمة هو أول من يأخذ مكانه من أعلى
            Controls.Clear();
            Controls.Add(panel2);
            Controls.Add(panel1);
            Controls.Add(stats);
            Controls.Add(toolS);
            Controls.Add(header);

            ResumeLayout(true);
        }

        private void StyleToolbar()
        {
            toolS.GripStyle = ToolStripGripStyle.Hidden;
            toolS.RenderMode = ToolStripRenderMode.System;
            toolS.Padding = new Padding(14, 6, 14, 6);
            toolS.ImageScalingSize = new Size(24, 24);

            //ToolStripButton tsbAbsent = new ToolStripButton("عرض الغائبين");
            //tsbAbsent.Click += (s, e) => new FrmAbsent(datePicker.Value.Date).Show(this);
            //toolS.Items.Insert(2, tsbAbsent);

            foreach (ToolStripButton button in new[] { tsbRefresh, tsbSccner, tsbClose })
            {
                button.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
                button.ForeColor = Navy;
                button.Padding = new Padding(10, 4, 10, 4);
            }
            tsbClose.Alignment = ToolStripItemAlignment.Right;
        }

        private void BuildFilters()
        {
            datePicker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "yyyy-MM-dd",
                Font = new Font("Segoe UI", 12F),
                Dock = DockStyle.Fill,
                Value = DateTime.Today
            };
            datePicker.ValueChanged += (s, e) => ShowDay(datePicker.Value);

            btnPrev = MakeButton("السابق");
            btnToday = MakeButton("اليوم");
            btnNext = MakeButton("التالي");
            btnPrev.Click += (s, e) => ShowDay(datePicker.Value.AddDays(-1));
            btnNext.Click += (s, e) => ShowDay(datePicker.Value.AddDays(1));
            btnToday.Click += (s, e) =>
            {
                chkAll.Checked = false;
                ShowDay(DateTime.Today);
            };

            FlowLayoutPanel buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
            buttons.Controls.AddRange(new Control[] { btnPrev, btnToday, btnNext });

            chkAll.Font = new Font("Segoe UI", 10.5F);
            chkAll.Dock = DockStyle.Fill;

            textBox2.Multiline = false;
            textBox2.Font = new Font("Segoe UI", 12F);
            textBox2.BackColor = Color.White;
            textBox2.Dock = DockStyle.Fill;

            TableLayoutPanel table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

            table.Controls.Add(MakeCaption("التاريخ"), 0, 0);
            table.Controls.Add(MakeCaption("بحث بالاسم أو كود المجموعة"), 3, 0);
            table.Controls.Add(datePicker, 0, 1);
            table.Controls.Add(buttons, 1, 1);
            table.Controls.Add(chkAll, 2, 1);
            table.Controls.Add(textBox2, 3, 1);

            panel1.Controls.Clear();
            panel1.BackColor = Color.White;
            panel1.Padding = new Padding(16, 8, 16, 8);
            panel1.Height = 90;
            panel1.Controls.Add(table);
        }

        private Control BuildStats()
        {
            TableLayoutPanel table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 118,
                Padding = new Padding(10, 8, 10, 8),
                ColumnCount = 3,
                RowCount = 1
            };
            for (int i = 0; i < 3; i++)
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            table.Controls.Add(MakeCard("سجلات الحضور", out lblRecords), 0, 0);
            table.Controls.Add(MakeCard("الطلاب الحاضرين", out lblStudents), 1, 0);
            table.Controls.Add(MakeCard("المجاميع", out lblGroups), 2, 0);
            return table;
        }

        private static Control MakeCard(string caption, out Label value)
        {
            value = new Label
            {
                Text = "0",
                Dock = DockStyle.Fill,
                ForeColor = Gold,
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            Label title = new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 30,
                ForeColor = Color.Gainsboro,
                Font = new Font("Segoe UI", 10.5F),
                TextAlign = ContentAlignment.BottomCenter
            };
            Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Margin = new Padding(6) };
            card.Controls.Add(value);
            card.Controls.Add(title);
            return card;
        }

        private void BuildList()
        {
            lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                ForeColor = Muted,
                TextAlign = ContentAlignment.MiddleCenter
            };

            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            dataGridView1.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy;
            dataGridView1.DefaultCellStyle.SelectionBackColor = Gold;
            dataGridView1.DefaultCellStyle.SelectionForeColor = Color.Black;
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = PageBack;
            dataGridView1.AlternatingRowsDefaultCellStyle.SelectionBackColor = Gold;
            dataGridView1.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.Black;

            panel2.Padding = new Padding(16, 12, 16, 4);
            panel2.Controls.Add(lblStatus);
            dataGridView1.BringToFront();
        }

        private static Label MakeCaption(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                ForeColor = Muted,
                TextAlign = ContentAlignment.BottomLeft
            };
        }

        private static Button MakeButton(string text)
        {
            Button button = new Button
            {
                Text = text,
                Size = new Size(80, 34),
                Margin = new Padding(3),
                FlatStyle = FlatStyle.Flat,
                BackColor = PageBack,
                ForeColor = Navy,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            button.FlatAppearance.BorderColor = Color.Gainsboro;
            return button;
        }
    }
}
