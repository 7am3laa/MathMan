using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using MathMan.Classes;

namespace MathMan
{
    /// <summary>
    /// نظام الحضور بالعكس: أول ما تبدأ الحصة كل الجروب بيتحط غايب،
    /// وكل واحد يمسح الكيو ار بيتحوّل حاضر. آخر الحصة اللي فاضل غايب هو اللي غاب فعلاً.
    /// </summary>
    public static class AttendanceFlow
    {
        public const string Present = "حاضر";
        public const string Absent = "غائب";
        public const string Late = "حاضر متأخر";

        // نفس الاتصال اللي البرنامج بيستخدمه
        private static string ConnectionString
        {
            get { return db.ConnectionString; }
        }

        // ============ تجهيز عمود الحالة ============

        private static bool schemaReady = false;

        private static void EnsureSchema()
        {
            if (schemaReady) return;

            EnsureStatusColumn();
            schemaReady = true;
        }

        public static void EnsureStatusColumn()
        {
            using (OleDbConnection cn = new OleDbConnection(ConnectionString))
            {
                cn.Open();

                DataTable cols = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns,
                    new object[] { null, null, "Attendance", null });

                foreach (DataRow row in cols.Rows)
                    if (string.Equals(Convert.ToString(row["COLUMN_NAME"]), "Status", StringComparison.OrdinalIgnoreCase))
                        return;

                using (OleDbCommand cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "ALTER TABLE Attendance ADD COLUMN [Status] TEXT(20)";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ============ طلاب الجروب ============

        public static DataTable GetRoster(int groupId)
        {
            DataTable roster = new DataTable();

            using (OleDbConnection cn = new OleDbConnection(ConnectionString))
            using (OleDbCommand cmd = cn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT s.StudentID, s.StudentCode, s.StudentName, s.Grade, s.ParentPhone, " +
                    "gs.IsActive AS GActive, s.IsActive AS SActive " +
                    "FROM Students s INNER JOIN GroupStudents gs ON gs.StudentID = s.StudentID " +
                    "WHERE gs.GroupID = ? ORDER BY s.StudentName";

                cmd.Parameters.Add("?", OleDbType.Integer).Value = groupId;

                using (OleDbDataAdapter adapter = new OleDbDataAdapter(cmd))
                    adapter.Fill(roster);
            }

            roster.DefaultView.RowFilter = "GActive = True AND SActive = True";
            return roster.DefaultView.ToTable();
        }

        // ============ بدء الحصة ============

        /// <summary>بيحط كل طلاب الجروب غايبين. بيرجع عدد اللي اتسجلوا.</summary>
        public static int StartSession(int groupId, DateTime date, string lessonName)
        {
            EnsureSchema();

            DataTable roster = GetRoster(groupId);
            HashSet<int> existing = GetRowsToday(date);
            string dayName = date.ToString("dddd", new CultureInfo("ar-EG"));

            int seeded = 0;

            using (OleDbConnection cn = new OleDbConnection(ConnectionString))
            {
                cn.Open();

                foreach (DataRow row in roster.Rows)
                {
                    int studentId = Convert.ToInt32(row["StudentID"]);

                    // اللي اتمسح قبل كده مايتلمسش
                    if (existing.Contains(studentId)) continue;

                    using (OleDbCommand ins = cn.CreateCommand())
                    {
                        ins.CommandText =
                            "INSERT INTO Attendance (StudentID, DayName, AttendanceDate, AttendanceTime, llName, [Status]) " +
                            "VALUES (?, ?, ?, ?, ?, ?)";

                        ins.Parameters.Add("?", OleDbType.Integer).Value = studentId;
                        ins.Parameters.Add("?", OleDbType.VarWChar, 50).Value = dayName;
                        ins.Parameters.Add("?", OleDbType.Date).Value = date.Date;
                        ins.Parameters.Add("?", OleDbType.Date).Value = date.Date;
                        ins.Parameters.Add("?", OleDbType.VarWChar, 255).Value = lessonName == null ? "" : lessonName;
                        ins.Parameters.Add("?", OleDbType.VarWChar, 20).Value = Absent;
                        ins.ExecuteNonQuery();

                        seeded++;
                    }
                }
            }

            return seeded;
        }

        private static HashSet<int> GetRowsToday(DateTime date)
        {
            HashSet<int> ids = new HashSet<int>();

            using (OleDbConnection cn = new OleDbConnection(ConnectionString))
            using (OleDbCommand cmd = cn.CreateCommand())
            {
                cn.Open();

                cmd.CommandText =
                    "SELECT StudentID FROM Attendance WHERE AttendanceDate >= ? AND AttendanceDate < ?";

                cmd.Parameters.Add("?", OleDbType.Date).Value = date.Date;
                cmd.Parameters.Add("?", OleDbType.Date).Value = date.Date.AddDays(1);

                using (OleDbDataReader reader = cmd.ExecuteReader())
                    while (reader.Read())
                        ids.Add(Convert.ToInt32(reader["StudentID"]));
            }

            return ids;
        }

        // ============ المسح ============

        /// <summary>
        /// بديل DataConn.RegisterAttendance. بيرجع SUCCESS / ALREADY / NOT_FOUND / EMPTY
        /// أو رسالة عربية لو الطالب مش في الجروب.
        /// </summary>
        public static string Scan(string studentCode, int groupId, DateTime date, string lessonName)
        {
            if (string.IsNullOrEmpty(studentCode)) return "EMPTY";

            EnsureSchema();

            string scanned = studentCode.Trim();

            int studentId;
            string studentName;

            using (OleDbConnection cn = new OleDbConnection(ConnectionString))
            {
                cn.Open();

                // الكيو ار فيه رقم الطالب، ولو حد كتب الكود بنص MTA-0001 بنقبله كمان
                int parsedId;
                bool byId = int.TryParse(scanned, out parsedId);

                using (OleDbCommand find = cn.CreateCommand())
                {
                    if (byId)
                    {
                        find.CommandText = "SELECT StudentID, StudentName FROM Students WHERE StudentID = ?";
                        find.Parameters.Add("?", OleDbType.Integer).Value = parsedId;
                    }
                    else
                    {
                        find.CommandText = "SELECT StudentID, StudentName FROM Students WHERE StudentCode = ?";
                        find.Parameters.Add("?", OleDbType.VarWChar, 50).Value = scanned;
                    }

                    using (OleDbDataReader reader = find.ExecuteReader())
                    {
                        if (!reader.Read()) return "NOT_FOUND";
                        studentId = Convert.ToInt32(reader["StudentID"]);
                        studentName = Convert.ToString(reader["StudentName"]);
                    }
                }

                // لازم يكون في الجروب المختار (لو فيه جروب مختار)
                if (groupId > 0)
                {
                    using (OleDbCommand inGroup = cn.CreateCommand())
                    {
                        inGroup.CommandText =
                            "SELECT COUNT(*) FROM GroupStudents WHERE GroupID = ? AND StudentID = ? AND IsActive <> False";

                        inGroup.Parameters.Add("?", OleDbType.Integer).Value = groupId;
                        inGroup.Parameters.Add("?", OleDbType.Integer).Value = studentId;

                        object count = inGroup.ExecuteScalar();

                        if (count == null || count == DBNull.Value || Convert.ToInt32(count) == 0)
                            return "الطالب " + studentName + " مش في الجروب ده";
                    }
                }

                string status = null;
                int rowId = 0;

                using (OleDbCommand find = cn.CreateCommand())
                {
                    find.CommandText =
                        "SELECT ID, [Status] FROM Attendance WHERE StudentID = ? AND AttendanceDate >= ? AND AttendanceDate < ?";

                    find.Parameters.Add("?", OleDbType.Integer).Value = studentId;
                    find.Parameters.Add("?", OleDbType.Date).Value = date.Date;
                    find.Parameters.Add("?", OleDbType.Date).Value = date.Date.AddDays(1);

                    using (OleDbDataReader reader = find.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            rowId = Convert.ToInt32(reader["ID"]);
                            if (reader["Status"] != DBNull.Value)
                                status = Convert.ToString(reader["Status"]);
                        }
                    }
                }

                if (rowId == 0)
                {
                    string dayName = date.ToString("dddd", new CultureInfo("ar-EG"));

                    using (OleDbCommand ins = cn.CreateCommand())
                    {
                        ins.CommandText =
                            "INSERT INTO Attendance (StudentID, DayName, AttendanceDate, AttendanceTime, llName, [Status]) " +
                            "VALUES (?, ?, ?, ?, ?, ?)";

                        ins.Parameters.Add("?", OleDbType.Integer).Value = studentId;
                        ins.Parameters.Add("?", OleDbType.VarWChar, 50).Value = dayName;
                        ins.Parameters.Add("?", OleDbType.Date).Value = date.Date;
                        ins.Parameters.Add("?", OleDbType.Date).Value = DateTime.Now;
                        ins.Parameters.Add("?", OleDbType.VarWChar, 255).Value = lessonName == null ? "" : lessonName;
                        ins.Parameters.Add("?", OleDbType.VarWChar, 20).Value = Present;
                        ins.ExecuteNonQuery();
                    }

                    return "SUCCESS";
                }

                if (status == Present)
                    return "ALREADY";

                // كان غايب، اتحوّل حاضر
                using (OleDbCommand upd = cn.CreateCommand())
                {
                    upd.CommandText = "UPDATE Attendance SET AttendanceTime = ?, [Status] = ? WHERE ID = ?";

                    upd.Parameters.Add("?", OleDbType.Date).Value = DateTime.Now;
                    upd.Parameters.Add("?", OleDbType.VarWChar, 20).Value = Present;
                    upd.Parameters.Add("?", OleDbType.Integer).Value = rowId;
                    upd.ExecuteNonQuery();
                }

                return "SUCCESS";
            }
        }

        // ============ تعديل يدوي ============

        public static void SetStatus(int studentId, DateTime date, string status, string lessonName)
        {
            EnsureSchema();

            using (OleDbConnection cn = new OleDbConnection(ConnectionString))
            {
                cn.Open();

                using (OleDbCommand upd = cn.CreateCommand())
                {
                    upd.CommandText =
                        "UPDATE Attendance SET [Status] = ?, AttendanceTime = ? " +
                        "WHERE StudentID = ? AND AttendanceDate >= ? AND AttendanceDate < ?";

                    upd.Parameters.Add("?", OleDbType.VarWChar, 20).Value = status;
                    upd.Parameters.Add("?", OleDbType.Date).Value =
                        (status == Present || status == Late) ? (object)DateTime.Now : (object)date.Date;
                    upd.Parameters.Add("?", OleDbType.Integer).Value = studentId;
                    upd.Parameters.Add("?", OleDbType.Date).Value = date.Date;
                    upd.Parameters.Add("?", OleDbType.Date).Value = date.Date.AddDays(1);

                    if (upd.ExecuteNonQuery() > 0) return;
                }

                string dayName = date.ToString("dddd", new CultureInfo("ar-EG"));

                using (OleDbCommand ins = cn.CreateCommand())
                {
                    ins.CommandText =
                        "INSERT INTO Attendance (StudentID, DayName, AttendanceDate, AttendanceTime, llName, [Status]) " +
                        "VALUES (?, ?, ?, ?, ?, ?)";

                    ins.Parameters.Add("?", OleDbType.Integer).Value = studentId;
                    ins.Parameters.Add("?", OleDbType.VarWChar, 50).Value = dayName;
                    ins.Parameters.Add("?", OleDbType.Date).Value = date.Date;
                    ins.Parameters.Add("?", OleDbType.Date).Value =
                        (status == Present || status == Late) ? (object)DateTime.Now : (object)date.Date;
                    ins.Parameters.Add("?", OleDbType.VarWChar, 255).Value = lessonName == null ? "" : lessonName;
                    ins.Parameters.Add("?", OleDbType.VarWChar, 20).Value = status;
                    ins.ExecuteNonQuery();
                }
            }
        }

        // ============ عرض يوم الجروب ============

        /// <summary>كل طلاب الجروب بحالتهم النهاردة.</summary>
        public static DataTable GetGroupDay(int groupId, DateTime date)
        {
            EnsureSchema();

            DataTable roster = GetRoster(groupId);
            DataTable result = new DataTable();

            result.Columns.Add("ID", typeof(int));
            result.Columns.Add("StudentID", typeof(int));
            result.Columns.Add("StudentCode", typeof(string));
            result.Columns.Add("StudentName", typeof(string));
            result.Columns.Add("Grade", typeof(string));
            result.Columns.Add("ParentPhone", typeof(string));
            result.Columns.Add("AttendanceDate", typeof(DateTime));
            result.Columns.Add("AttendanceTime", typeof(DateTime));
            result.Columns.Add("Status", typeof(string));

            Dictionary<int, DataRow> today = new Dictionary<int, DataRow>();

            using (OleDbConnection cn = new OleDbConnection(ConnectionString))
            using (OleDbCommand cmd = cn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT ID, StudentID, AttendanceDate, AttendanceTime, [Status] FROM Attendance " +
                    "WHERE AttendanceDate >= ? AND AttendanceDate < ?";

                cmd.Parameters.Add("?", OleDbType.Date).Value = date.Date;
                cmd.Parameters.Add("?", OleDbType.Date).Value = date.Date.AddDays(1);

                using (OleDbDataAdapter adapter = new OleDbDataAdapter(cmd))
                {
                    DataTable rows = new DataTable();
                    adapter.Fill(rows);

                    foreach (DataRow row in rows.Rows)
                        today[Convert.ToInt32(row["StudentID"])] = row;
                }
            }

            foreach (DataRow student in roster.Rows)
            {
                int studentId = Convert.ToInt32(student["StudentID"]);
                DataRow saved;
                today.TryGetValue(studentId, out saved);

                DataRow added = result.NewRow();
                added["StudentID"] = studentId;
                added["StudentCode"] = Convert.ToString(student["StudentCode"]);
                added["StudentName"] = Convert.ToString(student["StudentName"]);
                added["Grade"] = Convert.ToString(student["Grade"]);
                added["ParentPhone"] = Convert.ToString(student["ParentPhone"]);

                if (saved == null)
                {
                    added["ID"] = 0;
                    added["Status"] = Absent;
                }
                else
                {
                    added["ID"] = Convert.ToInt32(saved["ID"]);

                    string status = saved["Status"] == DBNull.Value ? "" : Convert.ToString(saved["Status"]);
                    if (string.IsNullOrEmpty(status)) status = Present;
                    added["Status"] = status;

                    if (saved["AttendanceDate"] != DBNull.Value)
                        added["AttendanceDate"] = Convert.ToDateTime(saved["AttendanceDate"]);
                    if (saved["AttendanceTime"] != DBNull.Value &&
                        (status == Present || status == Late))
                        added["AttendanceTime"] = Convert.ToDateTime(saved["AttendanceTime"]);
                }

                result.Rows.Add(added);
            }

            // الحاضر فوق، وبعدهم الغايب، وكل واحد بالاسم
            List<DataRow> ordered = new List<DataRow>();
            foreach (DataRow row in result.Rows)
                ordered.Add(row);

            ordered.Sort(delegate(DataRow a, DataRow b)
            {
                int pa = IsPresent(Convert.ToString(a["Status"])) ? 0 : 1;
                int pb = IsPresent(Convert.ToString(b["Status"])) ? 0 : 1;

                if (pa != pb) return pa - pb;

                return string.Compare(Convert.ToString(a["StudentName"]),
                                      Convert.ToString(b["StudentName"]),
                                      StringComparison.CurrentCulture);
            });

            DataTable sorted = result.Clone();
            foreach (DataRow row in ordered)
                sorted.ImportRow(row);

            return sorted;
        }

        private static bool IsPresent(string status)
        {
            return status == Present || status == Late;
        }
    }
}
