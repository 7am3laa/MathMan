using System;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Windows.Forms;

namespace MathMan.Classes
{
    internal static class db
    {
        public static string DatabasePath
        {
            get
            {
                return Path.Combine(
                    Application.StartupPath,
                    "MathTeacher.accdb");
            }
        }

        public static string ConnectionString
        {
            get
            {
                return
                    $@"Provider=Microsoft.ACE.OLEDB.12.0;
                       Data Source={DatabasePath};
                       Persist Security Info=False;";
            }
        }

        public static void Initialize()
        {
            try
            {
                if (!File.Exists(DatabasePath))
                {
                    MessageBox.Show(
                        "ملف قاعدة البيانات غير موجود:\n\n" +
                        DatabasePath +
                        "\n\nضع MathTeacher.accdb بجانب ملف البرنامج.",
                        "خطأ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    return;
                }

                MessageBox.Show(
                    "قاعدة البيانات المستخدمة هي:\n\n" +
                    DatabasePath,
                    "Database Path",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                using (OleDbConnection conn =
                       new OleDbConnection(ConnectionString))
                {
                    conn.Open();

                    CreateStudents(conn);
                    CreateGroups(conn);
                    CreateGroupStudents(conn);
                    CreateLessons(conn);
                    CreateAttendanceSessions(conn);
                    CreateAttendance(conn);
                    CreatePayments(conn);
                    CreateExams(conn);
                    CreateExamResults(conn);
                    CreateExpenses(conn);
                }

                MessageBox.Show(
                    "تم إنشاء وتجهيز جميع الجداول بنجاح.",
                    "نجاح",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء إنشاء قاعدة البيانات:\n\n" +
                    ex.Message +
                    "\n\nالمسار:\n" +
                    DatabasePath,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }



        private static void Execute(
            OleDbConnection conn,
            string sql)
        {
            using (OleDbCommand cmd =
                   new OleDbCommand(sql, conn))
            {
                cmd.ExecuteNonQuery();
            }
        }


        private static bool TableExists(
            OleDbConnection conn,
            string tableName)
        {
            DataTable schema =
                conn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[]
                    {
                        null,
                        null,
                        tableName,
                        "TABLE"
                    });

            return schema != null &&
                   schema.Rows.Count > 0;
        }


        private static void CreateStudents(
            OleDbConnection conn)
        {
            if (TableExists(conn, "Students"))
                return;

            Execute(conn, @"
                CREATE TABLE Students
                (
                    StudentID AUTOINCREMENT PRIMARY KEY,
                    StudentCode TEXT(20),
                    StudentName TEXT(100) NOT NULL,
                    Phone TEXT(30),
                    ParentPhone TEXT(30),
                    School TEXT(100),
                    Grade TEXT(50),
                    Notes LONGTEXT,
                    IsActive YESNO,
                    RegisterDate DATETIME
                )");
        }


        private static void CreateGroups(
            OleDbConnection conn)
        {
            if (TableExists(conn, "Groups"))
                return;

            Execute(conn, @"
                CREATE TABLE Groups
                (
                    GroupID AUTOINCREMENT PRIMARY KEY,
                    GroupName TEXT(100) NOT NULL,
                    Grade TEXT(50),
                    Day1 TEXT(20),
                    Day2 TEXT(20),
                    StartTime DATETIME,
                    MonthlyFee CURRENCY,
                    Notes LONGTEXT,
                    IsActive YESNO
                )");
        }


        private static void CreateGroupStudents(
            OleDbConnection conn)
        {
            if (TableExists(conn, "GroupStudents"))
                return;

            Execute(conn, @"
                CREATE TABLE GroupStudents
                (
                    GroupStudentID AUTOINCREMENT PRIMARY KEY,
                    GroupID LONG NOT NULL,
                    StudentID LONG NOT NULL,
                    JoinDate DATETIME,
                    LeaveDate DATETIME,
                    IsActive YESNO
                )");
        }


        private static void CreateLessons(
            OleDbConnection conn)
        {
            if (TableExists(conn, "Lessons"))
                return;

            Execute(conn, @"
                CREATE TABLE Lessons
                (
                    LessonID AUTOINCREMENT PRIMARY KEY,
                    LessonName TEXT(150) NOT NULL,
                    UnitName TEXT(100),
                    Description LONGTEXT,
                    Notes LONGTEXT
                )");
        }



        private static void CreateAttendanceSessions(
            OleDbConnection conn)
        {
            if (TableExists(conn, "AttendanceSessions"))
                return;

            Execute(conn, @"
                CREATE TABLE AttendanceSessions
                (
                    SessionID AUTOINCREMENT PRIMARY KEY,
                    GroupID LONG NOT NULL,
                    SessionDate DATETIME NOT NULL,
                    LessonID LONG,
                    Notes LONGTEXT
                )");
        }



        private static void CreateAttendance(
            OleDbConnection conn)
        {
            if (TableExists(conn, "Attendance"))
                return;

            Execute(conn, @"
                CREATE TABLE Attendance
                (
                    AttendanceID AUTOINCREMENT PRIMARY KEY,
                    SessionID LONG NOT NULL,
                    StudentID LONG NOT NULL,
                    Status TEXT(20) NOT NULL,
                    Notes TEXT(255)
                )");
        }



        private static void CreatePayments(
            OleDbConnection conn)
        {
            if (TableExists(conn, "Payments"))
                return;

            Execute(conn, @"
                CREATE TABLE Payments
                (
                    PaymentID AUTOINCREMENT PRIMARY KEY,
                    StudentID LONG NOT NULL,
                    PaymentDate DATETIME NOT NULL,
                    Amount CURRENCY NOT NULL,
                    ForMonth TEXT(20),
                    Notes LONGTEXT
                )");
        }

        private static void CreateExams(
            OleDbConnection conn)
        {
            if (TableExists(conn, "Exams"))
                return;

            Execute(conn, @"
                CREATE TABLE Exams
                (
                    ExamID AUTOINCREMENT PRIMARY KEY,
                    GroupID LONG NOT NULL,
                    ExamName TEXT(150) NOT NULL,
                    ExamDate DATETIME NOT NULL,
                    MaxDegree DOUBLE,
                    Notes LONGTEXT
                )");
        }


        private static void CreateExamResults(
            OleDbConnection conn)
        {
            if (TableExists(conn, "ExamResults"))
                return;

            Execute(conn, @"
                CREATE TABLE ExamResults
                (
                    ResultID AUTOINCREMENT PRIMARY KEY,
                    ExamID LONG NOT NULL,
                    StudentID LONG NOT NULL,
                    Degree DOUBLE NOT NULL,
                    Notes TEXT(255)
                )");
        }



        private static void CreateExpenses(
            OleDbConnection conn)
        {
            if (TableExists(conn, "Expenses"))
                return;

            Execute(conn, @"
                CREATE TABLE Expenses
                (
                    ExpenseID AUTOINCREMENT PRIMARY KEY,
                    ExpenseDate DATETIME NOT NULL,
                    ExpenseType TEXT(100),
                    Amount CURRENCY NOT NULL,
                    Notes LONGTEXT
                )");
        }
    }
}