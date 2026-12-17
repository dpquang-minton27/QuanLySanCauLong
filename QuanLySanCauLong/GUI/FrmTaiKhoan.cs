using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using QuanLySanCauLong.BUS;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmTaiKhoan : PageView
    {
        private readonly TextBox find = Ui.Text();
        private readonly ComboBox filter=Ui.Choices(132,"","Admin","Staff");
        private readonly DataGridView grid = Ui.Grid();

        internal FrmTaiKhoan() : base("Tài khoản")
        {
            filter.Items[0]=new Ui.Choice("","Tất cả");
            filter.SelectedIndex=0;
            filter.SelectionChangeCommitted+=(s,e)=>Ui.Guard(LoadData);
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Field("Tên đăng nhập hoặc mã nhân viên",find),Ui.Field("Quyền",filter)));
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Button("Tìm kiếm", LoadData, true), Ui.Button("Làm mới", () => { find.Clear(); LoadData(); }),
                Ui.Button("Tạo tài khoản", () => Edit(null)), Ui.Button("Sửa / đổi mật khẩu", () => Edit(Ui.Selected(grid))),
                Ui.Button("Xóa tài khoản", Delete)));
            Ui.AddRow(PageLayout, Results);
            Ui.AddRow(PageLayout, grid, true);
            LoadData();
        }

        private void LoadData()
        {
            var table = TaiKhoanBUS.List(find.Text.Trim());
            if (Ui.ChoiceValue(filter)!="")
            {
                var result=table.Clone();
                foreach (var row in table.Select("QuyenHan = '"+Ui.ChoiceValue(filter)+"'")) result.ImportRow(row);
                table=result;
            }
            var employees=NhanVienBUS.Search("").AsEnumerable().ToDictionary(r=>r.Field<string>("MaNV"),r=>r.Field<string>("HoTen"));
            table.Columns.Add("HoTen");
            foreach (DataRow row in table.Rows)
            {
                string name;
                if (employees.TryGetValue((string)row["MaNV"],out name)) row["HoTen"]=name;
            }
            Ui.Bind(grid, table);
            Count(table);
        }

        private void Edit(DataRow row)
        {
            using (var dialog = new RecordDialog())
            {
                dialog.Text = row == null ? "Tạo tài khoản" : "Sửa tài khoản";
                var name = dialog.Input("Tên đăng nhập", row == null ? "" : (string)row["TenDangNhap"], 50);
                name.ReadOnly = row != null;
                var employee = Ui.Combo(320);
                Ui.Fill(employee, NhanVienBUS.Search(""), "MaNV", "HoTen", "Chọn nhân viên");
                var role = Ui.Choices(320, "Staff", "Admin");
                var enabled = new CheckBox { Text = "Đang hoạt động", AutoSize = true, Checked = row == null || XmlBool(row) };
                if (row != null) { Ui.Select(employee, (string)row["MaNV"]); Ui.Select(role, (string)row["QuyenHan"]); }
                dialog.Add("Nhân viên", employee);
                dialog.Add("Quyền hạn", role);
                var password = dialog.Input(row == null ? "Mật khẩu (tối thiểu 10 ký tự)" : "Mật khẩu mới (chừa trống để giữ nguyên)", "", 128);
                password.UseSystemPasswordChar = true;
                dialog.Add("Trạng thái", enabled);
                dialog.Actions(() =>
                {
                    string employeeCode = Ui.ChoiceValue(employee);
                    if (employeeCode == "") throw new InvalidOperationException("Chọn một nhân viên.");
                    TaiKhoanBUS.Save(row != null, name.Text, employeeCode, Ui.ChoiceValue(role), enabled.Checked, password.Text);
                    dialog.DialogResult = DialogResult.OK;
                    Ui.Info("Đã lưu tài khoản.");
                });
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
            }
        }

        private static bool XmlBool(DataRow row) => System.Xml.XmlConvert.ToBoolean((string)row["TrangThai"]);

        private void Delete()
        {
            var name = (string)Ui.Selected(grid)["TenDangNhap"];
            if (!Ui.Confirm("Xóa tài khoản " + name + "?")) return;
            TaiKhoanBUS.Delete(name);
            Ui.Info("Đã xóa tài khoản.");
            LoadData();
        }
    }
}
