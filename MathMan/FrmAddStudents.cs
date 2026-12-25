using ExcelDataReader;
using MathMan.Classes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MathMan
{
    public partial class FrmAddStudents : Form
    {
        int MyActionType = 0;
        private string currentLanguage;
        int StudentID = 0;
        private NumericUpDown numFee;
        public FrmAddStudents()
        {
            InitializeComponent();
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            ApplyModernUi();
        }

        private void FrmAddStudents_Load(object sender, EventArgs e)
        {
            this.Refresh();
            this.BeginInvoke(new Action(() =>
            {
                tsbRefresh.PerformClick();
            }));

        }

        private void LoadGroupsCombo()
        {
            using (OleDbConnection conn =
                new OleDbConnection(db.ConnectionString))
            {
                conn.Open();

                string query = @"
            SELECT ID, GroupNm
            FROM Groups
            ORDER BY GroupNm";

                DataTable dt = new DataTable();

                using (OleDbDataAdapter da =
                    new OleDbDataAdapter(query, conn))
                {
                    da.Fill(dt);
                }

                txtGrade.DataSource = dt;
                txtGrade.DisplayMember = "GroupNm";
                txtGrade.ValueMember = "ID";
                txtGrade.SelectedIndex = -1;
            }
        }
        private void tsbRefresh_Click(object sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                tsbNew.Enabled = true;
                panel1.Enabled = false;
                MyActionType = 0;
                StudentID = 0;
                tsbDelete.Enabled = false;
                tsbEdit.Enabled = false;
                tsbSave.Enabled = false;
                tsbNew.Enabled = true;
                ClearAll();

                currentLanguage = "AR";

                if (currentLanguage == "AR")
                    DataConn.LangArabic();
                else
                    DataConn.LangEnglish();

                DataConn.LoadStudents(dataGridView1);
                LoadGroupsCombo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء التحديث:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void ClearAll()
        {
            txtCode.Clear();
            txtNm.Clear();
            txtPhone.Clear();
            txtPPhone.Clear();
            txtGrade.Text = "";
            txtNotes.Clear();
            chkShow.Checked = false;
            if (numFee != null) numFee.Value = 0m;
        }
        private void tsbNew_Click(object sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                ClearAll();
                txtCode.Text = DataConn.GetNextStudentCode();
                panel1.Enabled = true;
                tsbSave.Enabled = true;
                MyActionType = 1;
                txtNm.Focus();
            }
            catch
            {
                Cursor = Cursors.Default;

            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void tsbSave_Click(object sender, EventArgs e)
        {
            if (MyActionType == 1)
            {
                if (String.IsNullOrWhiteSpace(txtNm.Text))
                {
                    MessageBox.Show("أدخـــــــــــل إســــــــم الطــــــــالــب", "تنبيـــــه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNm.Focus();
                    return;
                }
                if (String.IsNullOrWhiteSpace(txtPhone.Text))
                {
                    MessageBox.Show("أدخـــــــــــل تليــــــــفون الطــــــــالــب", "تنبيـــــه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPhone.Focus();
                    return;
                }
                if (String.IsNullOrWhiteSpace(txtPPhone.Text))
                {
                    MessageBox.Show("أدخـــــــــــل تليــفون ولـــــي الأمــــــــر", "تنبيـــــه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPPhone.Focus();
                    return;
                }
                if (String.IsNullOrWhiteSpace(txtGrade.Text))
                {
                    MessageBox.Show("إختــــــــــر الصـــــــــــــــــــــــف", "تنبيـــــه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtGrade.Focus();
                    return;
                }
                try
                {
                    Cursor = Cursors.WaitCursor;

                    bool result = DataConn.AddStudent(
                        txtCode.Text.Trim(),
                        txtNm.Text.Trim(),
                        txtPhone.Text.Trim(),
                        txtPPhone.Text.Trim(),
                        txtGrade.Text.Trim(),
                        txtNotes.Text.Trim(),
                        chkShow.Checked ? false : true,
                        numFee.Value
                    );

                    if (result)
                    {
                        MessageBox.Show(
                            "تم تسجيل الطالب بنجاح",
                            "نجاح",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                        DataConn.LoadStudents(dataGridView1);

                        ClearAll();
                        txtCode.Text = DataConn.GetNextStudentCode(); // كود للطالب التالي
                        txtNm.Focus();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "حدث خطأ أثناء تسجيل الطالب:\n" + ex.Message,
                        "خطأ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
            }
            else if (MyActionType == 2)
            {
                if (String.IsNullOrWhiteSpace(txtNm.Text))
                {
                    MessageBox.Show("أدخـــــــــــل إســــــــم الطــــــــالــب", "تنبيـــــه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNm.Focus();
                    return;
                }
                if (String.IsNullOrWhiteSpace(txtPhone.Text))
                {
                    MessageBox.Show("أدخـــــــــــل تليــــــــفون الطــــــــالــب", "تنبيـــــه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPhone.Focus();
                    return;
                }
                if (String.IsNullOrWhiteSpace(txtPPhone.Text))
                {
                    MessageBox.Show("أدخـــــــــــل تليــفون ولـــــي الأمــــــــر", "تنبيـــــه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPPhone.Focus();
                    return;
                }
                if (String.IsNullOrWhiteSpace(txtGrade.Text))
                {
                    MessageBox.Show("إختــــــــــر الصـــــــــــــــــــــــف", "تنبيـــــه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtGrade.Focus();
                    return;
                }
                try
                {
                    Cursor = Cursors.WaitCursor;

                    bool result = DataConn.UpdateStudent(
                        StudentID,
                        txtCode.Text,
                        txtNm.Text,
                        txtPhone.Text,
                        txtPPhone.Text,
                        txtGrade.Text,
                        txtNotes.Text,
                        !chkShow.Checked,
                        numFee.Value
                    );

                    if (result)
                    {
                        MessageBox.Show(
                            "تم تعديل بيانات الطالب بنجاح",
                            "تم",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);

                        DataConn.LoadStudents(dataGridView1);
                        ClearAll();

                        StudentID = 0;
                        panel1.Enabled = false;

                        tsbEdit.Enabled = false;
                        tsbDelete.Enabled = false;
                        tsbSave.Enabled = false;
                        tsbNew.Enabled = true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "حدث خطأ أثناء التعديل:\n" + ex.Message,
                        "خطأ",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
            }
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            ClearAll();
            panel1.Enabled = false;
            tsbSave.Enabled = false;
            tsbDelete.Enabled = false;
            tsbEdit.Enabled = false;
            if (e.RowIndex < 0)
                return;

            DataGridViewRow row = dataGridView1.Rows[e.RowIndex];
            StudentID = Convert.ToInt32(row.Cells["StudentID"].Value?.ToString());
            txtCode.Text = row.Cells["StudentCode"].Value?.ToString() ?? "";
            txtNm.Text = row.Cells["StudentName"].Value?.ToString() ?? "";
            txtPhone.Text = row.Cells["Phone"].Value?.ToString() ?? "";
            txtPPhone.Text = row.Cells["ParentPhone"].Value?.ToString() ?? "";
            txtGrade.Text = row.Cells["Grade"].Value?.ToString() ?? "";
            txtNotes.Text = row.Cells["Notes"].Value?.ToString() ?? "";

            if (numFee != null && dataGridView1.Columns.Contains("MonthlyFee"))
            {
                object fee = row.Cells["MonthlyFee"].Value;
                numFee.Value = (fee == null || fee == DBNull.Value) ? 0m : Convert.ToDecimal(fee);
            }

            if (row.Cells["IsActive"].Value != DBNull.Value &&
                row.Cells["IsActive"].Value != null)
            {
                chkShow.Checked = !Convert.ToBoolean(row.Cells["IsActive"].Value);
            }
            tsbEdit.Enabled = true;
            tsbDelete.Enabled = true;
        }

        private void tsbEdit_Click(object sender, EventArgs e)
        {
            panel1.Enabled = true;
            tsbSave.Enabled = true;
            MyActionType = 2;
        }

        private void tsbDelete_Click(object sender, EventArgs e)
        {
            if (StudentID == 0)
            {
                MessageBox.Show(
                    "من فضلك اختر طالب أولاً",
                    "تنبيه",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            DialogResult result = MessageBox.Show(
                "هل أنت متأكد من حذف الطالب:\n\n" + txtNm.Text,
                "تأكيد الحذف",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
                return;

            try
            {
                Cursor = Cursors.WaitCursor;

                if (DataConn.DeleteStudent(StudentID))
                {
                    MessageBox.Show(
                        "تم حذف الطالب بنجاح",
                        "تم",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    DataConn.LoadStudents(dataGridView1);

                    StudentID = 0;

                    ClearAll();

                    tsbEdit.Enabled = false;
                    tsbDelete.Enabled = false;
                    tsbSave.Enabled = false;

                    panel1.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء الحذف:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void tsbPreview_Click(object sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                DataTable dt = DataConn.GetStudentsReport();

                if (dt == null || dt.Rows.Count == 0)
                {
                    MessageBox.Show(
                        "لا يوجد طلاب لعرضهم في التقرير.",
                        "تنبيه",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    return;
                }

                dsMath ds = new dsMath();

                foreach (DataRow row in dt.Rows)
                {
                    DataRow newRow = ds.Students.NewRow();

                    foreach (DataColumn col in dt.Columns)
                    {
                        if (ds.Students.Columns.Contains(col.ColumnName))
                        {
                            if (row[col.ColumnName] == DBNull.Value)
                                newRow[col.ColumnName] = DBNull.Value;
                            else
                                newRow[col.ColumnName] = row[col.ColumnName];
                        }
                    }

                    if (dt.Columns.Contains("StudentID") &&
                        ds.Students.Columns.Contains("QRCode"))
                    {
                        string qrText = row["StudentID"].ToString();

                        newRow["QRCode"] = DataConn.GenerateQRCode(qrText);
                    }

                    ds.Students.Rows.Add(newRow);
                }


                PreviewAllStudents report = new PreviewAllStudents();

                report.SetDataSource(ds);

                ReportFrm frm = new ReportFrm();

                frm.crystalReportViewer1.ReportSource = report;
                frm.Text = "بطاقات شخصية للطلاب";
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

        private void txtNm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                txtPhone.Focus();
            }
        }

        private void txtPhone_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                txtPPhone.Focus();
            }
        }

        private void txtPPhone_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                txtGrade.Focus();
            }
        }

        private void txtGrade_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                txtNotes.Focus();
            }
        }

        private void txtNotes_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                tsbSave.PerformClick();
            }
        }

        private void tsbClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void tsbOne_Click(object sender, EventArgs e)
        {
            if (StudentID <= 0) return;
            try
            {
                Cursor = Cursors.WaitCursor;

                DataTable dt = DataConn.GetStudentsReportON(StudentID);

                if (dt == null || dt.Rows.Count == 0)
                {
                    MessageBox.Show(
                        "لا يوجد بيانات لعرضهم في التقرير",
                        "تنبيه",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    return;
                }

                dsMath ds = new dsMath();

                foreach (DataRow row in dt.Rows)
                {
                    DataRow newRow = ds.Students.NewRow();

                    foreach (DataColumn col in dt.Columns)
                    {
                        if (ds.Students.Columns.Contains(col.ColumnName))
                        {
                            if (row[col.ColumnName] == DBNull.Value)
                                newRow[col.ColumnName] = DBNull.Value;
                            else
                                newRow[col.ColumnName] = row[col.ColumnName];
                        }
                    }

                    if (dt.Columns.Contains("StudentID") &&
                        ds.Students.Columns.Contains("QRCode"))
                    {
                        string qrText = row["StudentID"].ToString();

                        newRow["QRCode"] = DataConn.GenerateQRCode(qrText);
                    }

                    ds.Students.Rows.Add(newRow);
                }


                PreviewAllStudents report = new PreviewAllStudents();

                report.SetDataSource(ds);

                ReportFrm frm = new ReportFrm();

                frm.crystalReportViewer1.ReportSource = report;
                frm.Text = "بطاقة شخصية للطالب";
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

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            if (DataConn.dateTable == null)
                return;

            string text = txtSearch.Text.Trim().Replace("'", "''");

            DataView dv = DataConn.dateTable.DefaultView;

            if (string.IsNullOrEmpty(text))
            {
                dv.RowFilter = "";
            }
            else
            {
                dv.RowFilter =
                    "StudentName LIKE '%" + text + "%'" +
                    " OR " +
                    "StudentCode LIKE '%" + text + "%'";
            }

            dataGridView1.DataSource = dv;
        }

        private void tsbImExcel_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "اختيار ملف الطلاب";
                ofd.Filter = "Excel Files|*.xlsx;*.xls";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    ImportStudentsFromExcel(ofd.FileName);
                }
            }
        }
        private string NormalizeStudentName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "";

            return string.Join(" ",
                name.Trim().Split(
                    new char[] { ' ', '\t', '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries));
        }
        private void ImportStudentsFromExcel(string filePath)
        {
            int added = 0;
            int duplicated = 0;
            int invalid = 0;

            try
            {
                DataTable excelData;

                // قراءة ملف Excel
                using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = ExcelReaderFactory.CreateReader(stream))
                {
                    var result = reader.AsDataSet(
                        new ExcelDataSetConfiguration
                        {
                            ConfigureDataTable = _ =>
                                new ExcelDataTableConfiguration
                                {
                                    UseHeaderRow = true
                                }
                        });

                    excelData = result.Tables[0];
                }

                // التأكد من الأعمدة المطلوبة
                string[] requiredColumns =
                {
            "StudentName",
            "Phone",
            "ParentPhone",
            "Grade",
            "Notes",
            "IsActive",
            "RegisterDate"
        };

                foreach (string column in requiredColumns)
                {
                    if (!excelData.Columns.Contains(column))
                        throw new Exception("العمود غير موجود في Excel: " + column);
                }

                using (OleDbConnection conn =
                    new OleDbConnection(db.ConnectionString))
                {
                    conn.Open();

                    using (OleDbTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // قراءة الطلاب الموجودين بالفعل
                            HashSet<string> existingNames =
                                new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                            int lastNumber = 0;

                            string selectQuery = @"
                        SELECT StudentName, StudentCode
                        FROM Students";

                            using (OleDbCommand cmd =
                                new OleDbCommand(selectQuery, conn, transaction))
                            using (OleDbDataReader reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    string name = reader["StudentName"].ToString();

                                    existingNames.Add(NormalizeStudentName(name));

                                    string code = reader["StudentCode"].ToString().Trim();

                                    if (code.StartsWith("MTA-", StringComparison.OrdinalIgnoreCase))
                                    {
                                        int number;

                                        if (int.TryParse(code.Substring(4), out number))
                                        {
                                            if (number > lastNumber)
                                                lastNumber = number;
                                        }
                                    }
                                }
                            }

                            // تجهيز أمر الإضافة
                            string insertQuery = @"
                        INSERT INTO Students
                        (
                            StudentCode,
                            StudentName,
                            Phone,
                            ParentPhone,
                            Grade,
                            Notes,
                            IsActive,
                            RegisterDate
                        )
                        VALUES (?, ?, ?, ?, ?, ?, ?, ?)";

                            using (OleDbCommand cmd =
                                new OleDbCommand(insertQuery, conn, transaction))
                            {
                                cmd.Parameters.Add("?", OleDbType.VarWChar);
                                cmd.Parameters.Add("?", OleDbType.VarWChar);
                                cmd.Parameters.Add("?", OleDbType.VarWChar);
                                cmd.Parameters.Add("?", OleDbType.VarWChar);
                                cmd.Parameters.Add("?", OleDbType.VarWChar);
                                cmd.Parameters.Add("?", OleDbType.VarWChar);
                                cmd.Parameters.Add("?", OleDbType.Boolean);
                                cmd.Parameters.Add("?", OleDbType.Date);

                                foreach (DataRow row in excelData.Rows)
                                {
                                    string name = Convert.ToString(row["StudentName"]).Trim();

                                    // تجاهل الاسم الفارغ
                                    if (string.IsNullOrWhiteSpace(name))
                                    {
                                        invalid++;
                                        continue;
                                    }

                                    string normalizedName = NormalizeStudentName(name);

                                    // منع تكرار الاسم
                                    if (existingNames.Contains(normalizedName))
                                    {
                                        duplicated++;
                                        continue;
                                    }

                                    string phone = Convert.ToString(row["Phone"]).Trim();
                                    string parentPhone = Convert.ToString(row["ParentPhone"]).Trim();
                                    string grade = Convert.ToString(row["Grade"]).Trim();
                                    string notes = Convert.ToString(row["Notes"]).Trim();

                                    // حالة الطالب
                                    bool isActive = true;

                                    if (row["IsActive"] != DBNull.Value)
                                    {
                                        string activeValue = row["IsActive"].ToString().Trim();

                                        isActive =
                                            activeValue == "1" ||
                                            activeValue.Equals("True", StringComparison.OrdinalIgnoreCase);
                                    }

                                    // تاريخ التسجيل
                                    DateTime registerDate = DateTime.Now;

                                    if (row["RegisterDate"] != DBNull.Value &&
                                        !string.IsNullOrWhiteSpace(row["RegisterDate"].ToString()))
                                    {
                                        if (row["RegisterDate"] is DateTime)
                                        {
                                            registerDate = (DateTime)row["RegisterDate"];
                                        }
                                        else if (!DateTime.TryParse(
                                            row["RegisterDate"].ToString(),
                                            out registerDate))
                                        {
                                            registerDate = DateTime.Now;
                                        }
                                    }

                                    // إنشاء الكود تلقائياً
                                    lastNumber++;

                                    string studentCode = "MTA-" + lastNumber.ToString("D4");

                                    cmd.Parameters[0].Value = studentCode;
                                    cmd.Parameters[1].Value = name;
                                    cmd.Parameters[2].Value = phone;
                                    cmd.Parameters[3].Value = parentPhone;
                                    cmd.Parameters[4].Value = grade;
                                    cmd.Parameters[5].Value = notes;
                                    cmd.Parameters[6].Value = isActive;
                                    cmd.Parameters[7].Value = registerDate;

                                    cmd.ExecuteNonQuery();

                                    // إضافة الاسم للقائمة لمنع تكراره داخل Excel
                                    existingNames.Add(normalizedName);

                                    added++;
                                }
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                MessageBox.Show(
                    "تم الانتهاء من استيراد الطلاب بنجاح.\n\n" +
                    "الطلاب المضافون: " + added +
                    "\nالأسماء المكررة: " + duplicated +
                    "\nالبيانات غير الصالحة: " + invalid,
                    "استيراد الطلاب",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                DataConn.LoadStudents(dataGridView1);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء استيراد الطلاب:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void tsbDeleteAll_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
               "سيتم حذف جميع الطلاب نهائياً ولا يمكن التراجع.\n\nهل أنت متأكد؟",
               "تأكيد الحذف",
               MessageBoxButtons.YesNo,
               MessageBoxIcon.Warning,
               MessageBoxDefaultButton.Button2);

            if (result != DialogResult.Yes)
                return;

            try
            {
                Cursor = Cursors.WaitCursor;

                if (DataConn.DeleteAllStudent())
                {
                    MessageBox.Show(
                        "تم حذف الطلاب بنجاح",
                        "تم",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    DataConn.LoadStudents(dataGridView1);

                    StudentID = 0;

                    ClearAll();


                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "حدث خطأ أثناء الحذف:\n" + ex.Message,
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        // ===================== تصميم الواجهة =====================

        private static readonly Color Navy = Color.FromArgb(21, 48, 76);
        private static readonly Color Gold = Color.FromArgb(203, 171, 73);
        private static readonly Color PageBack = Color.FromArgb(242, 244, 248);
        private static readonly Color Muted = Color.FromArgb(110, 120, 135);

        private void ApplyModernUi()
        {
            SuspendLayout();

            RightToLeftLayout = false;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(1150, 700);
            WindowState = FormWindowState.Maximized;
            BackColor = PageBack;
            Font = new Font("Segoe UI", 10F);

            StyleToolbar();
            BuildEditor();
            BuildList();

            Label header = new Label
            {
                Text = "بيانات الطلاب",
                Dock = DockStyle.Top,
                Height = 62,
                Padding = new Padding(20, 0, 20, 0),
                BackColor = Navy,
                ForeColor = Gold,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(header);

            // ترتيب الإرساء: العنوان ثم الأزرار ثم البيانات ثم الجدول
            panel2.BringToFront();
            header.SendToBack();
            Controls.SetChildIndex(toolS, 2);
            Controls.SetChildIndex(panel1, 1);

            ResumeLayout(true);
        }

        private void StyleToolbar()
        {
            toolS.GripStyle = ToolStripGripStyle.Hidden;
            toolS.RenderMode = ToolStripRenderMode.System;
            toolS.BackColor = Color.White;
            toolS.Padding = new Padding(12, 6, 12, 6);
            toolS.ImageScalingSize = new Size(28, 28);

            ToolStripItem[] items =
            {
                tsbRefresh, tsbNew, tsbEdit, tsbSave, tsbDelete, tsbDeleteAll,
                new ToolStripSeparator(),
                tsbOne, tsbPreview, tsbImExcel, tsbClose
            };
            toolS.Items.Clear();
            toolS.Items.AddRange(items);

            foreach (ToolStripItem item in items)
            {
                if (!(item is ToolStripButton)) continue;
                item.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                item.ForeColor = Navy;
                item.TextImageRelation = TextImageRelation.ImageAboveText;
                item.Padding = new Padding(8, 2, 8, 2);
            }

            tsbDelete.ForeColor = Color.Firebrick;
            tsbDeleteAll.ForeColor = Color.Firebrick;
            tsbOne.Text = "بطاقة الطالب";
            tsbPreview.Text = "كل البطاقات";
            tsbImExcel.Text = "استيراد Excel";
            tsbClose.Alignment = ToolStripItemAlignment.Right;
        }

        private void BuildEditor()
        {
            TableLayoutPanel table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 4
            };
            for (int i = 0; i < 3; i++)
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            label1.Text = "كود الطالب";
            label2.Text = "اسم الطالب";
            label3.Text = "تليفون الطالب";
            label4.Text = "تليفون ولي الأمر";
            label5.Text = "الصف";
            label6.Text = "ملاحظات";

            AddField(table, label1, txtCode, 0, 0, 0);
            AddField(table, label2, txtNm, 1, 0, 1);
            AddField(table, label3, txtPhone, 2, 0, 2);
            AddField(table, label4, txtPPhone, 0, 1, 3);
            AddField(table, label5, txtGrade, 1, 1, 4);
            AddField(table, label6, txtNotes, 2, 1, 5);

            Label feeCaption = new Label();
            feeCaption.Text = "السعر الشهري";

            numFee = new NumericUpDown
            {
                DecimalPlaces = 2,
                Maximum = 1000000m,
                Minimum = 0m,
                TextAlign = System.Windows.Forms.HorizontalAlignment.Center,
                Value = 0m
            };

            AddField(table, feeCaption, numFee, 0, 2, 6);

            txtNotes.Multiline = false;
            txtGrade.FlatStyle = FlatStyle.Standard;

            chkShow.Font = new Font("Segoe UI", 10.5F);
            chkShow.Dock = DockStyle.Fill;
            chkShow.Margin = new Padding(12, 4, 12, 4);
            chkShow.TabIndex = 7;
            table.Controls.Add(chkShow, 0, 3);

            panel1.Controls.Clear();
            panel1.BorderStyle = BorderStyle.None;
            panel1.BackColor = Color.White;
            panel1.Padding = new Padding(16, 10, 16, 10);
            panel1.Height = 292;
            panel1.Controls.Add(table);
        }

        private static void AddField(TableLayoutPanel table, Label caption, Control input,
            int column, int row, int tabIndex)
        {
            caption.AutoSize = false;
            caption.Dock = DockStyle.Top;
            caption.Height = 28;
            caption.Font = new Font("Segoe UI", 10F);
            caption.ForeColor = Muted;
            caption.TextAlign = ContentAlignment.MiddleLeft;

            input.Dock = DockStyle.Top;
            input.Font = new Font("Segoe UI", 12F);

            Panel cell = new Panel { Dock = DockStyle.Fill, Margin = new Padding(12, 2, 12, 2), TabIndex = tabIndex };
            cell.Controls.Add(input);
            cell.Controls.Add(caption);
            table.Controls.Add(cell, column, row);
        }

        private void BuildList()
        {
            panel2.Controls.Clear();
            panel2.Padding = new Padding(16, 10, 16, 8);

            label7.Text = "بحث بالاسم أو الكود";
            label7.AutoSize = false;
            label7.Dock = DockStyle.Top;
            label7.Height = 28;
            label7.Font = new Font("Segoe UI", 10F);
            label7.ForeColor = Muted;
            label7.TextAlign = ContentAlignment.MiddleLeft;

            txtSearch.Dock = DockStyle.Top;
            txtSearch.Font = new Font("Segoe UI", 12F);

            Label count = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                ForeColor = Muted,
                TextAlign = ContentAlignment.MiddleCenter
            };

            DataGridView g = dataGridView1;
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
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
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            g.DefaultCellStyle.Font = new Font("Segoe UI", 10.5F);
            g.DefaultCellStyle.SelectionBackColor = Gold;
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
            g.AlternatingRowsDefaultCellStyle.BackColor = PageBack;
            g.RowTemplate.Height = 34;
            g.DataBindingComplete += (s, e) =>
            {
                count.Text = "عدد الطلاب المعروضين: " + g.Rows.Count;

                if (g.Columns.Contains("MonthlyFee"))
                {
                    g.Columns["MonthlyFee"].HeaderText = "السعر الشهري";
                    g.Columns["MonthlyFee"].DefaultCellStyle.Format = "N2";
                    g.Columns["MonthlyFee"].DefaultCellStyle.Alignment =
                        DataGridViewContentAlignment.MiddleCenter;
                    g.Columns["MonthlyFee"].FillWeight = 70;
                }
            };

            Panel gap = new Panel { Dock = DockStyle.Top, Height = 10 };

            panel2.Controls.Add(g);
            panel2.Controls.Add(count);
            panel2.Controls.Add(gap);
            panel2.Controls.Add(txtSearch);
            panel2.Controls.Add(label7);
        }
    }
}
