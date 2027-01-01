"""Check a local source tree and the exact tested deliverables. No network or game access."""
import argparse
import hashlib
from pathlib import Path
import re
import stat
import sys
import unicodedata
import unittest
from xml.etree import ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


def require(ok, message):
    if not ok:
        raise ValueError(message)


def safe(path):
    info=path.lstat()
    require(not path.is_symlink() and not (getattr(info,"st_file_attributes",0) & 1024)
            and path.absolute()==path.resolve(), "Linked path " + path.name)
    require(stat.S_ISDIR(info.st_mode) or (stat.S_ISREG(info.st_mode) and info.st_nlink==1),
            "Non-standard file " + path.name)


IMAGES = {
    "media/cover.png": "626d9426f8f7c3a814be1318fb9ce8df63685f063e626d1ca581971e6d7480dc",
    "media/screenshots/bank-en_GB.png": "7c3e4216ef93b2856a0a73b3fdc84017219f682fbc14c7d9a99cffbf0130dc50",
    "media/screenshots/bank-zh_CN.png": "4401d38c94ada583a2f010c51320feddd703320bef4ef9af237eea8110058d1b",
    "media/screenshots/de_DE.png": "c784b6e2dd3b953ea628dcc144d240f0a55696676f763f62ed0718566a6307d1",
    "media/screenshots/en_GB.png": "4f13d450595ecc25aee67310a425e0d565fb084d2b9297db23e4d302ca334ff4",
    "media/screenshots/fr_FR.png": "07d17cc34be8c0f2d2191cd4ae29488aa9b3b77e76f4c692b72b9d1bb549a095",
    "media/screenshots/ja_JP.png": "6e90dea6c8af2de4b5ccc8daef142e74e4bba4ff2fcf0ef792fba483bbe1a578",
    "media/screenshots/ko_KR.png": "a587de7872d8fcef9c186b802b89268acac4ee48ed55ce506bf39254a680d63b",
    "media/screenshots/pt_BR.png": "70f0369dd8c57143211829bb8230f0d8aafc2068604bdba31b5a2f2a75d76e16",
    "media/screenshots/review-en_GB.png": "c8f90416e48f59ed5e3ae7a5f3070dbfe4517d7d43bd78c8a67fb342cbcb7bd6",
    "media/screenshots/review-zh_CN.png": "a29c6f61a1633c2e461aeaf05280d04efe6eba31b6b741edc02abf91eb80765d",
    "media/screenshots/zh_CN.png": "0043a16a18702f6b7dc6d0ce68accdac889f190bdbb1d2d18ea6422b48e198e3",
    "media/screenshots/zh_TW.png": "c6736e510496f587d1b0093c3213e0534028f9f1f7e21688a645a4daeb360353",
}


def inventory(root):
    safe(root)
    policy=root/"tests/source-files.txt"
    safe(policy)
    listed=policy.read_text("utf-8-sig").splitlines()
    names=set(listed)
    require(listed==sorted(names),"Source list must be sorted and unique")
    allowed={p.as_posix() for name in names for p in Path(name).parents}
    ignored={".git","bin","dist","artifacts","tests/__pycache__"}
    for f in names:
        if f.endswith(".csproj"):
            ignored.update((Path(f).parent/d).as_posix() for d in ("obj","bin"))
    pending=[root]
    seen=set()
    while pending:
        for p in pending.pop().iterdir():
            safe(p)
            name=p.relative_to(root).as_posix()
            if p.is_dir():
                if name not in ignored:
                    require(name in allowed,"Unexpected directory " + name)
                    pending.append(p)
            else:
                require(name in names, "Unexpected file "+name)
                if name.startswith("media/"):
                    require(name in IMAGES and hashlib.sha256(p.read_bytes()).hexdigest()==IMAGES[name],
                            "Unreviewed image "+name)
                    seen.add(name)
                    continue
                raw=unicodedata.normalize("NFKC",p.read_text("utf-8-sig"))
                require(not re.search(r"(?i)(?<![\w])([a-z]:[\\/]|file[:][/][/]|/(?:users|home|root)/)"
                                      r"|gh[pousr]_[a-z0-9]{20}|github_pat_[a-z0-9_]{20}"
                                      r"|-----BEGIN [A-Z ]{0,20}PRIVATE KEY",raw),"Local reference "+name)
                seen.add(name)
    require(seen==names,"Missing source file "+str(sorted(names-seen)))
    return seen


def contracts(root):
    project=ET.parse(root/"src/Aurora.ModApi/Aurora.ModApi.csproj")
    require(not any(project.findall(".//"+x) for x in ("Reference","ProjectReference","PackageReference","Import")),
            "Unexpected contract dependency")
    sample=ET.parse(root/"sample/BankSpace.csproj")
    refs=sample.findall(".//Reference")
    require(len(refs)==1 and refs[0].get("Include")=="Aurora.ModApi" and refs[0].get("Private")=="false" and
            not any(sample.findall(".//"+x) for x in ("PackageReference","ProjectReference","Import")),
            "Unexpected sample dependency")
    require(ET.parse(root/"Directory.Build.props").findtext("./PropertyGroup/AssemblyVersion")=="1.0.0.0",
            "Incompatible assembly identity")


def main():
    sys.dont_write_bytecode=True
    parser=argparse.ArgumentParser()
    parser.add_argument("--sdk-only",action="store_true")
    args=parser.parse_args()
    if not __debug__:
        raise SystemExit("Run checks without Python optimization")
    import test_source
    from test_distribution import Distribution
    tests=unittest.defaultTestLoader.loadTestsFromModule(test_source)
    for name in ("test_table","test_kit","test_contract_package","test_player"):
        if args.sdk_only and name=="test_player":
            continue
        tests.addTest(Distribution(name))
    outcome=unittest.TextTestRunner(verbosity=2).run(tests)
    if not outcome.wasSuccessful() or outcome.testsRun!=(7 if args.sdk_only else 8):
        raise SystemExit(1)


if __name__=="__main__":
    main()
