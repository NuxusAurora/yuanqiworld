"""Review VFX interactions in a hidden graphics Player without activating a window."""
import argparse
import ctypes
from ctypes import wintypes
import json
from pathlib import Path
import subprocess
import time


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--player", type=Path, required=True, help="Complete fixed Player directory")
    parser.add_argument("--output", type=Path, required=True, help="New evidence directory")
    parser.add_argument("--width", type=int, default=1600)
    parser.add_argument("--height", type=int, default=900)
    args = parser.parse_args()
    player = args.player.resolve()
    executable = player / "SingleGunSlice.exe"
    for path in (executable, player / "SingleGunSlice_Data", player / "UnityPlayer.dll", player / "MonoBleedingEdge"):
        if not path.exists():
            parser.error(f"Incomplete Player: {path}")
    if args.width < 640 or args.height < 360:
        parser.error("Capture size is too small")
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    user32 = ctypes.WinDLL("user32", use_last_error=True)
    user32.GetForegroundWindow.restype = wintypes.HWND
    user32.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
    startup = subprocess.STARTUPINFO()
    startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
    startup.wShowWindow = 0
    command = [str(executable), "-batchmode", "-force-d3d11", "-backgroundInteractionReview",
               "-acceptanceOutput", str(output), "-screen-width", str(args.width), "-screen-height",
               str(args.height), "-screen-fullscreen", "0", "-logFile", str(output / "player.log")]
    initial = int(user32.GetForegroundWindow() or 0)
    process = subprocess.Popen(command, cwd=player, startupinfo=startup, creationflags=subprocess.CREATE_NO_WINDOW)
    samples = 0
    claimed_foreground = False
    deadline = time.monotonic() + 200
    while process.poll() is None and time.monotonic() < deadline:
        foreground = user32.GetForegroundWindow()
        owner = wintypes.DWORD()
        user32.GetWindowThreadProcessId(foreground, ctypes.byref(owner))
        claimed_foreground |= owner.value == process.pid
        samples += 1
        time.sleep(.05)
    timed_out = process.poll() is None
    if timed_out:
        process.terminate()
        process.wait(timeout=15)
    result = output / "result.txt"
    passed = process.returncode == 0 and result.exists() and result.read_text().startswith("BACKGROUND_INTERACTIONS_PASS")
    audit = {"pid": process.pid, "command": command, "initial_foreground": initial,
             "final_foreground": int(user32.GetForegroundWindow() or 0), "samples": samples,
             "player_claimed_foreground": claimed_foreground, "exit_code": process.returncode,
             "timed_out": timed_out, "acceptance_passed": passed}
    (output / "foreground-audit.json").write_text(json.dumps(audit, indent=2), encoding="utf-8")
    print(json.dumps(audit, ensure_ascii=False), flush=True)
    return 0 if passed and not claimed_foreground else 1


if __name__ == "__main__":
    raise SystemExit(main())
