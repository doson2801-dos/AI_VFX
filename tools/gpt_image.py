"""Run the gpt-image bridge (ChatGPT subscription) with the Codex CLI bundled in the ChatGPT desktop app.

usage: python -I tools/gpt_image.py <gpt_image.mjs args...>
  e.g. python -I tools/gpt_image.py doctor --json
       python -I tools/gpt_image.py generate --prompt "..." --out Docs/UI/x/generated/a.png

The app keeps codex.exe in %LOCALAPPDATA%/OpenAI/Codex/bin/<hash>/ (the hash changes with updates) and does not add it to
PATH; this wrapper prepends the newest one to PATH for this process only. A codex already on PATH is used as is.
"""
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

BRIDGE = Path(os.environ.get("GPT_IMAGE_BRIDGE",
                             "I:/Slot_battle/Game_AI/gpt-image-skill/gpt-image/scripts/gpt_image.mjs"))


def main() -> int:
    env = dict(os.environ)
    if not shutil.which("codex"):
        base = Path(env.get("LOCALAPPDATA", "")) / "OpenAI" / "Codex" / "bin"
        found = sorted(base.glob("*/codex.exe"), key=lambda p: p.stat().st_mtime, reverse=True)
        if not found:
            print("BLOCKED: khong thay codex.exe. Cai / mo ung dung ChatGPT desktop roi dang nhap.", file=sys.stderr)
            return 2
        env["PATH"] = str(found[0].parent) + os.pathsep + env.get("PATH", "")
    node = shutil.which("node") or "node"
    if not BRIDGE.is_file():
        print(f"BLOCKED: khong thay bridge {BRIDGE}", file=sys.stderr)
        return 2
    args = sys.argv[1:]
    result = subprocess.run([node, str(BRIDGE), *args], env=env, capture_output=True, text=True, encoding="utf-8",
                            errors="replace")
    sys.stdout.write(result.stdout)
    sys.stderr.write(result.stderr)
    if result.returncode == 0:
        return 0
    return rescue(args, result.stdout + result.stderr) if args[:1] == ["generate"] else result.returncode


def rescue(args: list, log: str) -> int:
    """Windows: the bridge runs Codex with --ignore-user-config, so its sandbox is read-only and the image stays in
    ~/.codex/generated_images. Copy that file to --out (never overwriting) instead of loosening the sandbox."""
    if "did not write the requested image" not in log or "--out" not in args:
        return 1
    store = (Path.home() / ".codex" / "generated_images").resolve()
    found = [Path(m) for m in re.findall(r"[A-Za-z]:\\[^`\"'\r\n]*?\.png", log)]
    found = [p for p in found if p.is_file() and store in p.resolve().parents]
    if not found:
        return 1
    out = Path(args[args.index("--out") + 1]).resolve()
    if Path.cwd().resolve() not in out.parents or out.exists():
        print(f"KHONG CHEP: {out} nam ngoai thu muc lam viec hoac da ton tai.", file=sys.stderr)
        return 1
    head = found[-1].read_bytes()[:33]
    if head[:8] != b"\x89PNG\r\n\x1a\n":
        return 1
    out.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(found[-1], out)
    alpha = head[25] in (4, 6)   # PNG colour type with alpha channel
    print(f"OK=true (chep tu kho anh Codex)\nPATH={out}\nHAS_ALPHA={str(alpha).lower()}")
    wants_alpha = "--background" in args and args[args.index("--background") + 1] == "transparent"
    if wants_alpha and not alpha:
        print("CANH BAO: yeu cau nen trong suot nhung anh khong co kenh alpha.", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
