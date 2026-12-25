#!/usr/bin/env python3
"""Turn a notification's raw "image-data" (iiibiiay, as JSON from busctl) into a PNG.
usage: notif-img.py IN.json OUT.png   — also clears notif-*.png older than 10 minutes."""
import glob, json, os, struct, sys, time, zlib

src, out = sys.argv[1], sys.argv[2]
w, h, rs, alpha, bps, ch, data = json.load(open(src))
if bps != 8 or ch not in (3, 4) or w <= 0 or h <= 0 or w * h > 4096 * 4096:
    sys.exit(1)
data = bytes(data)
rows = b"".join(b"\x00" + data[y * rs: y * rs + w * ch] for y in range(h))

def chunk(t, body):
    return struct.pack(">I", len(body)) + t + body + struct.pack(">I", zlib.crc32(t + body) & 0xFFFFFFFF)

png = (b"\x89PNG\r\n\x1a\n"
       + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6 if ch == 4 else 2, 0, 0, 0))
       + chunk(b"IDAT", zlib.compress(rows, 6)) + chunk(b"IEND", b""))
tmp = out + ".part"
with open(tmp, "wb") as f:
    f.write(png)
os.replace(tmp, out)
for old in glob.glob(os.path.join(os.path.dirname(out), "notif-*.png")):
    if old != out and time.time() - os.path.getmtime(old) > 600:
        os.remove(old)
