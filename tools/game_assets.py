"""Restore or verify The Forest Child's private project files. Python 3.10+."""
import argparse
import hashlib
import json
import os
import subprocess
import sys
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parents[1]
CONFIG = ROOT / "config" / "assets"
DEFAULT = os.environ.get("TFC_DEPOT") or (r"D:\ProjectData\Games\TheForestChild" if os.name == "nt" else None)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def read_catalog():
    meta = json.loads((CONFIG / "manifest.json").read_text(encoding="utf-8"))
    raw = (CONFIG / "private-files.sha256").read_bytes().replace(b"\r\n", b"\n")
    if meta["version"] != 1 or digest(raw) != meta["catalog_sha256"]:
        raise ValueError("Unexpected manifest version or file list checksum.")
    files, names = {}, set()
    for line in raw.decode("utf-8").splitlines():
        expected, size, relative = line.split(" ", 2)
        path = PurePosixPath(relative)
        if (path.as_posix() != relative or len(path.parts) < 2
                or path.parts[0] not in {"Assets", "ProjectSettings", "Sprites", "Packages"}
                or any(part in {".", ".."} or part.lower() == ".git" or part.endswith((" ", "."))
                       for part in path.parts)
                or "\\" in relative or ":" in relative or relative.casefold() in names
                or not size.isdecimal() or len(expected) != 64 or len(bytes.fromhex(expected)) != 32):
            raise ValueError(f"Invalid or duplicate manifest entry {relative!r}")
        files[relative] = (int(size), expected)
        names.add(relative.casefold())
    if len(files) != meta["files"] or sum(v[0] for v in files.values()) != meta["bytes"]:
        raise ValueError("Unexpected file count or total size.")
    return files


def safe_path(root, relative):
    path = root / relative
    if path.resolve() != path:
        raise ValueError(f"Unexpected symlink or redirected path {path}")
    return path


def match(path, expected):
    size, checksum = expected
    return path.is_file() and path.stat().st_size == size and digest(path.read_bytes()) == checksum


def require_clean(root, files, allow_missing=False):
    missing, conflicts = [], []
    for name, expected in files.items():
        path = safe_path(root, name)
        if not path.exists():
            missing.append(name)
        elif not match(path, expected):
            conflicts.append(name)
    if conflicts or (missing and not allow_missing):
        details = [f"Mismatch  {n}" for n in conflicts[:5]]
        if not allow_missing:
            details.extend(f"Missing   {n}" for n in missing[:5])
        raise ValueError(f"{root} has {len(conflicts)} conflicts and {len(missing)} missing files.\n"
                         + "\n".join(details) + "\nKeep local edits safe. Use a clean copy if needed.")
    return missing


def check_public(files):
    def git(*args, data=None):
        return subprocess.run(["git", *args], cwd=ROOT, input=data, stdout=subprocess.PIPE,
                              check=True).stdout
    tracked = set(git("ls-files", "-z").decode("utf-8").rstrip("\0").split("\0"))
    private = {name.casefold() for name in files}
    overlap = [p for p in tracked if p.casefold() in private]
    if overlap:
        raise ValueError(f"Private file in Git index {overlap[0]}")
    raw = ("\0".join(files) + "\0").encode("utf-8")
    ignored = set(git("check-ignore", "--stdin", "-z", data=raw).decode("utf-8").rstrip("\0").split("\0"))
    if ignored != set(files):
        raise ValueError("A private file is missing ignore protection.")
    print(f"Catalog valid. All {len(files):,} private paths are ignored and outside the Git index.")


def copy_missing(source, target, files):
    if source == target or source in target.parents or target in source.parents:
        raise ValueError("Use two separate directories for the depot and project.")
    if not source.is_dir():
        raise ValueError(f"Source folder unavailable at {source}. See docs/ASSETS.md for setup.")
    # Validate both trees before making any writes. A modified file is never overwritten.
    require_clean(source, files)
    missing = require_clean(target, files, allow_missing=True)
    for name in missing:
        path = safe_path(target, name)
        data = safe_path(source, name).read_bytes()
        if (len(data), digest(data)) != files[name]:
            raise ValueError(f"Source changed during restore at {name}")
        path.parent.mkdir(parents=True, exist_ok=True)
        with path.open("xb") as out:
            out.write(data)
    require_clean(target, files)
    print(f"Copied {len(missing):,} missing files. Verified {len(files):,} files in {target}.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("check", "prepare", "restore", "verify"))
    parser.add_argument("--depot", type=Path, default=DEFAULT, help="Private storage, outside the project")
    parser.add_argument("--source", type=Path, help="Authorized, fully hydrated private checkout for prepare")
    options = parser.parse_args()
    files = read_catalog()
    if options.source and options.action != "prepare":
        parser.error("--source is only used with prepare")
    if options.action == "check":
        check_public(files)
    elif options.action == "verify":
        require_clean(ROOT, files)
        print(f"Verified {len(files):,} private files in the project.")
    else:
        if not options.depot:
            parser.error("Set TFC_DEPOT or pass --depot.")
        depot = options.depot.resolve()
        if depot == ROOT or ROOT in depot.parents or depot in ROOT.parents:
            parser.error("The depot must be outside the repository.")
        if options.action == "prepare":
            if not options.source:
                parser.error("Pass --source with the private project root.")
            copy_missing(options.source.resolve(), depot, files)
        else:
            check_public(files)
            copy_missing(depot, ROOT, files)


if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError, KeyError, subprocess.CalledProcessError) as error:
        print(f"Asset check failed. {error}", file=sys.stderr)
        sys.exit(1)
