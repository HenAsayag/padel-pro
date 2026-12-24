"""macpack.py "<Padel Pro.app>" [out.zip] [extra files...]
Signs a Mac app made on Windows with an ad-hoc signature (no Apple account; Apple Silicon does not start unsigned code)
and packs it in a zip that keeps the Unix "may run" permissions. Also: macpack.py --check <app or Mach-O file>."""
import sys, os, struct, hashlib, plistlib, zipfile, re, time
FAT, M64, LC_SIG, LC_SEG = 0xCAFEBABE, 0xFEEDFACF, 0x1D, 0x19
up = lambda n, a: (n + a - 1) // a * a
sha = lambda b, k="sha256": hashlib.new(k, b).digest()

def is_code(path):
    with open(path, "rb") as f: h = f.read(4)
    return len(h) == 4 and (struct.unpack(">I", h)[0] == FAT or struct.unpack("<I", h)[0] == M64)

def slices(b):
    if struct.unpack_from(">I", b)[0] != FAT: return None, [(None, b)]
    n = struct.unpack_from(">I", b, 4)[0]; r = []
    for i in range(n):
        cpu, sub, off, size, al = struct.unpack_from(">5I", b, 8 + i * 20); r.append(((cpu, sub, al), b[off:off + size]))
    return n, r

def commands(b):
    magic, cpu, sub, kind, n, size, flags, _ = struct.unpack_from("<8I", b); assert magic == M64, hex(magic); at, r = 32, []
    for _ in range(n): c, s = struct.unpack_from("<2I", b, at); r.append((c, at, s)); at += s
    return kind, n, size, r

def layout(b):
    kind, n, size, cmds = commands(b); link = text = sig = None; first = len(b)
    for c, at, s in cmds:
        if c == LC_SEG:
            name = b[at + 8:at + 24].rstrip(b"\0"); vma, vms, fo, fs, _, _, ns, _ = struct.unpack_from("<4Q4I", b, at + 24)
            if name == b"__LINKEDIT": link = (at, vma, fo, fs)
            if name == b"__TEXT": text = (fo, fs)
            for k in range(ns):
                o = struct.unpack_from("<I", b, at + 72 + k * 80 + 48)[0]
                if o: first = min(first, o)
        if c == LC_SIG: sig = (at, *struct.unpack_from("<2I", b, at + 8))
    return kind, n, size, link, text, sig, first

def blob(magic, body): return struct.pack(">2I", magic, 8 + len(body)) + body

def directory(b, limit, ident, special, text, main):
    ident = ident.encode() + b"\0"; ns = max(special, default=0); hashes = b"".join(special.get(i, bytes(32)) for i in range(ns, 0, -1)); nc = up(limit, 4096) // 4096
    head = 88; hoff = head + len(ident) + ns * 32; total = hoff + nc * 32
    d = struct.pack(">2I", 0xFADE0C02, total) + struct.pack(">7I", 0x20400, 2, hoff, head, ns, nc, limit) + bytes((32, 2, 0, 12)) + struct.pack(">4I", 0, 0, 0, 0) + struct.pack(">4Q", 0, text[0], text[1], 1 if main else 0)
    assert len(d) == head, len(d)
    return d + ident + hashes + b"".join(sha(b[i:min(i + 4096, limit)]) for i in range(0, limit, 4096))

def sign_slice(b, ident, info=None, res=None):
    b = bytearray(b); kind, n, size, link, text, sig, first = layout(b)
    if sig: end = sig[1]; at = sig[0]
    else:
        end = len(b); at = 32 + size; assert at + 16 <= first, "no room for the signature command"
        struct.pack_into("<2I", b, at, LC_SIG, 16); struct.pack_into("<2I", b, 16, n + 1, size + 16)
    del b[end:]; b += bytes(up(end, 16) - end); limit = len(b); req = blob(0xFADE0C01, struct.pack(">I", 0)); special = {2: sha(req)}
    if info is not None: special[1] = sha(info)
    if res is not None: special[3] = sha(res)
    need = 12 + 3 * 8 + 88 + len(ident) + 1 + 3 * 32 + up(limit, 4096) // 4096 * 32 + len(req) + 8; room = up(need + 64, 16)
    struct.pack_into("<2I", b, at + 8, limit, room); la, vma, fo, fs = link; fs = limit + room - fo; struct.pack_into("<Q", b, la + 32, up(fs, 0x4000)); struct.pack_into("<Q", b, la + 48, fs)
    cd = directory(bytes(b), limit, ident, special, text, kind == 2); parts = [(0, cd), (2, req), (0x10000, blob(0xFADE0B01, b""))]; o = 12 + len(parts) * 8; index = body = b""
    for t, p in parts: index += struct.pack(">2I", t, o + len(body)); body += p
    s = struct.pack(">3I", 0xFADE0CC0, o + len(body), len(parts)) + index + body; assert len(s) <= room, (len(s), room)
    return bytes(b) + s + bytes(room - len(s)), sha(cd)[:20]

