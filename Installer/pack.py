"""Packs the Windows build into one setup program.  python pack.py <build folder> <output folder> <side picture.jpg> <work folder>
Only the C# compiler that comes with Windows is used. The result holds the players' faces: never publish it."""
import os, struct, subprocess, sys, zipfile
import cv2, numpy as np
build, out, side, work = map(os.path.abspath, sys.argv[1:5]); here = os.path.dirname(os.path.abspath(__file__)); os.makedirs(work, exist_ok=True); os.makedirs(out, exist_ok=True)
CSC = r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
# icon
png = cv2.imdecode(np.fromfile(os.path.join(here, '..', 'Assets', 'Icon.png'), np.uint8), cv2.IMREAD_UNCHANGED); png = png if png.shape[2] == 4 else cv2.cvtColor(png, cv2.COLOR_BGR2BGRA); parts = []
for n in (16, 24, 32, 48, 256):
    im = cv2.resize(png, (n, n), interpolation=cv2.INTER_AREA)
    if n == 256: d = cv2.imencode('.png', im)[1].tobytes()
    else: d = struct.pack('<IiiHHIIiiII', 40, n, n * 2, 1, 32, 0, 0, 0, 0, 0, 0) + im[::-1].tobytes() + b'\0' * (((n + 31) // 32) * 4 * n)
    parts.append((n, d))
at = 6 + 16 * len(parts); head = struct.pack('<HHH', 0, 1, len(parts))
for n, d in parts: head += struct.pack('<BBBBHHII', n % 256, n % 256, 0, 0, 1, 32, len(d), at); at += len(d)
ico = os.path.join(work, 'padel.ico'); open(ico, 'wb').write(head + b''.join(d for _, d in parts))
# game
game = os.path.join(work, 'game.zip'); files = []
for base, dirs, names in os.walk(build):
    dirs[:] = [d for d in dirs if 'BackUpThisFolder' not in d and 'DoNotShip' not in d and not (base == build and d.lower() in ('outputs', 'logs'))]
    files += [os.path.join(base, n) for n in names if not n.endswith(('.log', '.pdb'))]
with zipfile.ZipFile(game, 'w', zipfile.ZIP_DEFLATED, compresslevel=7) as z:
    for f in sorted(files): z.write(f, os.path.relpath(f, build).replace('\\', '/'))
assert any(f.endswith('Padel.exe') for f in files); print(len(files), 'files', sum(map(os.path.getsize, files)) >> 20, 'MB ->', os.path.getsize(game) >> 20, 'MB')
# programs
common = [CSC, '/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/codepage:65001', '/win32icon:' + ico, '/win32manifest:' + os.path.join(here, 'app.manifest'), '/r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.IO.Compression.dll', '/resource:%s,side.jpg' % side]
remover = os.path.join(work, 'Uninstall.exe'); setup = os.path.join(out, 'PadelPro-Setup.exe'); src = os.path.join(here, 'Setup.cs')
for cmd in (common + ['/define:UNINSTALL', '/out:' + remover, src], common + ['/out:' + setup, '/resource:%s,game.zip' % game, '/resource:%s,remover' % remover, src]):
    r = subprocess.run(cmd, capture_output=True, text=True, errors='replace'); print(r.stdout.strip())
    if r.returncode: sys.exit('compile failed')
print(setup, os.path.getsize(setup) >> 20, 'MB')
