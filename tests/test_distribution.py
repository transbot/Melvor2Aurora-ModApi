"""Checks for a self-contained author kit and the separate Windows adapter."""
import json
import re
import unittest
from pathlib import Path
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
HOST = "Melvor2Aurora-ModApi-0.1.0-win64.zip"
SDK = "Aurora.ModApi-1.0.0-preview.1-sdk.zip"
DOCUMENTS = {"README.md", "README.zh-CN.md", "LICENSE"}
AUTHOR = DOCUMENTS | {"NuGet.Config", "build-sample.ps1",
                      "lib/Aurora.ModApi.dll", "lib/Aurora.ModApi.xml", "lib/Aurora.Pack.dll",
                      "lib/Aurora.Pack.deps.json", "lib/Aurora.Pack.runtimeconfig.json",
                      "sample/BankSpace.cs", "sample/BankSpace.csproj", "sample/manifest.json", "sample/words.tsv"}
PLAYER = DOCUMENTS | {"Aurora.Bootstrapper.dll", "AuroraModApi.Core.dll", "payload.json",
                      "manage.ps1", "install.cmd", "uninstall.cmd"}


def table(lines, locales):
    header, *rows = lines.splitlines()
    assert header.split("\t") == ["key"] + locales
    keys = set()
    for row in rows:
        key, *cols = row.split("\t")
        assert key not in keys and key and len(cols) == len(locales), key
        keys.add(key)
        placeholders = [sorted(re.findall(r"\{\d\}", c)) for c in cols]
        assert all(c.strip() and c == c.strip() for c in cols), key
        assert all(places == placeholders[0] for places in placeholders), key
    return keys


class Distribution(unittest.TestCase):
    def test_table(self):
        names = "en_GB zh_CN zh_TW de_DE fr_FR es_ES it_IT ja_JP ko_KR pt_PT pt_BR ru_RU tr_TR".split()
        core = ROOT/"src/AuroraModApi.Core"
        labels = (core/"Words.tsv").read_text("utf-8-sig")
        keys = table(labels, names)
        self.assertTrue({"title", "install", "digest", "source", "api", "trust", "hotkey", "registry"} <= keys)
        self.assertTrue({"title", "usage", "pending"} <= table((ROOT/"sample/words.tsv").read_text("utf-8-sig"), names))
        for f in core.glob("*.cs"):
            for key in re.findall(r'W(?:\[|\.Format\()"([^"]+)"', f.read_text("utf-8-sig")):
                self.assertIn(key, keys)
        for lines in (labels+labels.splitlines()[1]+"\n", labels.replace("{0}", "{1}", 1)):
            with self.assertRaises(AssertionError):
                table(lines, names)

    def test_kit(self):
        with ZipFile(ROOT/"artifacts/sdk"/SDK) as z:
            self.assertEqual(sorted(z.namelist()), sorted(AUTHOR))
            for f in AUTHOR:
                path = (ROOT/"src/Aurora.Pack/bin/Release/net10.0"/Path(f).name) if f.startswith("lib/") else ROOT/f
                self.assertEqual(z.read(f), path.read_bytes(), f)
            self.assertEqual(json.loads(z.read("sample/manifest.json"))["id"], "demo.bankspace")

    def test_contract_package(self):
        from xml.etree import ElementTree as ET
        with ZipFile(ROOT/"artifacts/nuget/Aurora.ModApi.1.0.0-preview.1.nupkg") as z:
            paths=z.namelist()
            self.assertTrue(all(e.date_time==(2000,1,1,0,0,0) for e in z.infolist()),
                            "Package metadata must be independent of build time")
            self.assertEqual(sorted(f for f in paths if f.startswith("lib/")),
                             ["lib/net10.0/Aurora.ModApi.dll","lib/net10.0/Aurora.ModApi.xml"])
            meta=ET.fromstring(z.read("Aurora.ModApi.nuspec"))
            self.assertEqual(meta.findtext(".//{*}id"),"Aurora.ModApi")
            self.assertEqual(meta.findtext(".//{*}version"),"1.0.0-preview.1")
            self.assertFalse(meta.findall(".//{*}dependency"))
            self.assertEqual(z.read("lib/net10.0/Aurora.ModApi.dll"),
                             (ROOT/"src/Aurora.ModApi/bin/Release/net10.0/Aurora.ModApi.dll").read_bytes())

    def test_player(self):
        import hashlib
        with ZipFile(ROOT/"artifacts/release"/HOST) as z:
            self.assertEqual(sorted(z.namelist()), sorted(PLAYER))
            meta = json.loads(z.read("payload.json"))
            self.assertEqual(meta["module"], "AuroraModApi")
            def digest(name):
                return hashlib.sha256(z.read(name)).hexdigest().upper()
            self.assertEqual(meta["core"], digest("AuroraModApi.Core.dll"))
            for file in DOCUMENTS:
                self.assertEqual(z.read(file), (ROOT/file).read_bytes())


if __name__ == "__main__":
    unittest.main()
