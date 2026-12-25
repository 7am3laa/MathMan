using QRCoder;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MathMan.Classes
{
    internal class DataConn
    {
        public static HttpListener usbServer;
        public static Thread serverThread;
        public static bool serverRunning = false;
        public static DataTable dateTable;
        public static void LangArabic()
        {
            string strLang;
            foreach (InputLanguage Lang in InputLanguage.InstalledInputLanguages)
            {
                strLang = Convert.ToString(Lang.Culture.EnglishName).ToLower();
                if (strLang.Contains("arabic"))
                {
                    InputLanguage.CurrentInputLanguage = Lang;
                    break;
                }
            }
        }
        public static void LangEnglish()
        {
            string strLang;
            foreach (InputLanguage Lang in InputLanguage.InstalledInputLanguages)
            {
                strLang = Convert.ToString(Lang.Culture.EnglishName).ToLower();
                if (strLang.Contains("english"))
                {
                    InputLanguage.CurrentInputLanguage = Lang;
                    break;
                }
            }
        }
        public void StartUsbServer(FrmGetAttend form)
        {
            try
            {
                usbServer = new HttpListener();

                usbServer.Prefixes.Add("http://127.0.0.1:5001/");

                usbServer.Start();

                serverRunning = true;
                // نستخدم الفورم الحقيقية المفتوحة (مش نسخة جديدة مخفية)
                serverThread = new Thread(form.ListenForScanner);
                serverThread.IsBackground = true;
                serverThread.Start();

                MessageBox.Show("تم تشغيل سيرفر استقبال الحضور", "تم الإتصال",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "خطأ في تشغيل السيرفر:\n" + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        public static void StopUsbScanner()
        {
            try
            {
                serverRunning = false;

                if (usbServer != null)
                {
                    if (usbServer.IsListening)
                    {
                        usbServer.Stop();
                    }

                    usbServer.Close();
                    usbServer = null;
                }

                string adbPath = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "Android",
                    "Sdk",
                    "platform-tools",
                    "adb.exe"
                );

                if (File.Exists(adbPath))
                {
                    _ = RunAdbAsync(
     adbPath,
     "reverse --remove tcp:5000"
 );
                }

                serverThread = null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Stop USB Scanner Error: " + ex.Message);
            }
        }

        public static Task<string> RunAdbAsync(string adbPath, string arguments)
        {
            return Task.Run(() =>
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

        public static string RegisterAttendance(string studentCode, string lName, string dayNm, string GroupNm)
        {
            try
            {
                if (!int.TryParse(studentCode.Trim(), out int studentId))
                    return "INVALID_CODE";

                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                {
                    conn.Open();



                    string studentQuery = @"
                SELECT StudentID
                FROM Students
                WHERE StudentID = ?
            ";

                    using (OleDbCommand cmd =
                        new OleDbCommand(studentQuery, conn))
                    {
                        cmd.Parameters.Add("pStudentID", OleDbType.Integer)
                                       .Value = studentId;

                        object result = cmd.ExecuteScalar();

                        if (result == null || result == DBNull.Value)
                            return "NOT_FOUND";

                        studentId = Convert.ToInt32(result);
                    }




                    DateTime now = DateTime.Now;

                    DateTime todayStart = now.Date;
                    DateTime tomorrow = todayStart.AddDays(1);




                    string checkQuery = @"
                SELECT COUNT(*)
                FROM Attendance
                WHERE StudentID = ?
                AND AttendanceDate >= ?
                AND AttendanceDate < ?
            ";

                    using (OleDbCommand cmd =
                        new OleDbCommand(checkQuery, conn))
                    {
                        cmd.Parameters.Add("pStudentID", OleDbType.Integer)
                                       .Value = studentId;

                        cmd.Parameters.Add("pDate1", OleDbType.Date)
                                       .Value = todayStart;

                        cmd.Parameters.Add("pDate2", OleDbType.Date)
                                       .Value = tomorrow;

                        object result = cmd.ExecuteScalar();

                        int count = Convert.ToInt32(result);

                        if (count > 0)
                            return "ALREADY";
                    }


                    string insertQuery = @"
                INSERT INTO Attendance
                (
                    StudentID,
                    AttendanceDate,
                    AttendanceTime,
                    llName,
                    DayName
                    
                )
                VALUES (?, ?, ?, ?, ?)
            ";

                    using (OleDbCommand cmd =
                        new OleDbCommand(insertQuery, conn))
                    {
                        cmd.Parameters.Add("pStudentID", OleDbType.Integer)
                                       .Value = studentId;

                        cmd.Parameters.Add("pAttendanceDate", OleDbType.Date)
                                       .Value = todayStart;

                        cmd.Parameters.Add("pAttendanceTime", OleDbType.Date)
                                       .Value = now;

                        cmd.Parameters.Add("llName", OleDbType.LongVarWChar)
                                      .Value = lName;
                        cmd.Parameters.Add("DayName", OleDbType.LongVarWChar)
                                      .Value = dayNm;


                        cmd.ExecuteNonQuery();
                    }

                    return "SUCCESS";
                }
            }
            catch (Exception ex)
            {
                return "ERROR: " + ex.Message;
            }
        }

        public static DataTable GetTodayAttendance()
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
            Attendance.AttendanceTime
        FROM
            Attendance
            INNER JOIN Students
            ON Attendance.StudentID = Students.StudentID
        WHERE
            Attendance.AttendanceDate >= ?
            AND Attendance.AttendanceDate < ?
        ORDER BY
            Attendance.ID DESC";

                using (OleDbCommand cmd = new OleDbCommand(query, conn))
                {
                    cmd.Parameters.Add("pDate1", OleDbType.Date).Value = DateTime.Today;
                    cmd.Parameters.Add("pDate2", OleDbType.Date).Value = DateTime.Today.AddDays(1);

                    using (OleDbDataAdapter da = new OleDbDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }

            return dt;
        }
        public static int GetStudentsCount()
        {
            string query = "SELECT COUNT(*) FROM Students";

            try
            {
                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                using (OleDbCommand cmd =
                    new OleDbCommand(query, conn))
                {
                    conn.Open();

                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء حساب عدد الطلاب:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return 0;
            }
        }
        public static DataTable GetStudentsReport()
        {
            DataTable dt = new DataTable();

            string query = @"
        SELECT
            StudentID,
            StudentCode,
            StudentName,
            Phone,
            ParentPhone,
            Grade,
            IsActive,
            RegisterDate
        FROM Students
        ORDER BY StudentID DESC";

            try
            {
                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                using (OleDbDataAdapter da =
                    new OleDbDataAdapter(query, conn))
                {
                    da.Fill(dt);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء تحميل بيانات التقرير:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return dt;
        }
        public static DataTable GetStudentsReportON(int studentID)
        {
            DataTable dt = new DataTable();

            string query = @"
        SELECT
            StudentID,
            StudentCode,
            StudentName,
            Phone,
            ParentPhone,
            Grade,
            IsActive,
            RegisterDate
        FROM Students
        WHERE StudentID = ?
        ORDER BY StudentID DESC";

            try
            {
                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                using (OleDbCommand cmd =
                    new OleDbCommand(query, conn))
                using (OleDbDataAdapter da =
                    new OleDbDataAdapter(cmd))
                {
                    cmd.Parameters.Add("pStudentID", OleDbType.Integer)
                                  .Value = studentID;

                    da.Fill(dt);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء تحميل بيانات التقرير:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return dt;
        }
        public static byte[] GenerateQRCode(string text)
        {
            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            using (QRCodeData qrCodeData =
                qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q))
            using (QRCode qrCode = new QRCode(qrCodeData))
            using (Bitmap qrImage = qrCode.GetGraphic(5))
            using (MemoryStream ms = new MemoryStream())
            {
                qrImage.Save(ms, System.Drawing.Imaging.ImageFormat.Png);

                return ms.ToArray();
            }
        }
        public static string GetNextStudentCode()
        {
            string query = @"
        SELECT TOP 1 StudentCode
        FROM Students
        ORDER BY StudentID DESC";

            try
            {
                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                using (OleDbCommand cmd =
                    new OleDbCommand(query, conn))
                {
                    conn.Open();

                    object result = cmd.ExecuteScalar();

                    if (result == null || result == DBNull.Value)
                        return "MTA-0001";

                    string lastCode = result.ToString().Trim();

                    string[] parts = lastCode.Split('-');

                    if (parts.Length != 2)
                        return "MTA-0001";

                    int number = Convert.ToInt32(parts[1]);

                    number++;

                    return $"{parts[0]}-{number:0000}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء إنشاء كود الطالب:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return "MTA-0001";
            }
        }
        public static DataTable GetStudents()
        {
            DataTable dt = new DataTable();

            string query = @"
        SELECT
            StudentID,
            StudentCode,
            StudentName,
            Phone,
            ParentPhone,
            Grade,
            Notes,
            IsActive,
            MonthlyFee,
            RegisterDate
        FROM Students
        ORDER BY StudentID DESC
       ";

            try
            {
                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                using (OleDbDataAdapter da =
                    new OleDbDataAdapter(query, conn))
                {
                    da.Fill(dt);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء تحميل الطلاب:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            return dt;
        }
        public static void LoadStudents(DataGridView dataGridView1)
        {
            try
            {
                dateTable = DataConn.GetStudents();

                dataGridView1.DataSource = dateTable;



                dataGridView1.ReadOnly = true;
                dataGridView1.AllowUserToAddRows = false;
                dataGridView1.AllowUserToDeleteRows = false;
                dataGridView1.AllowUserToResizeRows = false;
                dataGridView1.RowHeadersVisible = false;

                dataGridView1.AutoGenerateColumns = true;

                dataGridView1.SelectionMode =
                    DataGridViewSelectionMode.FullRowSelect;

                dataGridView1.MultiSelect = false;

                dataGridView1.AutoSizeColumnsMode =
                    DataGridViewAutoSizeColumnsMode.AllCells;





                dataGridView1.Font =
                    new Font("Tahoma", 10F, FontStyle.Regular);

                dataGridView1.ColumnHeadersDefaultCellStyle.Font =
                    new Font("Tahoma", 10F, FontStyle.Bold);


                dataGridView1.EnableHeadersVisualStyles = false;

                dataGridView1.ColumnHeadersDefaultCellStyle.BackColor =
                    Color.FromArgb(31, 78, 121);

                dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor =
                    Color.White;

                dataGridView1.ColumnHeadersDefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;

                dataGridView1.DefaultCellStyle.BackColor =
                    Color.White;

                dataGridView1.DefaultCellStyle.ForeColor =
                    Color.FromArgb(40, 40, 40);

                dataGridView1.DefaultCellStyle.SelectionBackColor =
                    Color.FromArgb(91, 155, 213);

                dataGridView1.DefaultCellStyle.SelectionForeColor =
                    Color.White;

                dataGridView1.DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;



                dataGridView1.AlternatingRowsDefaultCellStyle.BackColor =
                    Color.FromArgb(242, 246, 250);



                dataGridView1.CellBorderStyle =
                    DataGridViewCellBorderStyle.SingleHorizontal;

                dataGridView1.GridColor =
                    Color.FromArgb(220, 225, 230);



                if (dataGridView1.Columns.Contains("StudentCode"))
                    dataGridView1.Columns["StudentCode"].HeaderText =
                        "كود الطالب";

                if (dataGridView1.Columns.Contains("StudentName"))
                    dataGridView1.Columns["StudentName"].HeaderText =
                        "اسم الطالب";

                if (dataGridView1.Columns.Contains("Phone"))
                    dataGridView1.Columns["Phone"].HeaderText =
                        "تليفون الطالب";

                if (dataGridView1.Columns.Contains("ParentPhone"))
                    dataGridView1.Columns["ParentPhone"].HeaderText =
                        "تليفون ولي الأمر";

                if (dataGridView1.Columns.Contains("Grade"))
                    dataGridView1.Columns["Grade"].HeaderText =
                        "الصف";

                if (dataGridView1.Columns.Contains("Notes"))
                    dataGridView1.Columns["Notes"].HeaderText =
                        "ملاحظات";

                if (dataGridView1.Columns.Contains("IsActive"))
                    dataGridView1.Columns["IsActive"].HeaderText =
                        "الحالة";

                if (dataGridView1.Columns.Contains("RegisterDate"))
                    dataGridView1.Columns["RegisterDate"].HeaderText =
                        "تاريخ التسجيل";


                if (dataGridView1.Columns.Contains("StudentID"))
                {
                    dataGridView1.Columns["StudentID"].Visible = false;
                }


                if (dataGridView1.Columns.Contains("RegisterDate"))
                {
                    dataGridView1.Columns["RegisterDate"]
                        .DefaultCellStyle.Format = "yyyy-MM-dd HH:mm";
                }


                dataGridView1.ColumnHeadersDefaultCellStyle.WrapMode =
                    DataGridViewTriState.False;

                dataGridView1.DefaultCellStyle.WrapMode =
                    DataGridViewTriState.False;


                if (dataGridView1.Columns.Contains("Notes"))
                {
                    dataGridView1.Columns["Notes"].AutoSizeMode =
                        DataGridViewAutoSizeColumnMode.None;

                    dataGridView1.Columns["Notes"].Width = 300;
                }
                if (dataGridView1.Columns.Contains("StudentName"))
                {
                    dataGridView1.Columns["StudentName"].AutoSizeMode =
                        DataGridViewAutoSizeColumnMode.None;

                    dataGridView1.Columns["StudentName"].Width = 188;
                }


                dataGridView1.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء تحميل الطلاب:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        public static bool AddStudent(string studentCode, string studentName, string Phone, string parentPhone, string Grade, string notes, bool IsActive, decimal monthlyFee)
        {
            string query = @"
        INSERT INTO Students
        (
            StudentCode,
            StudentName,
            Phone,
            ParentPhone,
            Grade,
            Notes,
            IsActive,
            MonthlyFee,
            RegisterDate
        )
        VALUES
        (
            ?,
            ?,
            ?,
            ?,
            ?,
            ?,
            ?,
            ?,
            ?   
        )";

            try
            {
                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                {
                    conn.Open();

                    using (OleDbCommand cmd = new OleDbCommand(query, conn))
                    {
                        cmd.Parameters.Add("@StudentCode", OleDbType.VarWChar).Value = studentCode;
                        cmd.Parameters.Add("@StudentName", OleDbType.VarWChar).Value = studentName;
                        cmd.Parameters.Add("@Phone", OleDbType.VarWChar).Value = Phone;
                        cmd.Parameters.Add("@ParentPhone", OleDbType.VarWChar).Value = parentPhone;
                        cmd.Parameters.Add("@Grade", OleDbType.VarWChar).Value = Grade;
                        cmd.Parameters.Add("@Notes", OleDbType.LongVarWChar).Value = notes;
                        cmd.Parameters.Add("@IsActive", OleDbType.Boolean).Value = IsActive;
                        cmd.Parameters.Add("@MonthlyFee", OleDbType.Currency).Value = monthlyFee;
                        cmd.Parameters.Add("@RegisterDate", OleDbType.Date).Value = DateTime.Now;

                        cmd.ExecuteNonQuery();
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء تسجيل الطالب:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return false;
            }
        }
        public static bool UpdateStudent(int studentID, string studentCode, string studentName, string phone, string parentPhone, string grade, string notes, bool isActive, decimal monthlyFee)
        {
            string query = @"
        UPDATE Students
        SET
            StudentCode = ?,
            StudentName = ?,
            Phone = ?,
            ParentPhone = ?,
            Grade = ?,
            Notes = ?,
            IsActive = ?,
            MonthlyFee = ?
        WHERE StudentID = ?";

            try
            {
                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                using (OleDbCommand cmd =
                    new OleDbCommand(query, conn))
                {
                    cmd.Parameters.Add("StudentCode", OleDbType.VarWChar).Value =
                        studentCode.Trim();

                    cmd.Parameters.Add("StudentName", OleDbType.VarWChar).Value =
                        studentName.Trim();

                    cmd.Parameters.Add("Phone", OleDbType.VarWChar).Value =
                        phone.Trim();

                    cmd.Parameters.Add("ParentPhone", OleDbType.VarWChar).Value =
                        parentPhone.Trim();

                    cmd.Parameters.Add("Grade", OleDbType.VarWChar).Value =
                        grade.Trim();

                    cmd.Parameters.Add("Notes", OleDbType.LongVarWChar).Value =
                        notes.Trim();

                    cmd.Parameters.Add("IsActive", OleDbType.Boolean).Value =
                        isActive;

                    cmd.Parameters.Add("MonthlyFee", OleDbType.Currency).Value =
                        monthlyFee;

                    cmd.Parameters.Add("StudentID", OleDbType.Integer).Value =
                        studentID;

                    conn.Open();

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء تعديل بيانات الطالب:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return false;
            }
        }
        public static bool DeleteStudent(int studentID)
        {
            string query = @"
        DELETE FROM Students
        WHERE StudentID = ?";

            try
            {
                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                using (OleDbCommand cmd =
                    new OleDbCommand(query, conn))
                {
                    cmd.Parameters.Add("StudentID", OleDbType.Integer).Value =
                        studentID;

                    conn.Open();

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء حذف الطالب:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return false;
            }
        }
        public static bool DeleteAllStudent()
        {
            try
            {
                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                {
                    conn.Open();

                    using (OleDbTransaction tran = conn.BeginTransaction())
                    {
                        try
                        {
                            using (OleDbCommand cmdAttendance = new OleDbCommand(
                                "DELETE FROM Attendance", conn, tran))
                            {
                                cmdAttendance.ExecuteNonQuery();
                            }

                            int deletedStudents;
                            using (OleDbCommand cmdStudents = new OleDbCommand(
                                "DELETE FROM Students", conn, tran))
                            {
                                deletedStudents = cmdStudents.ExecuteNonQuery();
                            }

                            tran.Commit();

                            return deletedStudents > 0;
                        }
                        catch
                        {
                            tran.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء حذف الطلاب:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return false;
            }
        }
    }
}
