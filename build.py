# Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
"""Build the optional renderer or run the C# playback checks against an extracted preview."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parent
OUTPUT = ROOT/"Build"
SOURCE = ROOT/"Runtime"
CONFIG = json.loads((SOURCE/"sources.json").read_text(encoding="utf8"))


def hash_file(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f,"sha256").hexdigest()


def resolve_sdk():
    lines = subprocess.check_output(["dotnet","--list-sdks"],text=True).splitlines()
    for line in reversed(lines):
        version,_,folder = line.partition(" [")
        if folder:
            p = Path(folder.strip("]"))/version/"Roslyn/bincore/csc.dll"
            if p.is_file():
                return p
    return None


def references(user):
    if user:
        return user.resolve()
    home = Path.home()/".nuget/packages/microsoft.netcore.app.ref/6.0.36/ref/net6.0"
    if home.is_dir():
        return home
    lines = subprocess.check_output(["dotnet","--list-runtimes"],text=True).splitlines()
    for line in reversed(lines):
        before,_,folder = line.partition(" [")
        if before.startswith("Microsoft.NETCore.App ") and folder:
            kits = Path(folder.strip("]")).parents[1]/"packs/Microsoft.NETCore.App.Ref"
            for p in sorted(kits.glob("6.*/ref/net6.0"),reverse=True):
                return p
    raise SystemExit("Point --ref at the .NET 6 reference directory containing System.Runtime.dll.")


def run(args):
    proc = subprocess.run(["dotnet", *args],cwd=ROOT,check=False,env=dict(os.environ,
                          DOTNET_PROCESSOR_COUNT="1",DOTNET_GCServer="0",DOTNET_CLI_TELEMETRY_OPTOUT="1"))
    if proc.returncode:
        raise SystemExit(proc.returncode)


def compile_program(args):
    plugin = args.mode=="plugin"
    target = "AIA.Council" if plugin else "Council.MotionTrial"
    compiler = args.csc.resolve() if args.csc else resolve_sdk()
    if not compiler or not compiler.is_file():
        raise SystemExit("Supply Roslyn via --csc PATH/TO/csc.dll or install a recent .NET SDK.")
    refs = sorted(references(args.ref).glob("*.dll"))
    if len(refs)<100:
        raise SystemExit("Incomplete .NET 6 reference directory")
    if plugin:
        if not args.bepinex:
            raise SystemExit("Supply --bepinex PATH/TO/BepInEx for the renderer.")
        bep = args.bepinex.resolve()
        if OUTPUT.resolve().is_relative_to(bep):
            raise SystemExit("Use a source tree outside the runtime directory.")
        refs.extend(sorted((bep/"interop").glob("*.dll")))
        refs.extend(bep/"core"/(key+".dll") for key in CONFIG["core"])
    entries = CONFIG[args.mode]
    inputs = [SOURCE/name for name in entries]
    for f in refs+inputs:
        if not f.is_file() or '"' in str(f) or "\n" in str(f) or "\r" in str(f):
            raise SystemExit("Missing or unsupported reference "+str(f))
    for f in inputs:
        if hash_file(f)!=entries[f.name]:
            print("Working source differs from publication",f.name)
    OUTPUT.mkdir(exist_ok=True)
    rsp = OUTPUT/(target+".rsp")
    rsp.write_text("".join(f'/r:"{r}"\n' for r in refs),encoding="utf8")
    binary = OUTPUT/(target+".dll")
    run([compiler,"/noconfig","/nologo","/nostdlib+","/optimize+","/deterministic+",
         "/langversion:latest","/target:"+("library" if plugin else "exe"),"/parallel-",
         "/out:"+str(binary),"@"+str(rsp),*inputs])
    print(binary.name,hash_file(binary))
    if not plugin:
        binary.with_suffix(".runtimeconfig.json").write_text(json.dumps({
            "runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}),
            encoding="utf8")
    return binary


def check(args):
    if not args.preview:
        raise SystemExit("Supply --preview pointing to the extracted folder containing BepInEx.")
    home = args.preview.resolve()
    verify = json.loads((SOURCE/"assets.json").read_text(encoding="utf8"))
    for name,sha in verify.items():
        p = (home/name).resolve()
        if not p.is_relative_to(home) or not p.is_file() or hash_file(p)!=sha:
            raise SystemExit("Missing or altered preview file "+name)
    print(len(verify),"files verified")
    binary = compile_program(args)
    proof = OUTPUT/"Playback.json"
    run([binary,home/"BepInEx/plugins",proof])
    result = json.loads(proof.read_text(encoding="utf-8-sig"))
    if result!=json.loads((SOURCE/"expected.json").read_text(encoding="utf-8-sig")):
        raise SystemExit("Playback results differ. Review Build/Playback.json.")
    print("Playback matches the reference report.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode",choices=["check","plugin"])
    parser.add_argument("--csc",type=Path,help="Roslyn compiler DLL")
    parser.add_argument("--ref",type=Path,help="Directory of .NET 6 reference assemblies")
    parser.add_argument("--bepinex",type=Path,help="BepInEx with generated IL2CPP interop and core libraries")
    parser.add_argument("--preview",type=Path,help="Root of the extracted paired preview")
    args = parser.parse_args()
    if args.mode=="check":
        check(args)
    else:
        compile_program(args)

if __name__=="__main__":
    main()
