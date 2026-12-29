# Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
"""List, download or verify a published AIA asset. No game, GitHub CLI or account required."""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import shutil
import ssl
import sys
from urllib.request import Request, urlopen
import zipfile

HERE=Path(__file__).resolve().parent
CHUNK=1024**2
INVALID=re.compile(r'(?i)[<>:"|?*\\\x00-\x1f]|(?:^|/)(?:\.git|\.ssh|aux|prn|con|nul|com[0-9]|lpt[0-9])(?:/|[.]|$)|(?:[.]| )(/|$)')


def check(value,reason):
    if not value:
        raise ValueError(reason)


def safe_member(name):
    return (name and not name.startswith("/") and PurePosixPath(name).as_posix()==name
            and not INVALID.search(name) and not {"",".",".."}.intersection(name.split("/")))


def checksum(path,entry):
    check(path.is_file() and not path.is_symlink(),f"Expected a regular file at {path}")
    check(path.stat().st_size==entry["bytes"],f"Wrong byte count for {path}")
    with path.open("rb") as stream:
        check(hashlib.file_digest(stream,"sha256").hexdigest()==entry["sha256"],f"SHA-256 mismatch for {path}")


def fetch(entry,folder):
    path=folder/entry["name"]
    if path.exists():
        checksum(path,entry)
        return path
    folder.mkdir(parents=True,exist_ok=True)
    part=path.with_suffix(path.suffix+".part")
    check(not part.is_symlink(),"Refusing a symlink as a temporary file")
    with part.open("xb") as out:
        stamp=hashlib.sha256()
        count=0
        try:
            with urlopen(Request(entry["url"],headers={"User-Agent":"AIA-release-verifier"}),timeout=120,
                         context=ssl.create_default_context()) as response:
                check(response.geturl().startswith("https://"),"Insecure redirect")
                while chunk:=response.read(CHUNK):
                    count+=len(chunk)
                    check(count<=entry["bytes"],"Download exceeds published size")
                    stamp.update(chunk)
                    out.write(chunk)
            check(count==entry["bytes"] and stamp.hexdigest()==entry["sha256"],"Download verification failed")
        except BaseException:
            out.close()
            part.unlink(missing_ok=True)
            raise
    check(not path.exists() and not path.is_symlink(),"Download destination changed")
    part.rename(path)
    return path


def extract_checked(path,entry,destination):
    checksum(path,entry)
    check(not destination.exists() and not destination.is_symlink(),f"Choose a fresh directory for {destination}")
    with zipfile.ZipFile(path) as archive:
        files=archive.infolist()
        check(len(files)==entry["members"],"Member count differs")
        check(sum(m.file_size for m in files)==entry["unpackedBytes"],"Unpacked size differs")
        seen=set()
        for m in files:
            check(safe_member(m.filename) and not m.is_dir(),f"Unexpected entry {m.filename}")
            check(m.filename.casefold() not in seen,"Duplicate filename")
            seen.add(m.filename.casefold())
            check((m.external_attr>>16)&0o170000 in (0,0o100000),"Unexpected member type")
            check(not m.flag_bits&1,"Encrypted member")
        destination.mkdir(parents=True,exist_ok=False)
        root=destination.resolve()
        for m in files:
            dest=root/m.filename
            dest.parent.mkdir(parents=True,exist_ok=True)
            check(dest.resolve().is_relative_to(root) and not dest.is_symlink(),"Destination escapes output folder")
            with archive.open(m) as src,dest.open("xb") as out:
                shutil.copyfileobj(src,out,CHUNK)
            check(dest.stat().st_size==m.file_size,"Truncated extraction")
    print("Extracted to",destination)


def entries():
    data=json.loads((HERE/"manifests/downloads.json").read_text(encoding="utf-8"))
    check(data["repo"] in ("dow4-ai-apocalypse","dow4-aia-eldar","dow4-aia-tyranids"),"Unknown project")
    check(re.fullmatch(r"[\w.-]+",data["tag"]) and data["tag"] not in (".",".."),"Invalid version")
    base="https://github.com/egitodotnet1/"+data["repo"]+"/releases/download/"+data["tag"]+"/"
    items={}
    for entry in data["files"]:
        name=entry["name"]
        check(re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_.-]*[.]zip",name) and name not in items,name)
        check(entry["url"]==base+name and re.fullmatch(r"[0-9a-f]{64}",entry["sha256"]),name)
        check(all(type(entry[k])is int and entry[k]>0 for k in ("bytes","members","unpackedBytes")),name)
        items[name]=entry
    return items


def main():
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument("archive",nargs="?",help="Exact name from the download list")
    args.add_argument("--folder",type=Path,default=HERE/"Downloads",help="Local archive directory")
    mode=args.add_mutually_exclusive_group()
    mode.add_argument("--download",action="store_true",help="Download one ZIP and verify SHA-256")
    mode.add_argument("--verify",action="store_true",help="Verify the ZIP already in --folder, entirely offline")
    args.add_argument("--extract",type=Path,help="After verification, unpack to a new directory")
    opts=args.parse_args()
    index=entries()
    if not opts.archive:
        if opts.download or opts.verify or opts.extract:
            args.error("Specify an archive name")
        for name,v in index.items():
            print(f"{name}  {v['bytes']/1e6:,.1f} MB  {v['description']}")
        return
    if opts.archive not in index:
        args.error("Unknown file. Run without arguments to list the available ZIPs.")
    entry=index[opts.archive]
    if opts.download:
        p=fetch(entry,opts.folder)
    else:
        p=opts.folder/entry["name"]
        checksum(p,entry)
    print("Verified",p,entry["sha256"])
    if opts.extract:
        extract_checked(p,entry,opts.extract)

if __name__=="__main__":
    try:
        main()
    except (ValueError,OSError,zipfile.BadZipFile) as error:
        sys.exit(str(error))
