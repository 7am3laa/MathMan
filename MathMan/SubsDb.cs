using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.IO;

namespace MathMan
{
    public sealed class SubscriptionRow
    {
        public int SubscriptionID;
        public int StudentID;
        public string StudentName = "";
        public string GroupName = "";
        public int Year;
        public int Month;
        public decimal Amount;
        public decimal Discount;
        public decimal Paid;
        public DateTime DueDate;

        public decimal Remaining { get { return Amount - Discount - Paid; } }
        public bool IsPaid { get { return Remaining <= 0; } }

        public string Status
        {
            get
            {
                if (Remaining <= 0) return "مدفوع";
                if (Paid > 0) return "جزئي";
                return "غير مدفوع";
            }
        }
    }

    /// <summary>
    /// كل حاجة الاشتراكات والمدفوعات.
    /// لو أسماء الجداول أو الحقول عندك مختلفة، غيّر الثوابت اللي تحت في المنطقة دي بس.
    /// </summary>
    public static class SubsDb
    {
        // ===================== الأسماء (مطابقة لسكيما MathTeacher.accdb) =====================
        public const string StudentTable = "Students";
        public const string StudentIdCol = "StudentID";
        public const string StudentNameCol = "StudentName";
        public const string StudentActiveCol = "IsActive";

        public const string GroupTable = "Groups";
        public const string GroupIdCol = "ID";
        public const string GroupNameCol = "GroupNm";

        // عضوية الطالب في المجموعة عندك في جدول GroupStudents مش في Students
        public const string GroupStudentsTable = "GroupStudents";
        public const string GroupStudentsGroupCol = "GroupID";
        public const string GroupStudentsStudentCol = "StudentID";
        public const string GroupStudentsActiveCol = "IsActive";
        // ===================================================================================

        /// <summary>مسار ملف الـ Access. حطّه مرة واحدة في بداية البرنامج.</summary>
        public static string DatabasePath;

        private static bool pathResolved;

        /// <summary>لو محدّدتش DatabasePath، بيدوّر على الملف جنب الـ exe.</summary>
        public static string ResolvePath()
        {
            if (!string.IsNullOrEmpty(DatabasePath)) return DatabasePath;

            if (!pathResolved)
            {
                pathResolved = true;
                string dir = AppDomain.CurrentDomain.BaseDirectory;
                string[] candidates = { "MathTeacher.accdb", "MathTeacher.mdb", "LessonDB.accdb", "LessonDB.mdb" };
                foreach (string name in candidates)
                {
                    string candidate = Path.Combine(dir, name);
                    if (File.Exists(candidate)) { DatabasePath = candidate; break; }
                }
            }

            if (string.IsNullOrEmpty(DatabasePath))
                throw new InvalidOperationException("مش لاقي ملف قاعدة البيانات. حدّد SubsDb.DatabasePath في Program.cs.");

            return DatabasePath;
        }

        public static string ConnectionString
        {
            get
            {
                return "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + ResolvePath() +
                       ";Persist Security Info=False;";
            }
        }

        public static OleDbConnection Open()
        {
            OleDbConnection cn = new OleDbConnection(ConnectionString);
            cn.Open();
            return cn;
        }

        // ===================== الجداول =====================

        public static void EnsureSchema()
        {
            using (OleDbConnection cn = Open())
            {
                if (!TableExists(cn, "Subscriptions"))
                {
                    Exec(cn, @"CREATE TABLE [Subscriptions] (
                        [SubscriptionID] COUNTER PRIMARY KEY,
                        [StudentID] LONG,
                        [GroupID] LONG,
                        [SubYear] LONG,
                        [SubMonth] LONG,
                        [Amount] CURRENCY,
                        [Discount] CURRENCY,
                        [DueDate] DATETIME,
                        [Notes] TEXT(255),
                        [CreatedAt] DATETIME)");
                    Exec(cn, "CREATE INDEX idxSubStudent ON [Subscriptions] ([StudentID])");
                    Exec(cn, "CREATE INDEX idxSubMonth ON [Subscriptions] ([SubYear], [SubMonth])");
                }

                if (!TableExists(cn, "Payments"))
                {
                    Exec(cn, @"CREATE TABLE [Payments] (
                        [PaymentID] COUNTER PRIMARY KEY,
                        [SubscriptionID] LONG,
                        [StudentID] LONG,
                        [PaymentDate] DATETIME,
                        [Amount] CURRENCY,
                        [ForMonth] TEXT(20),
                        [Method] TEXT(30),
                        [Notes] TEXT(255))");
                    Exec(cn, "CREATE INDEX idxPaySub ON [Payments] ([SubscriptionID])");
                }

                // سعر الطالب الشهري الافتراضي
                EnsureColumn(cn, StudentTable, "MonthlyFee", "CURRENCY");
            }
        }