def sign_file(path, ident, info=None, res=None):
    b = open(path, "rb").read(); n, parts = slices(b); done = [(k, *sign_slice(p, ident, info, res)) for k, p in parts]
    if n is None: out = done[0][1]
    else:
        at, table, body = 8 + n * 20, b"", bytearray()
        for (cpu, sub, al), p, _ in done:
            al = max(al, 14); start = up(at + len(body), 1 << al); body += bytes(start - at - len(body)) + p; table += struct.pack(">5I", cpu, sub, start, len(p), al)
        out = struct.pack(">2I", FAT, n) + table + bytes(body)
    open(path, "wb").write(out); return [c for _, _, c in done]

RULES = {"^Resources/": True, r"^Resources/.*\.lproj/": {"optional": True, "weight": 1000.0}, r"^Resources/.*\.lproj/locversion.plist$": {"omit": True, "weight": 1100.0}, r"^Resources/Base\.lproj/": {"weight": 1010.0}, "^version.plist$": True}
RULES2 = {r".*\.dSYM($|/)": {"weight": 11.0}, r"^(.*/)?\.DS_Store$": {"omit": True, "weight": 2000.0}, "^(Frameworks|SharedFrameworks|PlugIns|Plug-ins|XPCServices|Helpers|MacOS|Library/(Automator|Spotlight|LoginItems))/": {"nested": True, "weight": 10.0}, "^.*": True, r"^Info\.plist$": {"omit": True, "weight": 20.0}, "^PkgInfo$": {"omit": True, "weight": 20.0}, "^Resources/": {"weight": 20.0}, r"^Resources/.*\.lproj/": {"optional": True, "weight": 1000.0}, r"^Resources/.*\.lproj/locversion.plist$": {"omit": True, "weight": 1100.0}, r"^Resources/Base\.lproj/": {"weight": 1010.0}, "^[^/]+$": {"nested": True, "weight": 10.0}, r"^embedded\.provisionprofile$": {"weight": 20.0}, r"^version\.plist$": {"weight": 20.0}}

def rule(rules, rel):
    best, w = None, -1.0
    for k, v in rules.items():
        if re.search(k, rel):
            q = 1.0 if v is True else v.get("weight", 1.0)
            if q > w: best, w = ({} if v is True else v), q
    return best

def sign_bundle(root):
    c = os.path.join(root, "Contents"); info = open(os.path.join(c, "Info.plist"), "rb").read(); p = plistlib.loads(info); exe = "MacOS/" + p["CFBundleExecutable"]; ident = p.get("CFBundleIdentifier") or p["CFBundleExecutable"]; files, files2, nested = {}, {}, {}
    for d, ds, fs in os.walk(c):
        for x in list(ds):   # a bundle inside: signed as a whole
            if os.path.exists(os.path.join(d, x, "Contents", "Info.plist")): ds.remove(x); nested[os.path.relpath(os.path.join(d, x), c).replace("\\", "/")] = sign_bundle(os.path.join(d, x))
        ds.sort()
        for x in sorted(fs):
            f = os.path.join(d, x); rel = os.path.relpath(f, c).replace("\\", "/")
            if rel == exe or rel.startswith("_CodeSignature/"): continue
            if is_code(f): h = sign_file(f, os.path.splitext(x)[0]); (nested.__setitem__(rel, h) if (rule(RULES2, rel) or {}).get("nested") else None)
            elif (rule(RULES2, rel) or {}).get("nested"): print("  WARNING: not code, in a code folder:", rel)
            if rel in nested: continue
            b = open(f, "rb").read(); r = rule(RULES, rel); r2 = rule(RULES2, rel)
            if r is not None and not r.get("omit"): files[rel] = {"hash": sha(b, "sha1"), "optional": True} if r.get("optional") else sha(b, "sha1")
            if r2 is not None and not r2.get("omit"): files2[rel] = {"hash": sha(b, "sha1"), "hash2": sha(b), **({"optional": True} if r2.get("optional") else {})}
    for k, h in nested.items(): files2[k] = {"cdhash": h[0], "requirement": " or ".join(f'cdhash H"{x.hex()}"' for x in h)}
    res = plistlib.dumps({"files": files, "files2": files2, "rules": RULES, "rules2": RULES2}); os.makedirs(os.path.join(c, "_CodeSignature"), exist_ok=True); open(os.path.join(c, "_CodeSignature", "CodeResources"), "wb").write(res)
    return sign_file(os.path.join(c, exe), ident, info, res)

