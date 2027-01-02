#!/usr/bin/env python3
"""把 LuaDevTemplate 版脚本装入 RW6 原生资源包（0x0903 容器，即原表盘/安装器同族格式）。

背景：Compiler.exe 产出的 .face（0x0701 容器）在 RW6 上被系统判「资源无效或不支持」，
      而 RW6 实际运行的是 0x0903 Vela 资源包（魔数 0x1234A55A / ver 0x0903 / pkgName /
      widget 表 / 预览块 + 文件记录链）。

本脚本只做「换脚本」：
  header 0x00..0xA477：取自 AstroLink 表盘头模板（名称 AstroLink / pkgName 979820266946）
  记录链：_lua/astrolink/astrolink.lua  = LuaDevTemplate 工程生成的 main.lua
          _lua/astrolink/astrolink_ko.bin = p65_astrolink.ko

用法：python3 build_face_rw6.py <header.bin> <main.lua> <p65_astrolink.ko> <out.bin> [pkgName]
"""
import os
import struct
import sys

MAGIC = 0x1234A55A
FIRST_RECORD = 0xA477
LUA_NAME = b'_lua/astrolink/astrolink.lua'
KO_NAME = b'_lua/astrolink/astrolink_ko.bin'
PKG = b'979820266946'


def die(msg):
    print('ERROR:', msg, file=sys.stderr)
    sys.exit(2)


def pack_record(name, data):
    if not (4 <= len(name) <= 60):
        die('记录名长度越界: %r' % name)
    if len(data) >= (1 << 24):
        die('记录数据 >16MB: %r' % name)
    head = bytearray(20)
    head[0:3] = struct.pack('<I', len(data))[:3]
    head[3] = len(name)
    return bytes(head) + name + data


def main():
    if len(sys.argv) not in (5, 6):
        die('用法: build_face_rw6.py <header.bin> <main.lua> <p65_astrolink.ko> <out.bin> [pkgName]')
    hp, lp, kp, outp = sys.argv[1:5]
    new_pkg = sys.argv[5].encode('ascii') if len(sys.argv) == 6 else PKG
    if len(new_pkg) != 12 or not new_pkg.isdigit():
        die('pkgName 必须是 12 位数字: %r' % new_pkg)
    head = open(hp, 'rb').read()
    lua = open(lp, 'rb').read()
    ko = open(kp, 'rb').read()

    magic, = struct.unpack_from('<I', head, 0)
    ver, = struct.unpack_from('<I', head, 16)
    if magic != MAGIC or ver != 0x0903:
        die('header 不是 0x0903 资源包: magic=%#x ver=%#x' % (magic, ver))
    if len(head) != FIRST_RECORD:
        die('header 长度应为 0x%X，实际 0x%X' % (FIRST_RECORD, len(head)))
    if head[0x28:0x34] != PKG:
        die('header pkgName 不对: %r' % head[0x28:0x34])
    head = bytearray(head)
    head[0x28:0x34] = new_pkg
    head = bytes(head)
    if ko[:4] != b'\x7fELF':
        die('ko 不是 ELF')

    out = bytes(head) + pack_record(LUA_NAME, lua) + pack_record(KO_NAME, ko)
    open(outp, 'wb').write(out)
    print('[rw6] %s = %d B (lua %d B, ko %d B)' % (outp, len(out), len(lua), len(ko)))


if __name__ == '__main__':
    main()