        /// <summary>بيضيف عمود لو مش موجود (ALTER TABLE)، ولو موجود بيسيب حاله.</summary>
        private static void EnsureColumn(OleDbConnection cn, string table, string column, string sqlType)
        {
            DataTable schema = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, new object[] { null, null, table, null });
            if (schema != null)
            {
                foreach (DataRow row in schema.Rows)
                {
                    if (string.Equals(Convert.ToString(row["COLUMN_NAME"]), column, StringComparison.OrdinalIgnoreCase))
                        return;
                }
            }

            Exec(cn, "ALTER TABLE [" + table + "] ADD COLUMN [" + column + "] " + sqlType);
        }

        private static void Exec(OleDbConnection cn, string sql)
        {
            try
            {
                using (OleDbCommand cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();
            }
            catch (OleDbException ex)
            {
                if (ex.Message.IndexOf("already exists", StringComparison.OrdinalIgnoreCase) < 0)
                    throw;
            }
        }

        private static bool TableExists(OleDbConnection cn, string name)
        {
            DataTable schema = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
            if (schema == null) return false;
            foreach (DataRow row in schema.Rows)
            {
                if (string.Equals(Convert.ToString(row["TABLE_NAME"]), name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        // ===================== المجموعات =====================

        public static DataTable GetGroups()
        {
            DataTable table = new DataTable();
            using (OleDbConnection cn = Open())
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT [" + GroupIdCol + "] AS GroupID, [" + GroupNameCol + "] AS GroupName FROM [" +
                GroupTable + "]", cn))
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(cmd))
            {
                adapter.Fill(table);
            }

            // GroupNm نوعه MEMO في الأكسس، ومينفعش ORDER BY عليه في SQL
            table.DefaultView.Sort = "GroupName";
            return table.DefaultView.ToTable();
        }

        // ===================== الاستعلام =====================

        /// <summary>
        /// year/month = 0 معناها كل الشهور. groupId = 0 معناها كل المجموعات.
        /// </summary>
        public static List<SubscriptionRow> Query(int year, int month, int groupId, string search, bool onlyDebts)
        {
            List<SubscriptionRow> list = new List<SubscriptionRow>();

            using (OleDbConnection cn = Open())
            {
                List<KeyValuePair<string, object>> args = new List<KeyValuePair<string, object>>();
                string where = " WHERE 1 = 1";

                if (year > 0) { where += " AND [s].[SubYear] = ?"; args.Add(new KeyValuePair<string, object>("?", year)); }
                if (month > 0) { where += " AND [s].[SubMonth] = ?"; args.Add(new KeyValuePair<string, object>("?", month)); }
                if (groupId > 0) { where += " AND [s].[GroupID] = ?"; args.Add(new KeyValuePair<string, object>("?", groupId)); }

                string sql =
                    "SELECT [s].[SubscriptionID], [s].[StudentID], [s].[SubYear], [s].[SubMonth], " +
                    "[s].[Amount], [s].[Discount], [s].[DueDate], " +
                    "[" + StudentNameCol + "] AS StudentName, [" + GroupNameCol + "] AS GroupName " +
                    "FROM ([Subscriptions] AS [s] " +
                    "LEFT JOIN [" + StudentTable + "] AS [st] ON [st].[" + StudentIdCol + "] = [s].[StudentID]) " +
                    "LEFT JOIN [" + GroupTable + "] AS [g] ON [g].[" + GroupIdCol + "] = [s].[GroupID]" +
                    where +
                    " ORDER BY [s].[SubYear] DESC, [s].[SubMonth] DESC, StudentName";

                using (OleDbCommand cmd = new OleDbCommand(sql, cn))
                {
                    foreach (KeyValuePair<string, object> arg in args)
                        cmd.Parameters.Add(arg.Key, OleDbType.Integer).Value = arg.Value;

                    using (OleDbDataReader rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            SubscriptionRow row = new SubscriptionRow();
                            row.SubscriptionID = Convert.ToInt32(rd["SubscriptionID"]);
                            row.StudentID = rd["StudentID"] == DBNull.Value ? 0 : Convert.ToInt32(rd["StudentID"]);
                            row.Year = rd["SubYear"] == DBNull.Value ? 0 : Convert.ToInt32(rd["SubYear"]);
                            row.Month = rd["SubMonth"] == DBNull.Value ? 0 : Convert.ToInt32(rd["SubMonth"]);
                            row.Amount = rd["Amount"] == DBNull.Value ? 0m : Convert.ToDecimal(rd["Amount"]);
                            row.Discount = rd["Discount"] == DBNull.Value ? 0m : Convert.ToDecimal(rd["Discount"]);
                            row.DueDate = rd["DueDate"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(rd["DueDate"]);
                            row.StudentName = rd["StudentName"] == DBNull.Value ? "(طالب محذوف)" : Convert.ToString(rd["StudentName"]);
                            row.GroupName = rd["GroupName"] == DBNull.Value ? "" : Convert.ToString(rd["GroupName"]);
                            list.Add(row);
                        }
                    }
                }

                Dictionary<int, decimal> paid = GetPaidTotals(cn);
                foreach (SubscriptionRow row in list)
                {
                    decimal value;
                    row.Paid = paid.TryGetValue(row.SubscriptionID, out value) ? value : 0m;
                }
            }

            // فلترة الباقي في السي شارب (أسهل وأأمن من SQL)
            List<SubscriptionRow> result = new List<SubscriptionRow>();
            foreach (SubscriptionRow row in list)
            {
                if (onlyDebts && row.Remaining <= 0) continue;
                if (!string.IsNullOrEmpty(search) &&
                    row.StudentName.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 &&
                    row.GroupName.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                result.Add(row);
            }
            return result;
        }

        private static Dictionary<int, decimal> GetPaidTotals(OleDbConnection cn)
        {
            Dictionary<int, decimal> map = new Dictionary<int, decimal>();
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT [SubscriptionID], SUM([Amount]) AS Total FROM [Payments] GROUP BY [SubscriptionID]", cn))
            using (OleDbDataReader rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    int id = Convert.ToInt32(rd["SubscriptionID"]);
                    map[id] = rd["Total"] == DBNull.Value ? 0m : Convert.ToDecimal(rd["Total"]);
                }
            }
            return map;
        }

        // ===================== إنشاء اشتراك =====================

        /// <summary>
        /// بيعمل اشتراك الشهر لكل طالب لسه معندوش اشتراك الشهر ده.
        /// groupId = 0 معناها كل الطلاب النشطين.
        /// سعر كل طالب: MonthlyFee بتاعته لو أكبر من صفر، وإلا المبلغ الافتراضي.
        /// </summary>
        public static int CreateMonth(int groupId, int year, int month, decimal defaultAmount, DateTime dueDate)
        {
            using (OleDbConnection cn = Open())
            {
                List<KeyValuePair<int, decimal>> students = new List<KeyValuePair<int, decimal>>();
                string sql;

                if (groupId > 0)
                {
                    sql = "SELECT [st].[" + StudentIdCol + "], [st].[MonthlyFee] FROM [" + GroupStudentsTable + "] AS [gs] " +
                          "INNER JOIN [" + StudentTable + "] AS [st] ON [st].[" + StudentIdCol + "] = [gs].[" + GroupStudentsStudentCol + "] " +
                          "WHERE [gs].[" + GroupStudentsGroupCol + "] = ? AND ([gs].[" + GroupStudentsActiveCol + "] IS NULL OR [gs].[" +
                          GroupStudentsActiveCol + "] <> False)";
                }
                else
                {
                    sql = "SELECT [" + StudentIdCol + "], [MonthlyFee] FROM [" + StudentTable + "] WHERE ([" + StudentActiveCol +
                          "] IS NULL OR [" + StudentActiveCol + "] <> False)";
                }

                using (OleDbCommand cmd = new OleDbCommand(sql, cn))
                {
                    if (groupId > 0) cmd.Parameters.Add("?", OleDbType.Integer).Value = groupId;
                    using (OleDbDataReader rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            int id = Convert.ToInt32(rd[0]);
                            decimal fee = rd[1] == DBNull.Value ? 0m : Convert.ToDecimal(rd[1]);
                            students.Add(new KeyValuePair<int, decimal>(id, fee));
                        }
                    }
                }

                int created = 0;
                foreach (KeyValuePair<int, decimal> student in students)
                {
                    using (OleDbCommand check = new OleDbCommand(
                        "SELECT COUNT(*) FROM [Subscriptions] WHERE [StudentID] = ? AND [SubYear] = ? AND [SubMonth] = ?", cn))
                    {
                        check.Parameters.Add("?", OleDbType.Integer).Value = student.Key;
                        check.Parameters.Add("?", OleDbType.Integer).Value = year;
                        check.Parameters.Add("?", OleDbType.Integer).Value = month;
                        if (Convert.ToInt32(check.ExecuteScalar()) > 0) continue;
                    }

                    decimal amount = student.Value > 0 ? student.Value : defaultAmount;
                    InsertSubscription(cn, student.Key, groupId, year, month, amount, dueDate);
                    created++;
                }
                return created;
            }
        }

        // ===================== أسعار الطلاب =====================

        public sealed class StudentFee
        {
            public int StudentID;
            public string StudentName = "";
            public string Grade = "";
            public decimal Fee;
        }

        public static List<StudentFee> GetStudentFees(string search)
        {
            List<StudentFee> list = new List<StudentFee>();

            using (OleDbConnection cn = Open())
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT [" + StudentIdCol + "], [" + StudentNameCol + "], [Grade], [MonthlyFee] FROM [" + StudentTable +
                "] WHERE ([" + StudentActiveCol + "] IS NULL OR [" + StudentActiveCol + "] <> False) ORDER BY [" + StudentNameCol + "]", cn))
            using (OleDbDataReader rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    StudentFee fee = new StudentFee();
                    fee.StudentID = Convert.ToInt32(rd[0]);
                    fee.StudentName = rd[1] == DBNull.Value ? "" : Convert.ToString(rd[1]);
                    fee.Grade = rd[2] == DBNull.Value ? "" : Convert.ToString(rd[2]);
                    fee.Fee = rd[3] == DBNull.Value ? 0m : Convert.ToDecimal(rd[3]);

                    if (!string.IsNullOrEmpty(search) &&
                        fee.StudentName.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0 &&
                        fee.Grade.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;

                    list.Add(fee);
                }
            }
            return list;
        }

        public static void SetStudentFee(int studentId, decimal fee)
        {
            using (OleDbConnection cn = Open())
            using (OleDbCommand cmd = new OleDbCommand(
                "UPDATE [" + StudentTable + "] SET [MonthlyFee] = ? WHERE [" + StudentIdCol + "] = ?", cn))
            {
                cmd.Parameters.Add("?", OleDbType.Currency).Value = fee;
                cmd.Parameters.Add("?", OleDbType.Integer).Value = studentId;
                cmd.ExecuteNonQuery();
            }
        }

        public static void CreateForStudent(int studentId, int groupId, int year, int month, decimal amount, DateTime dueDate)
        {
            using (OleDbConnection cn = Open())
                InsertSubscription(cn, studentId, groupId, year, month, amount, dueDate);
        }

        private static void InsertSubscription(OleDbConnection cn, int studentId, int groupId, int year, int month, decimal amount, DateTime dueDate)
        {
            using (OleDbCommand cmd = new OleDbCommand(
                "INSERT INTO [Subscriptions] ([StudentID], [GroupID], [SubYear], [SubMonth], [Amount], [Discount], [DueDate], [CreatedAt]) " +
                "VALUES (?, ?, ?, ?, ?, 0, ?, ?)", cn))
            {
                cmd.Parameters.Add("?", OleDbType.Integer).Value = studentId;
                cmd.Parameters.Add("?", OleDbType.Integer).Value = groupId;
                cmd.Parameters.Add("?", OleDbType.Integer).Value = year;
                cmd.Parameters.Add("?", OleDbType.Integer).Value = month;
                cmd.Parameters.Add("?", OleDbType.Currency).Value = amount;
                cmd.Parameters.Add("?", OleDbType.Date).Value = dueDate;
                cmd.Parameters.Add("?", OleDbType.Date).Value = DateTime.Now;
                cmd.ExecuteNonQuery();
            }
        }

        public static void UpdateSubscription(int subscriptionId, decimal amount, decimal discount, DateTime dueDate, string notes)
        {
            using (OleDbConnection cn = Open())
            using (OleDbCommand cmd = new OleDbCommand(
                "UPDATE [Subscriptions] SET [Amount] = ?, [Discount] = ?, [DueDate] = ?, [Notes] = ? WHERE [SubscriptionID] = ?", cn))
            {
                cmd.Parameters.Add("?", OleDbType.Currency).Value = amount;
                cmd.Parameters.Add("?", OleDbType.Currency).Value = discount;
                cmd.Parameters.Add("?", OleDbType.Date).Value = dueDate;
                cmd.Parameters.Add("?", OleDbType.VarWChar).Value = notes ?? "";
                cmd.Parameters.Add("?", OleDbType.Integer).Value = subscriptionId;
                cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteSubscription(int subscriptionId)
        {
            using (OleDbConnection cn = Open())
            {
                using (OleDbCommand check = new OleDbCommand("SELECT COUNT(*) FROM [Payments] WHERE [SubscriptionID] = ?", cn))
                {
                    check.Parameters.Add("?", OleDbType.Integer).Value = subscriptionId;
                    if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                        throw new InvalidOperationException("مينفعش تحذف اشتراك عليه مدفوعات. امسح الدفعة الأول.");
                }

                using (OleDbCommand cmd = new OleDbCommand("DELETE FROM [Subscriptions] WHERE [SubscriptionID] = ?", cn))
                {
                    cmd.Parameters.Add("?", OleDbType.Integer).Value = subscriptionId;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ===================== الدفعات =====================

        /// <summary>بيسجل دفعة على اشتراك ويرجّع رقم الإيصال.</summary>
        public static string AddPayment(SubscriptionRow row, decimal amount, string method, string notes)
        {
            using (OleDbConnection cn = Open())
            {
                using (OleDbCommand cmd = new OleDbCommand(
                    "INSERT INTO [Payments] ([SubscriptionID], [StudentID], [PaymentDate], [Amount], [ForMonth], [Method], [Notes]) " +
                    "VALUES (?, ?, ?, ?, ?, ?, ?)", cn))
                {
                    cmd.Parameters.Add("?", OleDbType.Integer).Value = row.SubscriptionID;
                    cmd.Parameters.Add("?", OleDbType.Integer).Value = row.StudentID;
                    cmd.Parameters.Add("?", OleDbType.Date).Value = DateTime.Now;
                    cmd.Parameters.Add("?", OleDbType.Currency).Value = amount;
                    cmd.Parameters.Add("?", OleDbType.VarWChar).Value = ForMonthKey(row.Year, row.Month);
                    cmd.Parameters.Add("?", OleDbType.VarWChar).Value = method ?? "كاش";
                    cmd.Parameters.Add("?", OleDbType.VarWChar).Value = notes ?? "";
                    cmd.ExecuteNonQuery();
                }

                using (OleDbCommand id = new OleDbCommand("SELECT @@IDENTITY", cn))
                    return ReceiptNumber(Convert.ToInt32(id.ExecuteScalar()));
            }
        }

        /// <summary>مفتاح الشهر بصيغة yyyy-MM، أسهل في الترتيب من اسم الشهر.</summary>
        private static string ForMonthKey(int year, int month)
        {
            return year.ToString("0000") + "-" + month.ToString("00");
        }

        private static string ReceiptNumber(int paymentId)
        {
            return "R" + paymentId.ToString("000000");
        }

        public static DataTable GetPayments(int subscriptionId)
        {
            DataTable table = new DataTable();
            using (OleDbConnection cn = Open())
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT [PaymentID], [Amount], [PaymentDate], [Method], [Notes] FROM [Payments] " +
                "WHERE [SubscriptionID] = ? ORDER BY [PaymentDate]", cn))
            {
                cmd.Parameters.Add("?", OleDbType.Integer).Value = subscriptionId;
                using (OleDbDataAdapter adapter = new OleDbDataAdapter(cmd))
                    adapter.Fill(table);
            }
            return table;
        }

        // ===================== الإجماليات =====================

        /// <summary>بيرجّع: المتوقع، المدفوع، المتبقي.</summary>
        public static decimal[] Totals(int year, int month)
        {
            List<SubscriptionRow> rows = Query(year, month, 0, null, false);

            decimal expected = 0m, paid = 0m, remaining = 0m;
            foreach (SubscriptionRow row in rows)
            {
                expected += row.Amount - row.Discount;
                paid += row.Paid;
                remaining += row.Remaining;
            }
            return new[] { expected, paid, remaining };
        }


        // ===================== جهات الاتصال والحضور (لرسائل ولي الأمر) =====================

        public sealed class StudentContact
        {
            public int StudentID;
            public string StudentName = "";
            public string ParentPhone = "";
            public string Phone = "";
        }

        public static List<StudentContact> GetStudentContacts()
        {
            List<StudentContact> list = new List<StudentContact>();

            using (OleDbConnection cn = Open())
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT [" + StudentIdCol + "], [" + StudentNameCol + "], [ParentPhone], [Phone] FROM [" + StudentTable +
                "] WHERE ([" + StudentActiveCol + "] IS NULL OR [" + StudentActiveCol + "] <> False)", cn))
            using (OleDbDataReader rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    StudentContact contact = new StudentContact();
                    contact.StudentID = Convert.ToInt32(rd[0]);
                    contact.StudentName = rd[1] == DBNull.Value ? "" : Convert.ToString(rd[1]);
                    contact.ParentPhone = rd[2] == DBNull.Value ? "" : Convert.ToString(rd[2]);
                    contact.Phone = rd[3] == DBNull.Value ? "" : Convert.ToString(rd[3]);
                    list.Add(contact);
                }
            }
            return list;
        }

        /// <summary>أرقام الطلاب اللي اتسجل حضورهم في يوم معيّن.</summary>
        public static List<int> GetPresentStudentIds(DateTime day)
        {
            List<int> list = new List<int>();

            using (OleDbConnection cn = Open())
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT DISTINCT [StudentID] FROM [Attendance] WHERE [AttendanceDate] >= ? AND [AttendanceDate] < ?", cn))
            {
                cmd.Parameters.Add("?", OleDbType.Date).Value = day.Date;
                cmd.Parameters.Add("?", OleDbType.Date).Value = day.Date.AddDays(1);

                try
                {
                    using (OleDbDataReader rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            if (rd[0] != DBNull.Value) list.Add(Convert.ToInt32(rd[0]));
                        }
                    }
                }
                catch
                {
                    // لو جدول الحضور لسه مش مستخدم، بنرجّع فاضي
                }
            }
            return list;
        }

        // ===================== الامتحانات (لرسائل الدرجات) =====================

        public sealed class ExamInfo
        {
            public int ExamID;
            public string ExamName = "";
            public DateTime ExamDate;
            public decimal MaxDegree;
        }

        public static List<ExamInfo> GetExams()
        {
            List<ExamInfo> list = new List<ExamInfo>();

            using (OleDbConnection cn = Open())
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT [ExamID], [ExamName], [ExamDate], [MaxDegree] FROM [Exams]", cn))
            using (OleDbDataReader rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    ExamInfo exam = new ExamInfo();
                    exam.ExamID = Convert.ToInt32(rd[0]);
                    exam.ExamName = rd[1] == DBNull.Value ? "" : Convert.ToString(rd[1]);
                    exam.ExamDate = rd[2] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(rd[2]);
                    exam.MaxDegree = rd[3] == DBNull.Value ? 0m : Convert.ToDecimal(rd[3]);
                    list.Add(exam);
                }
            }

            list.Sort(delegate(ExamInfo a, ExamInfo b) { return b.ExamDate.CompareTo(a.ExamDate); });
            return list;
        }

        public static Dictionary<int, decimal> GetExamDegrees(int examId)
        {
            Dictionary<int, decimal> map = new Dictionary<int, decimal>();

            using (OleDbConnection cn = Open())
            using (OleDbCommand cmd = new OleDbCommand(
                "SELECT [StudentID], [Degree] FROM [ExamResults] WHERE [ExamID] = ?", cn))
            {
                cmd.Parameters.Add("?", OleDbType.Integer).Value = examId;
                using (OleDbDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        if (rd[0] == DBNull.Value) continue;
                        map[Convert.ToInt32(rd[0])] = rd[1] == DBNull.Value ? 0m : Convert.ToDecimal(rd[1]);
                    }
                }
            }
            return map;
        }

        // ===================== مساعدات =====================

        public static readonly string[] MonthNames =
        {
            "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
            "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"
        };

        public static string MonthLabel(int month)
        {
            if (month < 1 || month > 12) return "";
            return MonthNames[month - 1];
        }

        public static DateTime DefaultDueDate(int year, int month)
        {
            int day = Math.Min(10, DateTime.DaysInMonth(year, month));
            return new DateTime(year, month, day);
        }
    }
}
