using MathMan.Classes;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Label = System.Windows.Forms.Label;

namespace MathMan
{
    public partial class FrmGetAttend : Form
    {
        private WaveOutEvent waveOut;
        private AudioFileReader audioFile;
        private DataTable attendanceTable;
        private bool suppressGroupReload = false;
        private string currentLanguage;
        private DateTime date;
        public FrmGetAttend()
        {
            InitializeComponent();
            ApplyModernUi();
        }

        private void FrmGetAttend_Load(object sender, EventArgs e)
        {
            this.Refresh();
            this.BeginInvoke(new Action(() =>
            {
                tsbRefresh.PerformClick();
            }));
        }

        private async void tsbSccner_Click(object sender, EventArgs e)
        {
            await StartUsbScannerAsync();
        }
        private async Task StartUsbScannerAsync()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                string adbPath = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "Android",
                    "Sdk",
                    "platform-tools",
                    "adb.exe"
                );

                if (!File.Exists(adbPath))
                {
                    MessageBox.Show(
                        "لم يتم العثور على adb.exe\n\n" +
                        "المسار المتوقع:\n" + adbPath,
                        "USB Scanner",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    return;
                }

                string devices = await RunAdbCommandAsync(
                    adbPath,
                    "devices"
                );

                if (!devices.Contains("\tdevice"))
                {
                    MessageBox.Show(
                        "لم يتم العثور على موبايل Android.\n\n" +
                        "تأكد من:\n" +
                        "• توصيل USB\n" +
                        "• تشغيل USB Debugging\n" +
                        "• الموافقة على Allow USB Debugging في الموبايل",
                        "USB Scanner",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                await RunAdbCommandAsync(
                    adbPath,
                    "reverse --remove tcp:5000"
                );

                string reverseResult = await RunAdbCommandAsync(
                    adbPath,
                    "reverse tcp:5000 tcp:5001"
                );

                string reverseList = await RunAdbCommandAsync(
                    adbPath,
                    "reverse --list"
                );

                if (!reverseList.Contains("tcp:5000") ||
                    !reverseList.Contains("tcp:5001"))
                {
                    MessageBox.Show(
                        "فشل إنشاء اتصال USB.\n\n" +
                        reverseResult + "\n\n" +
                        reverseList,
                        "USB Scanner",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    return;
                }

                MessageBox.Show(
                    "تم تشغيل Scanner USB بنجاح ✅\n\n" +
                    "الموبايل متصل بالكمبيوتر.\n" +
                    "يمكنك الآن فتح تطبيق Scanner ومسح QR.",
                    "USB Scanner",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ:\n\n" + ex.Message,
                    "USB Scanner",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void ShowTemporaryMessage(string message, string title, MessageBoxIcon icon)
        {
            ShowBanner(message.Replace("\n\n", "  —  "),
                icon == MessageBoxIcon.Warning ? Warning : Failure);
        }

        private void PlaySound(string fileName)
        {
            try
            {
                string path = Path.Combine(
                    Application.StartupPath,
                    fileName);

                if (!File.Exists(path))
                {
                    MessageBox.Show(
                        "ملف الصوت غير موجود:\n\n" + path,
                        "الصوت",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                if (waveOut != null)
                {
                    waveOut.Stop();
                    waveOut.Dispose();
                    waveOut = null;
                }

                if (audioFile != null)
                {
                    audioFile.Dispose();
                    audioFile = null;
                }

                audioFile = new AudioFileReader(path);

                waveOut = new WaveOutEvent();
                waveOut.Init(audioFile);
                waveOut.Play();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "خطأ في تشغيل الصوت:\n\n" + ex.Message,
                    "Audio Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        public void ListenForScanner()
        {
            HttpListener listener = DataConn.usbServer;

            while (DataConn.serverRunning && listener == DataConn.usbServer)
            {
                try
                {
                    HttpListenerContext context = listener.GetContext();

                    string studentCode;

                    using (StreamReader reader =
                           new StreamReader(context.Request.InputStream))
                    {
                        studentCode = reader.ReadToEnd().Trim();
                    }

                    string result;

                    if (!string.IsNullOrEmpty(studentCode))
                    {
                        string[] data = (string[])this.Invoke(
     new Func<string[]>(() =>
     {
         SetTodayName(); // لو الشاشة فضلت مفتوحة لليوم التالي
         string groupName = "";

         if (txtGrade.SelectedItem is DataRowView row)
             groupName = txtGrade.Text.ToString();

         return new string[]
         {
            txtLNm.Text,
            txtdayNm.Text,
            groupName,
            txtGrade.SelectedValue == null ? "0" : txtGrade.SelectedValue.ToString()
         };
     }));

                        result = AttendanceFlow.Scan(
                            studentCode,
                            Convert.ToInt32(data[3]),
                            DateTime.Today,
                            data[0]);

                        if (!IsDisposed && IsHandleCreated)
                            this.BeginInvoke(
                                new Action(() =>
                                {
                                    if (result == "SUCCESS")
                                    {
                                        PlaySound("success.mp3");

                                        LoadTodayAttendance();
                                        ShowBanner("✔ تم تسجيل حضور: " + LastStudentName(), Success);

                                        dataGridView1.ClearSelection();

                                        if (dataGridView1.Rows.Count > 0)
                                        {
                                            dataGridView1.Rows[0].Selected = true;
                                            dataGridView1.FirstDisplayedScrollingRowIndex = 0;
                                        }
                                    }
                                    else if (result == "ALREADY")
                                    {
                                        PlaySound("fail.mp3");

                                        ShowTemporaryMessage(
                                            "الطالب مسجل حضور بالفعل اليوم ⚠️\n\n" +
                                            "كود الطالب: " + studentCode,
                                            "الحضور",
                                            MessageBoxIcon.Warning);
                                    }
                                    else if (result == "NOT_FOUND")
                                    {
                                        PlaySound("fail.mp3");

                                        ShowTemporaryMessage(
                                            "الطالب غير موجود ❌\n\n" +
                                            "كود الطالب: " + studentCode,
                                            "الحضور",
                                            MessageBoxIcon.Error);
                                    }
                                    else
                                    {
                                        PlaySound("fail.mp3");

                                        ShowTemporaryMessage(
                                            result,
                                            "خطأ",
                                            MessageBoxIcon.Error);
                                    }
                                }));
                    }
                    else
                    {
                        result = "EMPTY";
                    }

                    byte[] buffer =
                        Encoding.UTF8.GetBytes(result);

                    context.Response.StatusCode = 200;

                    context.Response.ContentType =
                        "text/plain; charset=utf-8";

                    context.Response.ContentLength64 =
                        buffer.Length;

                    context.Response.OutputStream.Write(
                        buffer,
                        0,
                        buffer.Length);

                    context.Response.OutputStream.Close();
                }
                catch (Exception ex)
                {
                    if (DataConn.serverRunning)
                    {
                        System.Diagnostics.Debug.WriteLine(
                            "Scanner Error: " + ex.Message);
                    }
                }
            }
        }
        public void LoadTodayAttendance()
        {
            try
            {
                if (txtGrade.SelectedValue == null && txtGrade.Items.Count > 0)
                {
                    suppressGroupReload = true;
                    txtGrade.SelectedIndex = 0;
                    suppressGroupReload = false;
                }

                if (txtGrade.SelectedValue != null)
                    attendanceTable = AttendanceFlow.GetGroupDay(
                        Convert.ToInt32(txtGrade.SelectedValue), DateTime.Today);
                else
                    attendanceTable = DataConn.GetTodayAttendance();

                if (dataGridView1.InvokeRequired)
                {
                    dataGridView1.BeginInvoke(new Action(() =>
                    {
                        dataGridView1.DataSource = null;
                        dataGridView1.DataSource = attendanceTable;

                        FormatAttendanceGrid();
                    }));

                    return;
                }

                dataGridView1.DataSource = null;
                dataGridView1.DataSource = attendanceTable;

                FormatAttendanceGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "خطأ في تحميل الحضور:\n\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        private void FormatAttendanceGrid()
        {
            dataGridView1.ReadOnly = true;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;
            dataGridView1.RowHeadersVisible = false;

            if (dataGridView1.Columns.Contains("ID"))
                dataGridView1.Columns["ID"].Visible = false;

            if (dataGridView1.Columns.Contains("StudentID"))
                dataGridView1.Columns["StudentID"].Visible = false;

            if (dataGridView1.Columns.Contains("StudentCode"))
                dataGridView1.Columns["StudentCode"].HeaderText = "كود الطالب";

            if (dataGridView1.Columns.Contains("StudentName"))
                dataGridView1.Columns["StudentName"].HeaderText = "اسم الطالب";
            if (dataGridView1.Columns.Contains("Grade"))
                dataGridView1.Columns["Grade"].HeaderText = "الصــــف";

            if (dataGridView1.Columns.Contains("AttendanceDate"))
            {
                dataGridView1.Columns["AttendanceDate"].HeaderText = "التاريخ";
                dataGridView1.Columns["AttendanceDate"]
                    .DefaultCellStyle.Format = "yyyy-MM-dd";
            }

            if (dataGridView1.Columns.Contains("AttendanceTime"))
            {
                dataGridView1.Columns["AttendanceTime"].HeaderText = "وقت الحضور";
                dataGridView1.Columns["AttendanceTime"]
                    .DefaultCellStyle.Format = "HH:mm:ss";
            }

            // رقم ولي الأمر مش محتاجينه في الجدول
            if (dataGridView1.Columns.Contains("ParentPhone"))
                dataGridView1.Columns["ParentPhone"].Visible = false;

            if (dataGridView1.Columns.Contains("Status"))
            {
                DataGridViewColumn statusColumn = dataGridView1.Columns["Status"];

                statusColumn.HeaderText = "الحالة";
                statusColumn.Visible = true;
                statusColumn.ReadOnly = true;
                statusColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
                statusColumn.MinimumWidth = 100;

                // آخر عمود = أقصى الشمال في الواجهة العربي
                statusColumn.DisplayIndex = dataGridView1.Columns.Count - 1;

                dataGridView1.CellFormatting -= ColorStatusCell;
                dataGridView1.CellFormatting += ColorStatusCell;
            }

            dataGridView1.Refresh();
        }
        public async Task<string> RunAdbCommandAsync(string adbPath, string arguments)
        {
            return await Task.Run(() =>
            {
                using (Process process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = adbPath,
                        Arguments = arguments,

                        UseShellExecute = false,
                        CreateNoWindow = true,

                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };

                    process.Start();

                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();

                    process.WaitForExit();

                    return output + error;
                }
            });
        }

        private void FrmGetAttend_FormClosing(object sender, FormClosingEventArgs e)
        {
            DataConn.StopUsbScanner();
        }
        private void LoadGroupsCombo()
        {
            using (OleDbConnection conn =
                new OleDbConnection(db.ConnectionString))
            {
                conn.Open();

                string query = @"
            SELECT ID, GroupCode, GroupNm, GroupTime
            FROM Groups
            ORDER BY GroupCode";

                DataTable dt = new DataTable();

                using (OleDbDataAdapter da =
                    new OleDbDataAdapter(query, conn))
                {
                    da.Fill(dt);
                }

                dt.Columns.Add("DisplayText", typeof(string));

                foreach (DataRow row in dt.Rows)
                {
                    row["DisplayText"] =
                        row["GroupCode"].ToString() + " - " +
                        row["GroupNm"].ToString() + " - " +
                        row["GroupTime"].ToString();
                }

                suppressGroupReload = true;

                txtGrade.DisplayMember = "DisplayText";
                txtGrade.ValueMember = "ID";
                txtGrade.DataSource = dt;
                txtGrade.SelectedIndex = dt.Rows.Count > 0 ? 0 : -1;

                suppressGroupReload = false;
            }
        }
        private void LoadGroupsCombo1()
        {
            using (OleDbConnection conn =
                new OleDbConnection(db.ConnectionString))
            {
                conn.Open();

                string query = @"
            SELECT ID, GroupCode, GroupNm, GroupTime
            FROM Groups
            ORDER BY GroupCode";

                DataTable dt = new DataTable();

                using (OleDbDataAdapter da =
                    new OleDbDataAdapter(query, conn))
                {
                    da.Fill(dt);
                }

                dt.Columns.Add("DisplayText", typeof(string));

                foreach (DataRow row in dt.Rows)
                {
                    row["DisplayText"] =
                        row["GroupCode"].ToString();

                }

                comboBox1.DataSource = dt;
                comboBox1.DisplayMember = "DisplayText";
                comboBox1.ValueMember = "ID";
                comboBox1.SelectedIndex = -1;
            }
        }
        private void tsbRefresh_Click(object sender, EventArgs e)
        {
            currentLanguage = "AR";

            if (currentLanguage == "AR")
                DataConn.LangArabic();
            else
                DataConn.LangEnglish();

            // الأول نجهز الشاشة، بعدين نشغل السكانر
            LoadGroupsCombo();
            LoadGroupsCombo1();
            SetTodayName();
            LockDayBox();

            try
            {
                DataConn.StopUsbScanner();
                DataConn server = new DataConn();
                server.StartUsbServer(this);
            }
            catch (Exception ex)
            {
                ShowTemporaryMessage(
                    "السكانر مش شغال:\n\n" + ex.Message,
                    "USB Scanner",
                    MessageBoxIcon.Warning);
            }

            LoadTodayAttendance();
        }

        // خانة اليوم للعرض فقط
        private void LockDayBox()
        {
            TextBox box = (object)txtdayNm as TextBox;
            if (box != null)
                box.ReadOnly = true;
            else
                txtdayNm.Enabled = false;

            txtdayNm.TabStop = false;
        }

        // كتابة اسم اليوم تلقائياً (يعمل مع TextBox أو ComboBox)
        private void SetTodayName()
        {
            string[] days = { "الأحد", "الإثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت" };
            string today = days[(int)DateTime.Today.DayOfWeek];

            ComboBox combo = (object)txtdayNm as ComboBox;
            if (combo != null)
            {
                for (int i = 0; i < combo.Items.Count; i++)
                {
                    // نتجاهل فرق الهمزة مثل الاثنين / الإثنين
                    if (RemoveHamza(combo.GetItemText(combo.Items[i])) == RemoveHamza(today))
                    {
                        combo.SelectedIndex = i;
                        return;
                    }
                }

                // اليوم غير موجود في القائمة: نضيفه لو القائمة ليست مربوطة ببيانات
                if (combo.DataSource == null)
                    combo.SelectedIndex = combo.Items.Add(today);
                return;
            }

            txtdayNm.Text = today;
        }

        private static string RemoveHamza(string text)
        {
            return text.Trim().Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا');
        }

        private void chk3A_CheckedChanged(object sender, EventArgs e)
        {
            FilterGrades();

        }

        private void chk1A_CheckedChanged(object sender, EventArgs e)
        {
            FilterGrades();
        }
        private void FilterGrades()
        {
            ApplyFilters();
        }

        private void chk1S_CheckedChanged(object sender, EventArgs e)
        {
            //FilterGrades();

        }

        private void chk2A_CheckedChanged(object sender, EventArgs e)
        {
            //FilterGrades();

        }

        private void chk2S_CheckedChanged(object sender, EventArgs e)
        {
            //FilterGrades();

        }

        private void chk3S_CheckedChanged(object sender, EventArgs e)
        {
            //FilterGrades();

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (attendanceTable == null)
                return;

            List<string> filters = new List<string>();

            string grade = comboBox1.SelectedIndex >= 0 ? comboBox1.Text.Trim() : "";

            if (grade.Length > 0 && attendanceTable.Columns.Contains("Grade"))
                filters.Add("Grade = '" + grade.Replace("'", "''") + "'");

            string search = EscapeLike(txtSearch.Text.Trim());

            if (search.Length > 0)
            {
                filters.Add(
                    "(StudentName LIKE '%" + search + "%'" +
                    " OR Convert(StudentCode, 'System.String') LIKE '%" + search + "%')");
            }

            DataView dv = attendanceTable.DefaultView;
            dv.RowFilter = string.Join(" AND ", filters);

            dataGridView1.DataSource = dv;

            FormatAttendanceGrid();
        }

        private static string EscapeLike(string value)
        {
            StringBuilder result = new StringBuilder();
            foreach (char c in value)
            {
                if (c == '\'') result.Append("''");
                else if (c == '[' || c == ']' || c == '%' || c == '*') result.Append('[').Append(c).Append(']');
                else result.Append(c);
            }
            return result.ToString();
        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {
            //date = dateTimePicker1.Value.Date;
            //LoadTodayAttendance();

        }

        private void tsbClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void tsbReload_Click(object sender, EventArgs e)
        {
            LoadTodayAttendance();
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            FilterGrades();
        }

        // ===================== تصميم الواجهة =====================

        private static readonly Color Navy = Color.FromArgb(21, 48, 76);
        private static readonly Color Gold = Color.FromArgb(203, 171, 73);
        private static readonly Color PageBack = Color.FromArgb(242, 244, 248);
        private static readonly Color Muted = Color.FromArgb(110, 120, 135);
        private static readonly Color Success = Color.FromArgb(34, 120, 74);
        private static readonly Color Warning = Color.FromArgb(176, 112, 20);
        private static readonly Color Failure = Color.FromArgb(178, 52, 52);
        private const string IdleText = "جاهز لمسح الكود";

        private Label banner, lblPresent, lblShown, lblLast;
        private int bannerVersion;

        private async void ShowBanner(string message, Color color)
        {
            int version = ++bannerVersion;
            banner.Text = message;
            banner.BackColor = color;
            banner.ForeColor = Color.White;

            await Task.Delay(4000);

            // لا نمسح رسالة أحدث
            if (version != bannerVersion || IsDisposed) return;
            ResetBanner();
        }

        private void ResetBanner()
        {
            banner.Text = IdleText;
            banner.BackColor = Color.White;
            banner.ForeColor = Muted;
        }

        private string LastStudentName()
        {
            if (attendanceTable == null || attendanceTable.Rows.Count == 0 ||
                !attendanceTable.Columns.Contains("StudentName"))
                return "—";

            if (attendanceTable.Columns.Contains("AttendanceTime"))
                foreach (DataRow row in attendanceTable.Rows)
                    if (row["AttendanceTime"] != DBNull.Value)
                        return Convert.ToString(row["StudentName"]);

            return attendanceTable.Rows[0]["StudentName"].ToString();
        }

        private void UpdateStats()
        {
            if (attendanceTable == null) return;

            if (attendanceTable.Columns.Contains("Status"))
            {
                int present = 0;
                foreach (DataRow row in attendanceTable.Rows)
                    if (Convert.ToString(row["Status"]) == "حاضر") present++;

                lblPresent.Text = present + " / " + attendanceTable.Rows.Count;
            }
            else
            {
                lblPresent.Text = attendanceTable.Rows.Count.ToString();
            }
            lblShown.Text = attendanceTable.DefaultView.Count.ToString();
            lblLast.Text = LastStudentName();
        }

        private void txtGrade_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (suppressGroupReload) return;
            if (txtGrade.DataSource == null) return;
            if (string.IsNullOrEmpty(txtGrade.ValueMember)) return;
            if (txtGrade.SelectedIndex < 0) return;

            LoadTodayAttendance();
        }

        private void tsbStartSession_Click(object sender, EventArgs e)
        {
            if (txtGrade.SelectedValue == null)
            {
                ShowTemporaryMessage("اختار المجموعة الأول.", "ابدأ الحصة", MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int groupId = Convert.ToInt32(txtGrade.SelectedValue);
                int count = AttendanceFlow.StartSession(groupId, DateTime.Today, txtLNm.Text.Trim());

                LoadTodayAttendance();

                ShowTemporaryMessage(
                    "اتحط " + count + " طالب غايب.\n" +
                    "اللي يمسح الكيو ار بيتحول حاضر لوحده.",
                    "ابدأ الحصة",
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                ShowTemporaryMessage("خطأ:\n\n" + ex.Message, "ابدأ الحصة", MessageBoxIcon.Error);
            }
        }

        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            try
            {
                if (!dataGridView1.Columns.Contains("StudentID")) return;
                if (!dataGridView1.Columns.Contains("Status")) return;

                object idValue = dataGridView1.Rows[e.RowIndex].Cells["StudentID"].Value;
                if (idValue == null || idValue == DBNull.Value) return;

                int studentId = Convert.ToInt32(idValue);
                string status = Convert.ToString(dataGridView1.Rows[e.RowIndex].Cells["Status"].Value);

                string newStatus = status == "حاضر" ? "غائب" : "حاضر";

                AttendanceFlow.SetStatus(studentId, DateTime.Today, newStatus, txtLNm.Text.Trim());
                LoadTodayAttendance();
            }
            catch (Exception ex)
            {
                ShowTemporaryMessage("مش قادر أعدّل: " + ex.Message, "الحضور", MessageBoxIcon.Error);
            }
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
        }

        private void ApplyModernUi()
        {
            SuspendLayout();

            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = false;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(1050, 680);
            WindowState = FormWindowState.Maximized;
            BackColor = PageBack;
            Font = new Font("Segoe UI", 10F);

            ToolStrip toolbar = tsbRefresh.Owner;

            ToolStripButton tsbStartSession = new ToolStripButton("ابدأ الحصة");
            tsbStartSession.Click += tsbStartSession_Click;
            toolbar.Items.Insert(0, tsbStartSession);

            StyleToolbar(toolbar);

            txtGrade.SelectedIndexChanged += txtGrade_SelectedIndexChanged;

            Control session = BuildSessionCard();
            Control stats = BuildStats();
            Control list = BuildList();

            banner = new Label
            {
                Dock = DockStyle.Top,
                Height = 54,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = true
            };
            ResetBanner();

            Label header = new Label
            {
                Text = "تسجيل الحضور",
                Dock = DockStyle.Top,
                Height = 62,
                Padding = new Padding(20, 0, 20, 0),
                BackColor = Navy,
                ForeColor = Gold,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            // آخر عنصر يضاف هو أول من يأخذ مكانه من أعلى
            Controls.Clear();
            Controls.Add(list);
            Controls.Add(banner);
            Controls.Add(stats);
            Controls.Add(session);
            Controls.Add(toolbar);
            Controls.Add(header);

            ResumeLayout(true);
        }

        private void StyleToolbar(ToolStrip toolbar)
        {
            toolbar.Dock = DockStyle.Top;
            toolbar.GripStyle = ToolStripGripStyle.Hidden;
            toolbar.RenderMode = ToolStripRenderMode.System;
            toolbar.BackColor = Color.White;
            toolbar.Padding = new Padding(14, 6, 14, 6);
            toolbar.ImageScalingSize = new Size(24, 24);

            foreach (ToolStripItem item in toolbar.Items)
            {
                item.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
                item.ForeColor = Navy;
                item.Padding = new Padding(10, 4, 10, 4);
            }
        }

        private Control BuildSessionCard()
        {
            // خانة المجموعة لازم تكون مفتوحة للاختيار
            txtGrade.Enabled = true;
            txtGrade.Visible = true;
            txtGrade.TabStop = true;
            txtGrade.DropDownStyle = ComboBoxStyle.DropDownList;

            TableLayoutPanel table = MakeFields(3);
            AddField(table, "عنوان الحصة", txtLNm, 0);
            AddField(table, "اليوم", txtdayNm, 1);
            AddField(table, "المجموعة", txtGrade, 2);

            panel1.Controls.Clear();
            panel1.Dock = DockStyle.Top;
            panel1.Height = 92;
            panel1.BackColor = Color.White;
            panel1.Padding = new Padding(16, 8, 16, 8);
            panel1.Controls.Add(table);
            return panel1;
        }

        private Control BuildStats()
        {
            TableLayoutPanel table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 112,
                Padding = new Padding(10, 6, 10, 6),
                ColumnCount = 3,
                RowCount = 1
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            table.Controls.Add(MakeCard("حضور اليوم", 24F, out lblPresent), 0, 0);
            table.Controls.Add(MakeCard("المعروض في الجدول", 24F, out lblShown), 1, 0);
            table.Controls.Add(MakeCard("آخر طالب سجل", 16F, out lblLast), 2, 0);
            return table;
        }

        private Control BuildList()
        {
            TableLayoutPanel filters = MakeFields(2);
            filters.Dock = DockStyle.Top;
            filters.Height = 72;
            AddField(filters, "بحث بالاسم أو الكود", txtSearch, 0);
            AddField(filters, "عرض مجموعة", comboBox1, 1);

            DataGridView g = dataGridView1;
            g.Dock = DockStyle.Fill;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AllowUserToResizeRows = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.GridColor = Color.Gainsboro;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 42;
            g.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            g.DefaultCellStyle.Font = new Font("Segoe UI", 11F);
            g.DefaultCellStyle.SelectionBackColor = Gold;
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
            g.AlternatingRowsDefaultCellStyle.BackColor = PageBack;
            g.RowTemplate.Height = 36;
            g.DataBindingComplete += (s, e) => UpdateStats();
            g.CellDoubleClick += dataGridView1_CellDoubleClick;

            Panel gap = new Panel { Dock = DockStyle.Top, Height = 8 };
            Panel panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 6, 16, 12) };
            panel.Controls.Add(g);
            panel.Controls.Add(gap);
            panel.Controls.Add(filters);
            return panel;
        }

        private static TableLayoutPanel MakeFields(int columns)
        {
            TableLayoutPanel table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = columns, RowCount = 2 };
            for (int i = 0; i < columns; i++)
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            return table;
        }

        private static void AddField(TableLayoutPanel table, string caption, Control input, int column)
        {
            Label label = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                ForeColor = Navy,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                TextAlign = ContentAlignment.BottomLeft
            };

            TextBox box = input as TextBox;
            if (box != null) box.Multiline = false;

            input.Font = new Font("Segoe UI", 12F);
            input.BackColor = Color.White;
            input.ForeColor = Color.Black;
            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(8, 3, 8, 3);
            input.TabIndex = column;

            table.Controls.Add(label, column, 0);
            table.Controls.Add(input, column, 1);
        }

        private static Control MakeCard(string caption, float valueSize, out Label value)
        {
            value = new Label
            {
                Text = "—",
                Dock = DockStyle.Fill,
                ForeColor = Gold,
                Font = new Font("Segoe UI", valueSize, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = true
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
