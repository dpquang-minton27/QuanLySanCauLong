"""Source and artifact checks for the submission package. No WinForms or PowerShell runtime."""
import csv
from pathlib import Path
import re
import unittest
from lxml import etree as ET

ROOT = Path(__file__).resolve().parents[1]
APP = ROOT / "QuanLySanCauLong"


class Submission(unittest.TestCase):
    def test_sub01_booking_restores_original_customer_before_saving(self):
        source = (APP / "GUI" / "FrmDatSan.cs").read_text()
        edit = source.split("private void Open(DataRow row)", 1)[1].split("private void SetEditingEnabled", 1)[0]
        self.assertIn('string originalCustomer = (string)row["MaKH"];', edit)
        self.assertRegex(edit, r'if \(Ui\.ChoiceValue\(customer\) != originalCustomer\)\s*\{\s*Ui\.Fill\(customer, KhachHangBUS\.Search\(""\)')
        self.assertEqual(edit.count("Ui.Select(customer, originalCustomer);"), 2)
        self.assertLess(edit.index("SetEditingEnabled(false)"), edit.index("editing = bookingId"))
        self.assertIn("Ui.ChoiceValue(court) != originalCourt", edit)
        self.assertIn("phiếu của B", (ROOT/"Tests/HuongDanWindows.md").read_text())

    def test_sub02_import_commit_is_separate_from_result_file(self):
        source = (APP / "GUI" / "FrmNhapDuLieu.cs").read_text()
        commit = source.split("private void Commit()", 1)[1].split("private void OfferResultFile()", 1)[0]
        report = source.split("private void OfferResultFile()", 1)[1]
        self.assertNotIn("SaveFileDialog", commit)
        self.assertLess(commit.index("int count=NhapDuLieuBUS.Import"), commit.index("pending=null"))
        self.assertLess(commit.index("d.ShowDialog(this)!=DialogResult.OK"), commit.index("OfferResultFile();"))
        self.assertIn("error is IOException || error is UnauthorizedAccessException", report)
        self.assertIn("Dữ liệu đã được ghi vào SQL", report)
        self.assertIn("Chưa có dữ liệu xem trước", source)

    def test_sub03_windows_groups_are_consistent(self):
        expected = [f"W{i:02}" for i in range(1,23)]
        for name in ("Documents/BAO_CAO_KIEM_DINH_CUOI.md","Tests/HuongDanWindows.md","Tests/CaKiemThu.md"):
            self.assertEqual(re.findall(r"^\| (W\d\d) \|",(ROOT/name).read_text(),re.M), expected, name)
        with (ROOT/"Tests/WindowsEvidence.csv").open(encoding="utf-8-sig") as stream:
            rows = list(csv.DictReader(stream))
        self.assertEqual([row["MaNhom"] for row in rows], expected)
        self.assertTrue(all(row["TrangThai"]=="Not Run" and not row["TepBangChung"] for row in rows))
        ids=re.findall(r'"(W\d\d)\.(\d\d) ',(ROOT/"Tests/WindowsIntegration.cs").read_text())
        self.assertEqual(len(ids),51)  # W04.05: physical LocalDB file isolation
        self.assertEqual(len(set(ids)),len(ids))
        self.assertTrue(all(group in expected for group, _ in ids))

    def test_sub04_runner_builds_both_and_keeps_test_data_separate(self):
        cmd=(ROOT/"KiemThuTuDong.cmd").read_text()
        self.assertIn('"%~dp0Tests\\Run-SubmissionChecks.ps1"',cmd)
        runner=(ROOT/"Tests/Run-SubmissionChecks.ps1").read_text()
        for marker in ("Find-MSBuild","Microsoft.Component.MSBuild","Get-LocalSqlCandidates",
                       "QLSCSubmission_","TestResults","Debug','Release","-BuildOnly","-IncludeDemo","Source-SHA256.csv"):
            self.assertIn(marker,runner)
        self.assertIn("HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE DATABASE')",runner)
        self.assertNotIn("DROP DATABASE", runner.upper())
        self.assertNotIn("Start-Service", runner)
        self.assertIn("DatabaseInitializer.Ensure(new DatabaseEndpoint(server,catalog)", (ROOT/"Tests/WindowsIntegration.cs").read_text())
        self.assertIn("QLSCVerify_", (ROOT/"Tests/Check-Windows.ps1").read_text())

    def test_sub05_runtime_xml_assets_and_xslt_stylesheets_parse(self):
        for scheme in (APP/"Schema").glob("*.xsd"):
            ET.XMLSchema(ET.parse(str(scheme)))
        for folder in ("Data", "BootstrapData", "DemoData", "Templates"):
            for xml in (APP/folder).glob("*.xml"):
                with self.subTest(path=xml):
                    name = ("Bootstrap_" if folder in ("BootstrapData","DemoData") else "")+xml.stem
                    scheme = APP/"Schema"/(name+".xsd")
                    ET.XMLSchema(ET.parse(str(scheme))).assertValid(ET.parse(str(xml)))
        for style in (APP/"XSLT").glob("*.xslt"):
            ET.XSLT(ET.parse(str(style)))


if __name__ == "__main__":
    unittest.main(verbosity=2)
