import subprocess, sys, time, threading, ctypes, ctypes.wintypes as w
# Starts the finished game with a pilot script; prints when each step happened and samples memory and processor time of the game's process. Called by measure.sh.
exe, pilot, shots = sys.argv[1:4]
k = ctypes.WinDLL("kernel32"); p = ctypes.WinDLL("psapi")
class MEM(ctypes.Structure): _fields_ = [("cb", w.DWORD), ("faults", w.DWORD)] + [(n, ctypes.c_size_t) for n in ("peak", "ws", "a", "b", "c", "d", "page", "peakpage", "private")]
t0 = time.perf_counter()
g = subprocess.Popen([exe, "--position", "6000,6000", "--resolution", "1920x1080", "--audio-driver", "Dummy", "--", f"--shots={shots}", f"--pilot={pilot}"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
h = k.OpenProcess(0x0410, False, g.pid); rows = []
def sample():
    while g.poll() is None:
        m = MEM(); m.cb = ctypes.sizeof(m); f = [w.FILETIME() for _ in range(4)]
        if p.GetProcessMemoryInfo(h, ctypes.byref(m), m.cb) and k.GetProcessTimes(h, *[ctypes.byref(x) for x in f]):
            cpu = sum((x.dwHighDateTime << 32 | x.dwLowDateTime) for x in f[2:]) / 1e7
            rows.append((time.perf_counter() - t0, m.ws / 2**20, m.private / 2**20, cpu))
        time.sleep(0.5)
threading.Thread(target=sample, daemon=True).start()
marks = {}
for line in g.stdout:
    if "PILOT" in line: marks[line.strip().replace("PILOT ", "")] = time.perf_counter() - t0
g.wait(timeout=60)
for n, t in marks.items(): print(f"{t:6.2f} s  {n}")
for a, b in (("menu", "new"), ("new_ready", "big"), ("big_ready", "end")):
    s = [r for r in rows if marks.get(a, 0) <= r[0] <= marks.get(b, 0)]
    if len(s) > 1: print(f"{a:10} working set {s[-1][1]:6.0f} MB, private {s[-1][2]:6.0f} MB, processor {(s[-1][3]-s[0][3])/(s[-1][0]-s[0][0]):.2f} cores")
