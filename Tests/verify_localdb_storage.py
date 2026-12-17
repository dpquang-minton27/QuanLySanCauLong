"""Static regressions for LocalDB storage; actual SQL checks are W04.05."""
from pathlib import Path
import unittest
ROOT = Path(__file__).resolve().parents[1]

class LocalDbStorage(unittest.TestCase):
    def test_fresh_only_and_unique_physical_paths(self):
        source = (ROOT/"QuanLySanCauLong/DAL/DatabaseInitializer.cs").read_text(encoding="utf-8-sig")
        fresh = source.split("if (fresh)", 1)[1].split("cn.ChangeDatabase", 1)[0]
        self.assertIn("CreateDatabase(cn, endpoint.Catalog)", fresh)
        method = source.split("private static void CreateDatabase",1)[1].split("private static void Script",1)[0]
        for marker in ("SERVERPROPERTY('IsLocalDB')", 'Script(cn, "01_CreateDatabase.sql", catalog)',
                       'Path.Combine(XmlHelper.WorkDir, "LocalDB", Guid.NewGuid().ToString("N"))',
                       'Directory.CreateDirectory(directory)', '"QLSC.mdf"', '"QLSC_log.ldf"',
                       'File.Exists(dataFile) || File.Exists(logFile)', 'SqlStringLiteral(dataFile)',
                       'SqlStringLiteral(logFile)', 'COLLATE Latin1_General_100_CI_AS'):
            self.assertIn(marker,method)
        for unsafe in ("File.Delete", "Directory.Delete", "FOR ATTACH", "DROP DATABASE"):
            self.assertNotIn(unsafe,method)
        self.assertIn('value.Replace("\'", "\'\'")',method)
    def test_full_demo_checks_actual_files(self):
        harness=(ROOT/"Tests/WindowsIntegration.cs").read_text(encoding="utf-8-sig")
        self.assertIn("sys.database_files WHERE type IN (0,1)",harness)
        self.assertIn('W04.05 isolated physical LocalDB files',harness)
        self.assertIn('paths.Length==2',harness)
        self.assertIn('StartsWith(storageRoot,StringComparison.OrdinalIgnoreCase)',harness)

if __name__ == "__main__":
    unittest.main(verbosity=2)
