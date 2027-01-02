#!/usr/bin/env python3
"""构建 AstroLink 独立接口注入表盘（全新表盘，不复用「心情」表盘物料/路径/名称）。

产物：
  - astrolink_face_rw6.lua  —— 全新 Lua 表盘脚本（内嵌最小接口注入 ko 的 base64）
  - astrolink-face-rw6.bin  —— 全新表盘容器：
        pkgName  : 参数指定（12 位数字，不与既有 Chaos/Mood 冲突）
        脚本路径 : _lua/astrolink/astrolink.lua（RW6 约定 _lua/<n>/<n>.lua）
        文件链   : 只含本表盘自己的脚本 + 最小 ko 记录（无 mood 字体/图标等资源）
        头部标识 : 名称字段 → AstroLink；四个小组件名改为 AstroLink 语义
用法：
  python3 build_face.py <template.bin> <p65_astrolink.ko> <out.bin> <out.lua> [pkgName]
"""
import base64
import hashlib
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)

MAGIC = 0x1234A55A
RECORD_LEN = 20
FIRST_RECORD = 0xA477
B64_LINE = 4000

OLD_PKG = b'979820266666'
NEW_PKG = b'979820266946'
LUA_NAME = b'_lua/astrolink/astrolink.lua'
KO_NAME = b'_lua/astrolink/astrolink_ko.bin'

# 头部名称字段（各 64B，零填充）：模板原为「样式1」
NAME_FIELDS = (0x110, 0x1C0)
NEW_NAME = b'AstroLink'
OLD_NAME = '样式1'.encode('utf-8')

# 头部小组件名三语串（字节长度必须与原串完全相同，避免破坏头部内偏移表）
REPLACEMENTS = [
    (0xC6C, 'Mood心情心情'.encode('utf-8'), 'Link接口介面'.encode('utf-8')),
    (0xC90, 'Stress压力壓力'.encode('utf-8'), 'Inject注入接入'.encode('utf-8')),
    (0xCB6, 'Steps步数步數'.encode('utf-8'), 'State状态狀態'.encode('utf-8')),
    (0xCDB, 'Heart rate心率心率'.encode('utf-8'), 'Astro Link桥接橋接'.encode('utf-8')),
]


def die(m):
    print('ERROR:', m, file=sys.stderr)
    sys.exit(2)


def make_b64_block(s, line=B64_LINE):
    chunks = [s[i:i + line] for i in range(0, len(s), line)]
    out = []
    for i, c in enumerate(chunks):
        out.append(('  "' if i == 0 else '  .. "') + c + '"')
    return '\n' + '\n'.join(out)


def read_records(blob, start):
    out = []
    p = start
    while p < len(blob):
        dl = blob[p] | (blob[p + 1] << 8) | (blob[p + 2] << 16)
        nl = blob[p + 3]
        if not (4 <= nl <= 60):
            die('坏记录 name_len @%#x' % p)
        if blob[p + 4:p + RECORD_LEN] != b'\0' * 16:
            die('坏记录 保留位非零 @%#x' % p)
        name = blob[p + RECORD_LEN:p + RECORD_LEN + nl]
        d0 = p + RECORD_LEN + nl
        d1 = d0 + dl
        if d1 > len(blob):
            die('坏记录越界 %r' % name)
        out.append([name, blob[d0:d1]])
        p = d1
    if p != len(blob):
        die('链没走到尾')
    return out


def pack_record(name, data):
    if not (4 <= len(name) <= 60):
        die('名字长度越界 %r' % name)
    head = bytearray(RECORD_LEN)
    head[0:3] = struct.pack('<I', len(data))[:3]
    head[3] = len(name)
    return bytes(head) + name + data


def main():
    if len(sys.argv) not in (5, 6):
        die('用法: build_face.py <template.bin> <p65_astrolink.ko> <out.bin> <out.lua> [pkgName]')
    tpl, kop, outbin, outlua = sys.argv[1:5]
    new_pkg = sys.argv[5].encode('ascii') if len(sys.argv) == 6 else NEW_PKG
    if len(new_pkg) != 12 or not new_pkg.isdigit():
        die('pkgName 必须是 12 位数字: %r' % new_pkg)

    blob = open(tpl, 'rb').read()
    ko = open(kop, 'rb').read()
    if ko[:4] != b'\x7fELF':
        die('ko 不是 ELF')
    magic, ver = struct.unpack_from('<II', blob, 0)
    if magic != MAGIC:
        die('模板魔数不对 %#x' % magic)
    if blob[0x28:0x34] != OLD_PKG:
        die('模板 pkgName 期望 %s 实际 %r' % (OLD_PKG, blob[0x28:0x34]))

    # ---- 生成 Lua（全新脚本，替换 @@KO@@）----
    tmpl_lua = open(os.path.join(ROOT, 'lua', 'astrolink_face.lua.in'), 'rb').read().decode('utf-8')
    if '@@KO@@' not in tmpl_lua:
        die('lua 模板缺 @@KO@@')
    lua = tmpl_lua.replace('@@KO@@', make_b64_block(base64.b64encode(ko).decode('ascii')))
    lua_bytes = lua.encode('utf-8')
    open(outlua, 'wb').write(lua_bytes)

    # ---- 重建头部（new 身份）----
    head = bytearray(blob[:FIRST_RECORD])
    head[0x28:0x34] = new_pkg
    for off in NAME_FIELDS:
        cur = bytes(head[off:off + len(OLD_NAME)])
        if cur != OLD_NAME:
            die('名称字段 @%#x 不是模板原名: %r' % (off, cur))
        field = bytearray(head[off:off + 64])
        field[:] = b'\0' * 64
        field[:len(NEW_NAME)] = NEW_NAME
        head[off:off + 64] = field
    for off, old, new in REPLACEMENTS:
        if len(old) != len(new):
            die('替换串长度不一致 @%#x: %d vs %d' % (off, len(old), len(new)))
        if bytes(head[off:off + len(old)]) != old:
            die('小组件名字段 @%#x 不匹配: %r' % (off, bytes(head[off:off + len(old)])))
        head[off:off + len(new)] = new

    # ---- 全新文件链：只有本表盘脚本 + 最小 ko（不继承 mood 字体/图标等资源）----
    chain = pack_record(LUA_NAME, lua_bytes) + pack_record(KO_NAME, ko)
    out = bytes(head) + chain
    open(outbin, 'wb').write(out)

    # ---- 回读校验 ----
    recs = read_records(open(outbin, 'rb').read(), FIRST_RECORD)
    got = dict(recs)
    assert [n for n, _ in recs] == [LUA_NAME, KO_NAME], [n for n, _ in recs]
    assert got[LUA_NAME] == lua_bytes and got[KO_NAME] == ko
    assert out[0x28:0x34] == new_pkg
    assert b'Mood' not in out[:FIRST_RECORD] and b'mood' not in out[:FIRST_RECORD]
    for off in NAME_FIELDS:
        assert out[off:off + len(NEW_NAME)] == NEW_NAME

    print('template : %d' % len(blob))
    print('pkgName  : %s' % new_pkg.decode())
    print('lua      : %s  %d bytes' % (LUA_NAME.decode(), len(lua_bytes)))
    print('ko       : %d bytes' % len(ko))
    print('bin      : %s  %d bytes' % (outbin, len(out)))
    print('sha256   : %s' % hashlib.sha256(out).hexdigest())
    print('records  : %d' % len(recs))
    for n, d in recs:
        print('   %-40s %d' % (n.decode('latin1'), len(d)))


if __name__ == '__main__':
    main()
