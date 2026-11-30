#!/usr/bin/env python3
"""Sao lưu những gì git KHÔNG giữ (art, scene, prefab, asset, .meta, ProjectSettings, ảnh generated...)
thành một file .zip, rồi (tuỳ chọn) đẩy lên Google Drive bằng rclone. Khôi phục ở máy mới bằng `restore`.

Git chỉ giữ code + tài liệu (.gitignore). File zip này là phần còn lại. Máy mới:
  1. git clone https://github.com/doson2801-dos/AI_VFX.git && git checkout <nhánh>
  2. tải file zip mới nhất từ Drive (thư mục AI_VFX_backup) hoặc: rclone copy gdrive:AI_VFX_backup/<file>.zip .
  3. python3 -I tools/backup_assets.py restore <file>.zip
  4. mở project bằng Unity 2022.3 (Library tự dựng lại).

Lệnh:
  python3 -I tools/backup_assets.py pack [--out DIR] [--upload gdrive:AI_VFX_backup] [--keep 3] [--dry-run]
  python3 -I tools/backup_assets.py restore FILE.zip [--project DIR] [--overwrite]

Không đưa vào zip: Library/ Temp/ Logs/ obj/ (Unity tự dựng lại), .env (secret), CLAUDE.local.md, *.lock, mono_crash*.
"""
import argparse
import datetime as dt
import json
import os
import shutil
import subprocess
import sys
import zipfile

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SKIP_DIRS = ("Library/", "Temp/", "Logs/", "obj/", "Build/", "Builds/", ".git/")
SKIP_NAMES = (".env", "CLAUDE.local.md")
SKIP_SUFFIX = (".lock",)
SKIP_PREFIX = ("mono_crash",)
# Đã nén sẵn: lưu thẳng, khỏi tốn CPU.
STORED = (".png", ".jpg", ".jpeg", ".gif", ".webp", ".mp4", ".mov", ".webm", ".zip", ".7z", ".ogg", ".mp3", ".fbx")
PREFIX = "AI_VFX_assets_"


def git(*args):
    return subprocess.run(["git", "-C", PROJECT, *args], check=True, capture_output=True).stdout


def ignored_files():
    raw = git("ls-files", "--others", "--ignored", "--exclude-standard", "-z")
    out = []
    for p in raw.decode("utf-8").split("\0"):
        if not p:
            continue
        base = os.path.basename(p)
        if p.startswith(SKIP_DIRS) or base in SKIP_NAMES or base.endswith(SKIP_SUFFIX) or base.startswith(SKIP_PREFIX):
            continue
        if os.path.isfile(os.path.join(PROJECT, p)):
            out.append(p)
    return sorted(out)


def pack(a):
    files = ignored_files()
    total = sum(os.path.getsize(os.path.join(PROJECT, p)) for p in files)
    branch = git("branch", "--show-current").decode().strip() or "detached"
    commit = git("rev-parse", "--short", "HEAD").decode().strip()
    stamp = dt.datetime.now().strftime("%Y%m%d_%H%M")
    name = f"{PREFIX}{stamp}_{branch}_{commit}.zip"
    print(f"{len(files)} file, {total / 1e6:.0f} MB (chưa nén), nhánh {branch} @ {commit}")
    tops = {}
    for p in files:
        tops[p.split("/")[0]] = tops.get(p.split("/")[0], 0) + 1
    print("  " + ", ".join(f"{k}: {v}" for k, v in sorted(tops.items())))
    if a.dry_run:
        return
    os.makedirs(a.out, exist_ok=True)
    path = os.path.join(a.out, name)
    tmp = path + ".part"
    with zipfile.ZipFile(tmp, "w", allowZip64=True) as z:
        manifest = {"created": stamp, "branch": branch, "commit": commit, "files": len(files), "bytes": total}
        z.writestr("_backup_manifest.json", json.dumps(manifest, ensure_ascii=False, indent=1))
        for i, p in enumerate(files, 1):
            comp = zipfile.ZIP_STORED if p.lower().endswith(STORED) else zipfile.ZIP_DEFLATED
            z.write(os.path.join(PROJECT, p), p, compress_type=comp)
            if i % 200 == 0:
                print(f"  {i}/{len(files)}")
    os.replace(tmp, path)
    print(f"Đã tạo {path} ({os.path.getsize(path) / 1e6:.0f} MB)")

    olds = sorted(f for f in os.listdir(a.out) if f.startswith(PREFIX) and f.endswith(".zip"))
    for f in olds[:-a.keep] if a.keep > 0 else []:
        os.remove(os.path.join(a.out, f))
        print(f"Xoá bản cũ ở máy: {f}")

    if a.upload:
        if not shutil.which("rclone"):
            sys.exit("Chưa có rclone: cài (sudo apt install rclone), chạy `rclone config` tạo remote 'gdrive', rồi chạy lại.")
        print(f"Đẩy lên {a.upload} ...")
        subprocess.run(["rclone", "copy", path, a.upload, "--progress"], check=True)
        # Giữ a.keep bản mới nhất trên Drive.
        listed = subprocess.run(["rclone", "lsf", a.upload, "--include", f"{PREFIX}*.zip"],
                                check=True, capture_output=True, text=True).stdout.split()
        for f in sorted(listed)[:-a.keep] if a.keep > 0 else []:
            subprocess.run(["rclone", "deletefile", f"{a.upload.rstrip('/')}/{f}"], check=True)
            print(f"Chuyển bản cũ trên Drive vào thùng rác: {f}")
        print("Xong.")


def restore(a):
    dest = os.path.abspath(a.project)
    with zipfile.ZipFile(a.file) as z:
        try:
            print(z.read("_backup_manifest.json").decode())
        except KeyError:
            pass
        n_new = n_skip = 0
        for info in z.infolist():
            name = info.filename
            if name == "_backup_manifest.json" or name.endswith("/"):
                continue
            target = os.path.abspath(os.path.join(dest, name))
            if not target.startswith(dest + os.sep):
                print(f"Bỏ qua đường dẫn lạ: {name}")
                continue
            if os.path.exists(target) and not a.overwrite:
                n_skip += 1
                continue
            os.makedirs(os.path.dirname(target), exist_ok=True)
            with z.open(info) as src, open(target, "wb") as dst:
                shutil.copyfileobj(src, dst)
            n_new += 1
    print(f"Đã giải nén {n_new} file vào {dest}; bỏ qua {n_skip} file đã có (thêm --overwrite để ghi đè).")


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    p = sub.add_parser("pack")
    p.add_argument("--out", default=os.path.expanduser("~/AI_VFX_backup"))
    p.add_argument("--upload", help="đích rclone, ví dụ gdrive:AI_VFX_backup")
    p.add_argument("--keep", type=int, default=3, help="giữ N bản mới nhất (máy + Drive)")
    p.add_argument("--dry-run", action="store_true")
    r = sub.add_parser("restore")
    r.add_argument("file")
    r.add_argument("--project", default=PROJECT)
    r.add_argument("--overwrite", action="store_true")
    a = ap.parse_args()
    pack(a) if a.cmd == "pack" else restore(a)


if __name__ == "__main__":
    main()
