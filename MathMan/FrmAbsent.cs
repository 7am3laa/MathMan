using MathMan.Classes;
using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MathMan
{
    // شاشة الغائبين: طلاب المجموعة النشطين الذين لم يسجلوا حضور في اليوم المختار
    public class FrmAbsent : Form
    {
        // اليوم يُحسب "حصة" للمجموعة لو حضر فيه هذه النسبة على الأقل
        // (حتى لا يتحول حضور طالب تعويضي واحد إلى حصة)
        private const double SessionThreshold = 0.25;

        private static readonly Color Navy = Color.FromArgb(21, 48, 76);
        private static readonly Color Gold = Color.FromArgb(203, 171, 73);
        private static readonly Color PageBack = Color.FromArgb(242, 244, 248);
        private static readonly Color Alert = Color.FromArgb(253, 228, 228);

        private ComboBox cmbGroup;
        private DateTimePicker datePicker;
        private DataGridView grid;
        private Label lblTotal, lblPresent, lblAbsent, lblRate, lblStatus;

        public FrmAbsent() : this(DateTime.Today) { }

        public FrmAbsent(DateTime day)
        {
            BuildUi(day);
            Load += (s, e) => LoadGroups();
        }

        // ===================== اللوجيك =====================

        private class GroupItem
        {
            public string Code, Name;
            public override string ToString() { return Code + " - " + Name; }
        }

        private class Student
        {
            public int Id;
            public string Code, Name, Phone, ParentPhone;
            public DateTime RegisterDate;
        }

        private void LoadGroups()
        {
            try
            {
                using (OleDbConnection conn = new OleDbConnection(db.ConnectionString))
                using (OleDbCommand cmd = new OleDbCommand(
                    "SELECT GroupCode, GroupNm FROM Groups ORDER BY GroupCode", conn))
                {
                    conn.Open();
                    using (OleDbDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            cmbGroup.Items.Add(new GroupItem
                            {
                                Code = reader["GroupCode"].ToString().Trim(),
                                Name = reader["GroupNm"].ToString()
                            });
                    }
                }
                lblStatus.Text = "اختر المجموعة والتاريخ";
            }
            catch (Exception ex)
            {
                ShowError("تعذر تحميل المجاميع.", ex);
            }
        }

        private void LoadAbsent()
        {
            GroupItem group = cmbGroup.SelectedItem as GroupItem;
            if (group == null) return;

            grid.Rows.Clear();
            lblTotal.Text = lblPresent.Text = lblAbsent.Text = lblRate.Text = "—";

            try
            {
                Cursor = Cursors.WaitCursor;
                DateTime day = datePicker.Value.Date;

                List<Student> students = GetStudents(group.Code)
                    .Where(s => s.RegisterDate <= day).ToList();
                if (students.Count == 0)
                {
                    lblStatus.Text = "لا يوجد طلاب في هذه المجموعة في هذا التاريخ";
                    return;
                }

                // لكل يوم: الطلاب (من هذه المجموعة) الذين حضروا
                Dictionary<DateTime, HashSet<int>> attendance =
                    GetAttendance(day, new HashSet<int>(students.Select(s => s.Id)));

                HashSet<int> present;
                if (!attendance.TryGetValue(day, out present))
                {
                    lblTotal.Text = students.Count.ToString();
                    lblStatus.Text = "لم يتم تسجيل حضور أي طالب من المجموعة في هذا اليوم - تأكد أن الحصة انعقدت";
                    return;
                }

                int minimum = Math.Max(1, (int)Math.Ceiling(students.Count * SessionThreshold));
                List<DateTime> sessions = attendance
                    .Where(a => a.Key == day || a.Value.Count >= minimum)
                    .Select(a => a.Key)
                    .OrderByDescending(d => d)
                    .ToList();

                foreach (Student student in students.Where(s => !present.Contains(s.Id)).OrderBy(s => s.Name))
                {
                    int total = 0, inRow = 0;
                    bool streak = true;
                    foreach (DateTime session in sessions.Where(d => d >= student.RegisterDate))
                    {
                        if (attendance[session].Contains(student.Id))
                        {
                            streak = false;
                        }
                        else
                        {
                            total++;
                            if (streak) inRow++;
                        }
                    }

                    int index = grid.Rows.Add(student.Code, student.Name, student.Phone,
                        student.ParentPhone, inRow, total);
                    grid.Rows[index].Tag = student;
                    if (inRow >= 3) grid.Rows[index].DefaultCellStyle.BackColor = Alert;
                }
                grid.ClearSelection();

                lblTotal.Text = students.Count.ToString();
                lblPresent.Text = present.Count.ToString();
                lblAbsent.Text = grid.Rows.Count.ToString();
                lblRate.Text = Math.Round(present.Count * 100.0 / students.Count) + "%";

                lblStatus.Text = present.Count < minimum
                    ? "تنبيه: عدد الحضور قليل جداً - تأكد أن هذا يوم حصة المجموعة"
                    : "الصفوف الملونة: غياب 3 حصص متتالية أو أكثر";
            }
            catch (Exception ex)
            {
                ShowError("تعذر حساب الغياب.", ex);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private static List<Student> GetStudents(string groupCode)
        {
            List<Student> list = new List<Student>();
            using (OleDbConnection conn = new OleDbConnection(db.ConnectionString))
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT StudentID, StudentCode, StudentName, Phone, ParentPhone, IsActive, RegisterDate " +
                "FROM Students WHERE Grade = ?", conn))
            {
                cmd.Parameters.Add("?", OleDbType.VarWChar).Value = groupCode;
                conn.Open();
                using (OleDbDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (reader["IsActive"] != DBNull.Value && !Convert.ToBoolean(reader["IsActive"]))
                            continue;

                        list.Add(new Student
                        {
                            Id = Convert.ToInt32(reader["StudentID"]),
                            Code = reader["StudentCode"].ToString(),
                            Name = reader["StudentName"].ToString(),
                            Phone = reader["Phone"].ToString(),
                            ParentPhone = reader["ParentPhone"].ToString(),
                            RegisterDate = reader["RegisterDate"] == DBNull.Value
                                ? DateTime.MinValue
                                : Convert.ToDateTime(reader["RegisterDate"]).Date
                        });
                    }
                }
            }
            return list;
        }

        private static Dictionary<DateTime, HashSet<int>> GetAttendance(DateTime upTo, HashSet<int> ids)
        {
            Dictionary<DateTime, HashSet<int>> result = new Dictionary<DateTime, HashSet<int>>();
            using (OleDbConnection conn = new OleDbConnection(db.ConnectionString))
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT StudentID, AttendanceDate FROM Attendance WHERE AttendanceDate < ?", conn))
            {
                cmd.Parameters.Add("?", OleDbType.Date).Value = upTo.AddDays(1);
                conn.Open();
                using (OleDbDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (reader["StudentID"] == DBNull.Value || reader["AttendanceDate"] == DBNull.Value)
                            continue;

                        int id = Convert.ToInt32(reader["StudentID"]);
                        if (!ids.Contains(id)) continue;

                        DateTime date = Convert.ToDateTime(reader["AttendanceDate"]).Date;
                        HashSet<int> set;
                        if (!result.TryGetValue(date, out set))
                            result[date] = set = new HashSet<int>();
                        set.Add(id);
                    }
                }
            }
            return result;
        }

        // ===================== واتساب وتصدير =====================

        private void SendWhatsApp()
        {
            if (grid.SelectedRows.Count == 0)
            {
                lblStatus.Text = "اختر طالب من الجدول أولاً";
                return;
            }

            Student student = (Student)grid.SelectedRows[0].Tag;
            string phone = new string(student.ParentPhone.Where(c => c >= '0' && c <= '9').ToArray());

            // تحويل الرقم المصري للصيغة الدولية
            if (phone.Length == 11 && phone.StartsWith("01")) phone = "2" + phone;
            else if (phone.Length == 10 && phone.StartsWith("1")) phone = "20" + phone;

            if (!(phone.Length == 12 && phone.StartsWith("201")))
            {
                lblStatus.Text = "رقم ولي الأمر غير صحيح: " + student.ParentPhone;
                return;
            }

            string message = "السلام عليكم، نحيط سيادتكم علماً بأن الطالب/ة " + student.Name +
                " لم يحضر حصة الرياضيات يوم " +
                datePicker.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                ". مستر عمرو فارس";

            try
            {
                Process.Start(new ProcessStartInfo("https://wa.me/" + phone + "?text=" +
                    Uri.EscapeDataString(message)) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ShowError("تعذر فتح واتساب.", ex);
            }
        }

        private void Export()
        {
            if (grid.Rows.Count == 0)
            {
                lblStatus.Text = "لا توجد بيانات للتصدير";
                return;
            }

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = "ملف Excel (CSV)|*.csv";
                dialog.FileName = "Absent-" + datePicker.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    StringBuilder csv = new StringBuilder();
                    csv.AppendLine(string.Join(",", grid.Columns.Cast<DataGridViewColumn>()
                        .Select(c => Quote(c.HeaderText))));

                    foreach (DataGridViewRow row in grid.Rows)
                    {
                        csv.AppendLine(string.Join(",", row.Cells.Cast<DataGridViewCell>().Select(c =>
                        {
                            string text = Convert.ToString(c.Value);
                            // أعمدة التليفون كنص حتى لا يختفي الصفر من الأول
                            bool isPhone = c.ColumnIndex == 2 || c.ColumnIndex == 3;
                            return isPhone && text.All(char.IsDigit) ? "=\"" + text + "\"" : Quote(text);
                        })));
                    }

                    File.WriteAllText(dialog.FileName, csv.ToString(), new UTF8Encoding(true));
                    lblStatus.Text = "✔ تم التصدير";
                }
                catch (Exception ex)
                {
                    ShowError("تعذر حفظ الملف.", ex);
                }
            }
        }

        private static string Quote(string text)
        {
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        private void ShowError(string message, Exception ex)
        {
            MessageBox.Show(this, message + Environment.NewLine + ex.Message, "خطأ",
                MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        // ===================== الواجهة =====================

        private void BuildUi(DateTime day)
        {
            SuspendLayout();

            Text = "الطلاب الغائبين";
            RightToLeft = RightToLeft.Yes;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1100, 650);
            MinimumSize = new Size(950, 600);
            WindowState = FormWindowState.Maximized;
            BackColor = PageBack;
            Font = new Font("Segoe UI", 10F);

            Label header = new Label
            {
                Text = "الطلاب الغائبين",
                Dock = DockStyle.Top,
                Height = 62,
                Padding = new Padding(20, 0, 20, 0),
                BackColor = Navy,
                ForeColor = Gold,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            cmbGroup = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 300,
                Font = new Font("Segoe UI", 12F)
            };
            datePicker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "yyyy-MM-dd",
                Value = day,
                Width = 170,
                Font = new Font("Segoe UI", 12F)
            };
            cmbGroup.SelectedIndexChanged += (s, e) => LoadAbsent();
            datePicker.ValueChanged += (s, e) => LoadAbsent();

            Button btnWhatsApp = MakeButton("رسالة واتساب لولي الأمر", 210);
            Button btnExport = MakeButton("تصدير Excel", 130);
            btnWhatsApp.Click += (s, e) => SendWhatsApp();
            btnExport.Click += (s, e) => Export();

            FlowLayoutPanel bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 66,
                Padding = new Padding(14, 14, 14, 8),
                BackColor = Color.White,
                WrapContents = false
            };
            bar.Controls.AddRange(new Control[]
            {
                MakeCaption("المجموعة"), cmbGroup, MakeCaption("التاريخ"), datePicker, btnWhatsApp, btnExport
            });

            TableLayoutPanel cards = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 112,
                Padding = new Padding(10, 6, 10, 6),
                ColumnCount = 4,
                RowCount = 1
            };
            for (int i = 0; i < 4; i++)
                cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            cards.Controls.Add(MakeCard("طلاب المجموعة", out lblTotal), 0, 0);
            cards.Controls.Add(MakeCard("الحاضرين", out lblPresent), 1, 0);
            cards.Controls.Add(MakeCard("الغائبين", out lblAbsent), 2, 0);
            cards.Controls.Add(MakeCard("نسبة الحضور", out lblRate), 3, 0);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 42,
                Font = new Font("Segoe UI", 11F)
            };
            grid.RowTemplate.Height = 36;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            grid.DefaultCellStyle.SelectionBackColor = Gold;
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.Columns.Add("code", "كود الطالب");
            grid.Columns.Add("name", "اسم الطالب");
            grid.Columns.Add("phone", "تليفون الطالب");
            grid.Columns.Add("parent", "تليفون ولي الأمر");
            grid.Columns.Add("inRow", "غياب متتالي");
            grid.Columns.Add("total", "إجمالي الغياب");
            grid.Columns["name"].FillWeight = 220;

            Panel body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 6, 16, 6) };
            body.Controls.Add(grid);

            lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 34,
                BackColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = Navy
            };

            // آخر عنصر يضاف هو أول من يأخذ مكانه
            Controls.Add(body);
            Controls.Add(lblStatus);
            Controls.Add(cards);
            Controls.Add(bar);
            Controls.Add(header);

            ResumeLayout(true);
        }

        private static Label MakeCaption(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(12, 7, 3, 0),
                ForeColor = Navy,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };
        }

        private static Button MakeButton(string text, int width)
        {
            return new Button
            {
                Text = text,
                Size = new Size(width, 34),
                Margin = new Padding(12, 1, 3, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Navy,
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
        }

        private static Control MakeCard(string caption, out Label value)
        {
            value = new Label
            {
                Text = "—",
                Dock = DockStyle.Fill,
                ForeColor = Gold,
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            Label title = new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 28,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                TextAlign = ContentAlignment.BottomCenter
            };
            Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Navy, Margin = new Padding(6) };
            card.Controls.Add(value);
            card.Controls.Add(title);
            return card;
        }
    }
}
