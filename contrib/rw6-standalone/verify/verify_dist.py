#!/usr/bin/env python3
"""AstroLink 独立表盘产物审计：
  - 表盘容器魔数 / pkgName / 记录链只含 2 条记录并恰好走到文件尾
  - 记录内容与独立文件（astrolink_face_rw6.lua / p65_astrolink.ko）逐字节一致
  - Lua 内嵌 KO_B64 解码后与 p65_astrolink.ko 逐字节一致
  - 头部名称字段 = AstroLink；头部无 Mood/心情/chaos/样式1 残留
  - ko ELF：e_entry == module_main，无 UND 符号，无 Chaos 模块符号
用法：python3 verify_dist.py <astrolink-face-rw6.bin> <astrolink_face_rw6.lua> <p65_astrolink.ko>
"""
import base64
import re
import struct
import sys

MAGIC = 0x1234A55A
FIRST_RECORD = 0xA477
PKG = b'979820266946'
LUA_NAME = b'_lua/astrolink/astrolink.lua'
KO_NAME = b'_lua/astrolink/astrolink_ko.bin'

binp, luap, kop = sys.argv[1:4]
blob = open(binp, 'rb').read()
lua = open(luap, 'rb').read()
ko = open(kop, 'rb').read()

fails = []


def check(cond, msg):
    print(('  OK   ' if cond else '  FAIL ') + msg)
    if not cond:
        fails.append(msg)


magic, _ = struct.unpack_from('<II', blob, 0)
check(magic == MAGIC, 'magic 0x%08X' % magic)
check(blob[0x28:0x34] == PKG, 'pkgName = %s' % blob[0x28:0x34].decode('latin1'))

# ---- 记录链 ----
q = FIRST_RECORD
recs = []
while q < len(blob):
    dl = blob[q] | (blob[q + 1] << 8) | (blob[q + 2] << 16)
    nl = blob[q + 3]
    if not (4 <= nl <= 60) or blob[q + 4:q + 20] != b'\0' * 16:
        check(False, '坏记录头 @%#x' % q)
        break
    name = blob[q + 20:q + 20 + nl]
    d0 = q + 20 + nl
    recs.append((name, blob[d0:d0 + dl]))
    q = d0 + dl
check(q == len(blob), '记录链走到文件尾 (%#x == %#x)' % (q, len(blob)))
check([n for n, _ in recs] == [LUA_NAME, KO_NAME],
      '记录名 = %r' % [n.decode('latin1') for n, _ in recs])
got = dict(recs)
check(got.get(LUA_NAME) == lua, 'bin 内 Lua == astrolink_face_rw6.lua (%d B)' % len(lua))
check(got.get(KO_NAME) == ko, 'bin 内 ko == p65_astrolink.ko (%d B)' % len(ko))

# ---- Lua 内嵌 ko ----
m = re.search(rb'local KO_B64 =((?:\s*(?:\.\. )?"[A-Za-z0-9+/=]+")+)', lua)
if not m:
    check(False, 'Lua 中找不到 KO_B64 块')
else:
    chunks = re.findall(rb'"([A-Za-z0-9+/=]+)"', m.group(1))
    dec = base64.b64decode(b''.join(chunks))
    check(dec == ko, 'Lua KO_B64 解码 == p65_astrolink.ko (%d B)' % len(dec))

# ---- 头部 ----
head = blob[:FIRST_RECORD]
check(head[0x110:0x110 + 9] == b'AstroLink' and head[0x1C0:0x1C0 + 9] == b'AstroLink',
      '名称字段 0x110/0x1C0 = AstroLink')
for pat in (b'Mood', b'mood', b'chaos', b'Chaos', '样式1'.encode('utf-8'), b'_lua/'):
    check(pat not in head, '头部无 %r 残留' % pat)
check(blob.count(b'\x7fELF') == 1, 'bin 内仅 1 处 ELF 头')

# ---- ko ELF ----
check(ko[:4] == b'\x7fELF', 'ko 为 ELF')
e_entry, = struct.unpack_from('<I', ko, 0x18)
try:
    out = __import__('subprocess').check_output(
        ['readelf', '-sW', kop], text=True)
    syms = {}
    und = []
    for line in out.splitlines():
        f = line.split()
        if len(f) >= 7 and f[0].rstrip(':').isdigit():
            if f[6] == 'UND':
                und.append(f[7] if len(f) > 7 else '')
            elif len(f) >= 8:
                syms[f[7]] = int(f[1], 16)
    check(und == [''], 'UND 符号仅 0 号空项 (%r)' % und)
    check(syms.get('module_main') == e_entry,
          'e_entry 0x%X == module_main 0x%X' % (e_entry, syms.get('module_main', 0)))
    bad = [n for n in syms if any(k in n for k in
           ('extblur', 'shot_', 'build_page', 'chaos_tick', 'qnes', 'eb_', 'Chaos'))]
    check(not bad, '无 Chaos 模块符号残留')
except Exception as e:  # noqa: BLE001
    check(False, 'readelf 分析失败: %s' % e)

for pat in (b'qnes', b'extblur', b'chaos'):
    check(pat not in ko.lower(), 'ko 内无 %r' % pat)

print('verdict:', 'ALL DIST CHECKS PASSED' if not fails else 'FAILED: %d' % len(fails))
sys.exit(0 if not fails else 1)
