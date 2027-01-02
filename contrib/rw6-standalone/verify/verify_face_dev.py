#!/usr/bin/env python3
"""AstroLink LuaDevTemplate 版 .face 产物审计。
用法：verify_face_dev.py <AstroLink.face> <main.lua> <preview.png> <p65_astrolink.ko>
检查：
  - 魔数 0x1234A55A；byte5=10；offset 40 = watchfaceId；header version = 0x0800 (DefaultPacker 对 DeviceType 465 走 10 项新设备表：SetDWord(16, 2048))
  - 预览块：dword32 指向偏移；宽高 = 432x514；MiBand8Pro RLE 解码后与 preview.png 逐像素一致（BGRA）
  - face 内嵌 main.lua 与源文件逐字节一致；Lua 内嵌 KO_B64 解码 == ko
  - ko：ELF、e_entry == module_main、UND 仅 0 号空项、无 Chaos 模块符号/字符串
"""
import base64
import os
import re
import struct
import subprocess
import sys

face_p, lua_p, png_p, ko_p = sys.argv[1:5]
d = open(face_p, 'rb').read()
lua = open(lua_p, 'rb').read()
ko = open(ko_p, 'rb').read()

fails = []


def check(cond, msg):
    print(('  OK   ' if cond else '  FAIL ') + msg)
    if not cond:
        fails.append(msg)


check(d[:4] == bytes([0x5A, 0xA5, 0x34, 0x12]), 'magic 0x1234A55A')
check(d[5] == 10, 'faceId length byte = 10')
fid = d[40:50].split(b'\0')[0].decode('ascii', 'replace')
check(fid == '1920266946', 'watchfaceId = %s' % fid)
check(struct.unpack_from('<I', d, 16)[0] == 0x0800, 'container version 0x0800 (DeviceType 465 -> 2048)')

# ---- 预览块 ----
pv = struct.unpack_from('<I', d, 32)[0]
check(0 < pv < len(d), 'preview offset 0x%X' % pv)
hdr = d[pv:pv + 12]
w, h, ln = struct.unpack_from('<HHI', hdr, 4)
check((w, h) == (432, 514), 'preview size %dx%d == 432x514' % (w, h))
check(pv + 12 + ln <= len(d), 'preview block in range')
comp = d[pv + 12:pv + 12 + ln]
check(comp[:4] == bytes([0xE0, 0x21, 0xA5, 0x5A]), 'MiBand8Pro RLE magic')
dw = struct.unpack_from('<I', comp, 4)[0]
dest = dw >> 4
rec = dw & 0xF
rle = comp[8:]
out = bytearray(dest)
i = o = 0
while i < len(rle):
    b = rle[i]
    i += 1
    if (b & 0x80) == 0:
        n = b & 0x7F
        if i + rec > len(rle):
            break
        chunk = rle[i:i + rec]
        i += rec
        for _ in range(n):
            out[o:o + rec] = chunk
            o += rec
    else:
        n = b & 0x7F
        for _ in range(n):
            if i + rec > len(rle):
                break
            out[o:o + rec] = rle[i:i + rec]
            o += rec
            i += rec
check(o == w * h * 4 == dest, 'preview RLE decoded %d/%d' % (o, w * h * 4))
try:
    from PIL import Image
    src = Image.open(png_p).convert('RGBA')
    gen = Image.frombuffer('RGBA', (w, h), bytes(out), 'raw', 'BGRA', 0, 1)
    check(list(src.size) == [w, h] and src.tobytes() == gen.tobytes(),
          'preview pixels == preview.png (BGRA round-trip)')
except Exception as e:  # noqa: BLE001
    check(False, 'PIL compare failed: %s' % e)

# ---- 内嵌 main.lua ----
check(lua in d, 'main.lua (%d B) embedded byte-exact in face' % len(lua))
m = re.search(rb'local KO_B64 =((?:\s*(?:\.\. )?"[A-Za-z0-9+/=]+")+)', lua)
if not m:
    check(False, 'KO_B64 block not found in main.lua')
else:
    chunks = re.findall(rb'"([A-Za-z0-9+/=]+)"', m.group(1))
    dec = base64.b64decode(b''.join(chunks))
    check(dec == ko, 'KO_B64 decode == p65_astrolink.ko (%d B)' % len(dec))

# ---- ko ----
check(ko[:4] == b'\x7fELF', 'ko is ELF')
try:
    out_s = subprocess.check_output(['readelf', '-sW', ko_p], text=True)
    syms, und = {}, []
    for line in out_s.splitlines():
        f = line.split()
        if len(f) >= 7 and f[0].rstrip(':').isdigit():
            if f[6] == 'UND':
                und.append(f[7] if len(f) > 7 else '')
            elif len(f) >= 8:
                syms[f[7]] = int(f[1], 16)
    check(und == [''], 'ko UND only null entry')
    e_entry = struct.unpack_from('<I', ko, 0x18)[0]
    check(syms.get('module_main') == e_entry, 'ko e_entry 0x%X == module_main' % e_entry)
    bad = [n for n in syms if any(k in n for k in ('extblur', 'shot_', 'build_page', 'chaos_tick', 'qnes', 'eb_', 'Chaos'))]
    check(not bad, 'no Chaos symbols in ko')
except Exception as e:  # noqa: BLE001
    check(False, 'readelf failed: %s' % e)

print('verdict:', 'ALL FACE DEV CHECKS PASSED' if not fails else 'FAILED: %d' % len(fails))
sys.exit(0 if not fails else 1)
