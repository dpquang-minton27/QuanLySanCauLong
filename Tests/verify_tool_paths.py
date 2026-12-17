"""Static regression for executable discovery; does not execute PowerShell."""
from pathlib import Path
import unittest
ROOT = Path(__file__).resolve().parents[1]

class ToolPaths(unittest.TestCase):
    def test_msbuild_scalar_and_prerelease(self):
        for name in ("Tests/Run-SubmissionChecks.ps1", "Tests/Check-Windows.ps1", "Build-Release.ps1"):
            s = (ROOT/name).read_text(encoding="utf-8-sig")
            f = s.split("function Find-MSBuild {", 1)[1].split("\n}", 1)[0]
            self.assertIn("Select-Object -First 1", f)
            self.assertIn("return [string]$cmd.Source", f)
            self.assertIn("-prerelease", f)
            self.assertIn("VSINSTALLDIR", f)
    def test_localdb_scalar(self):
        for name in ("Tests/Run-SubmissionChecks.ps1", "Tests/Check-Windows.ps1"):
            s = (ROOT/name).read_text(encoding="utf-8-sig")
            f = s.split("function Find-LocalDB {", 1)[1].split("\n}", 1)[0]
            self.assertIn("Select-Object -First 1", f)
            self.assertIn("return [string]$cmd.Source", f)
            self.assertIn("return [string]$hit.Path", f)
            self.assertNotIn("return $cmd.Source", f)

    def test_powershell51_sql_builder_keys(self):
        s = (ROOT/"Tests/Run-SubmissionChecks.ps1").read_text(encoding="utf-8-sig")
        f = s.split("function Confirm-TestAccess(", 1)[1].split("\n}", 1)[0]
        for key, value in (("Data Source", "$Server"), ("Initial Catalog", "'master'"),
                           ("Integrated Security", "$true"), ("Connect Timeout", "4"),
                           ("Pooling", "$false")):
            self.assertIn(f"$settings['{key}'] = {value}", f)
        for prop in ("DataSource", "InitialCatalog", "IntegratedSecurity", "ConnectTimeout", "Pooling"):
            self.assertNotIn(f"$settings.{prop} =", f)
        self.assertIn("$settings.get_ConnectionString()", f)
        self.assertIn("$connection.Open()", f)
        self.assertIn("HAS_PERMS_BY_NAME", f)

if __name__ == "__main__":
    unittest.main(verbosity=2)
