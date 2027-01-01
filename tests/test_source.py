"""Source, contract and clean-build checks runnable without the game."""
import unittest
from pathlib import Path
import tempfile
import check


class Sources(unittest.TestCase):
    def test_known_tree(self):
        self.assertGreater(len(check.inventory(check.ROOT)),40)

    def test_must_declare_everything_and_never_link(self):
        with tempfile.TemporaryDirectory() as tmp:
            root=Path(tmp).resolve()
            (root/"tests").mkdir()
            (root/"tests/source-files.txt").write_text("sample.cs\ntests/source-files.txt\n",encoding="utf8")
            code=root/"sample.cs"
            code.write_text("valid")
            self.assertEqual(check.inventory(root),{"sample.cs","tests/source-files.txt"})
            (root/".git").mkdir()
            (root/"a.dll").write_bytes(b"\x01")
            with self.assertRaises(ValueError):
                check.inventory(root)
            (root/"a.dll").unlink()
            code.write_text("file:"+"/"*3+"tmp/data")
            with self.assertRaises(ValueError):
                check.inventory(root)
            code.write_text("".join(["C",":","\\","work"]).lower())
            with self.assertRaises(ValueError):
                check.inventory(root)
            code.write_text("clean")
            (root/"media").mkdir()
            (root/"media/cover.png").write_bytes(b"not a png")
            with self.assertRaises(ValueError):
                check.inventory(root)
            (root/"media/cover.png").unlink()
            (root/"media").rmdir()
            (root/"tests/nested").mkdir()
            with self.assertRaises(ValueError):
                check.inventory(root)

    def test_contract_and_sample_have_no_engine_dependencies(self):
        check.contracts(check.ROOT)
        self.assertTrue((check.ROOT/"sample/words.tsv").is_file())

    def test_developer_scripts_never_publish(self):
        for script in ("build.ps1","build-sample.ps1"):
            body=(check.ROOT/script).read_text("utf-8-sig").lower()
            self.assertNotIn("git push",body)
            self.assertNotIn("nuget push",body)
            self.assertNotIn("invoke-webrequest",body)


if __name__=="__main__":
    unittest.main()