CPU = {0x01000007: "Intel", 0x0100000C: "Apple"}
def check_file(path, info=None, res=None):
    """Reads a signature back, independent of how it was written, and computes every hash again."""
    out = []
    for _, b in slices(open(path, "rb").read())[1]:
        cpu = CPU.get(struct.unpack_from("<I", b, 4)[0], "?"); kind, n, size, link, text, sig, first = layout(b)
        if not sig: out.append((cpu, "NOT SIGNED")); continue
        s = b[sig[1]:sig[1] + sig[2]]; magic, ln, cnt = struct.unpack_from(">3I", s); assert magic == 0xFADE0CC0; bad = []; kinds = []; hashed = 0
        blobs = {t: s[o:o + struct.unpack_from(">I", s, o + 4)[0]] for t, o in (struct.unpack_from(">2I", s, 12 + i * 8) for i in range(cnt))}
        for t, d in blobs.items():
            if struct.unpack_from(">I", d)[0] != 0xFADE0C02: continue
            ver, fl, ho, io, ns, nc, lim = struct.unpack_from(">7I", d, 8); hs, ht, _, pg = d[36:40]; algo = {1: "sha1", 2: "sha256"}.get(ht)
            if not algo: continue
            kinds.append(f"{algo}{' ad-hoc' if fl & 2 else ''} '{d[io:d.index(0, io)].decode()}'"); H = lambda i: d[ho + i * hs:ho + i * hs + hs]; want = lambda x: sha(x, algo)[:hs]
            for i in range(nc):
                hashed += 1
                if H(i) != want(b[i << pg:min((i + 1) << pg, lim)]): bad.append(f"page {i}")
            for i, x in ((1, info), (2, blobs.get(2)), (3, res)):
                if x is not None and i <= ns and H(-i) != want(x): bad.append(f"special {i}")
            if lim != sig[1]: bad.append("limit")
        if link[2] + link[3] != len(b) or sig[1] + sig[2] != len(b): bad.append("linkedit")
        out.append((cpu, "BAD " + ",".join(bad[:4]) if bad else "ok", f"{hashed} hashes", *kinds))
    return out

def check(root):
    if os.path.isfile(root): print(os.path.basename(root), check_file(root)); return True
    c = os.path.join(root, "Contents"); info = open(os.path.join(c, "Info.plist"), "rb").read(); res = open(os.path.join(c, "_CodeSignature", "CodeResources"), "rb").read(); p = plistlib.loads(info); exe = "MacOS/" + p["CFBundleExecutable"]; seal = plistlib.loads(res)["files2"]; ok = True; seen = 0; code = 0
    for d, ds, fs in os.walk(c):
        for x in fs:
            f = os.path.join(d, x); rel = os.path.relpath(f, c).replace("\\", "/")
            if is_code(f):
                r = check_file(f, info if rel == exe else None, res if rel == exe else None); code += 1; good = all(q[1] == "ok" for q in r); ok &= good; print("  " if good else "  !!", rel, r)
            if rel in seal and "hash2" in seal[rel]: seen += 1; g = sha(open(f, "rb").read()) == seal[rel]["hash2"]; ok &= g; (None if g else print("  !! changed", rel))
            elif rel not in seal and rel not in (exe, "Info.plist", "PkgInfo", "_CodeSignature/CodeResources") and not any(rel.startswith(k + "/") for k in seal): ok = False; print("  !! not sealed", rel)
    print("SEAL", "ok" if ok else "BROKEN", seen, "files,", code, "programs"); return ok

def pack(app, out, extra):
    base = os.path.dirname(app); n = 0
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        def put(f, name):
            nonlocal n; run = is_code(f) if os.path.getsize(f) > 4 else False; i = zipfile.ZipInfo(name, time.localtime(os.path.getmtime(f))[:6]); i.create_system = 3; i.external_attr = (0o100755 if run else 0o100644) << 16; i.compress_type = zipfile.ZIP_DEFLATED; n += 1
            with open(f, "rb") as a, z.open(i, "w", force_zip64=False) as b:
                while True:
                    q = a.read(1 << 20)
                    if not q: break
                    b.write(q)
        for d, ds, fs in os.walk(app):
            ds.sort(); i = zipfile.ZipInfo(os.path.relpath(d, base).replace("\\", "/") + "/", time.localtime()[:6]); i.create_system = 3; i.external_attr = 0o40755 << 16 | 0x10; z.writestr(i, b"")
            for x in sorted(fs): put(os.path.join(d, x), os.path.relpath(os.path.join(d, x), base).replace("\\", "/"))
        for f in extra: put(f, os.path.basename(f))
    print("ZIP", out, n, "files", os.path.getsize(out) // 1048576, "MB")

if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] == "--check": sys.exit(0 if check(a[1]) else 1)
    f = os.path.join(a[0], "Contents", "Info.plist"); p = plistlib.load(open(f, "rb"))
    p["NSHighResolutionCapable"] = True   # sharp on Retina screens
    p["NSLocalNetworkUsageDescription"] = "To play with somebody in the same home. Not needed for a match between two homes."; open(f, "wb").write(plistlib.dumps(p))
    sign_bundle(a[0]); good = check(a[0])
    if not good: sys.exit("the signature is not right, nothing packed")
    if len(a) > 1: pack(a[0], a[1], a[2:])
