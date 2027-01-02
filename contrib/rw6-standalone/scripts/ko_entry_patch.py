#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""ko_entry_patch.py — 把 p65（Redmi Watch 6）modlib 模块的 ELF 头 e_entry 补到 module_main。

背景（见 docs/Chaos_RW6移植_20261018.md §装载器口径定案）:
  - p65 的 modlib 拿 ELF 头的 e_entry 当模块入口（lsmod 的 INIT 列即由此解析）。
  - rust-lld -r 产物的 e_entry 恒为 0，insmod 一跳就死在 0，直接把手表挂死。
  - 把 e_entry 设成符号 module_main 的 st_value（节内偏移，Thumb 位已置）即可。

用法: python ko_entry_patch.py <in.ko> [out.ko]  (默认原地覆盖)
"""
import struct
import sys


def fix(path, out=None):
    out = out or path
    d = bytearray(open(path, 'rb').read())

    # ---- ELF32 头 ----
    e_shoff, = struct.unpack_from('<I', d, 0x20)
    e_shentsize, e_shnum, e_shstrndx = struct.unpack_from('<HHH', d, 0x2E)

    # ---- 遍历节表 ----
    symtab = None
    strtab = None
    shstr = None
    for i in range(e_shnum):
        off = e_shoff + i * e_shentsize
        name_off, typ, flags, addr, offset, size, link, info, entsize = \
            struct.unpack_from('<9I', d, off)
        if typ == 3:  # SHT_STRTAB
            if i == e_shstrndx:
                shstr = (offset, size)
            else:
                strtab = (offset, size)
        elif typ == 2:  # SHT_SYMTAB
            symtab = (offset, size, link)

    if symtab is None:
        raise SystemExit("error: no .symtab in %s" % path)
    if shstr is None:
        raise SystemExit("error: no section string table")

    def cstr(tab, n):
        off, size = tab
        end = d.index(b'\x00', off + n, off + size)
        return bytes(d[off + n:end]).decode()

    # strtab 由 symtab 的 sh_link 指向；若上面的遍历没抓到（比如符号串表就是 shstrtab 之外
    # 的另一张 SHT_STRTAB），再按 sh_link 兜底取一次。
    sym_off, sym_size, sym_link = symtab
    if strtab is None:
        str_off, = struct.unpack_from('<I', d, e_shoff + sym_link * e_shentsize + 0x10)
        str_size, = struct.unpack_from('<I', d, e_shoff + sym_link * e_shentsize + 0x14)
        strtab = (str_off, str_size)

    target = None
    n = sym_size // 16
    for i in range(n):
        e = sym_off + i * 16
        st_name, st_value = struct.unpack_from('<II', d, e)
        if cstr(strtab, st_name) == 'module_main':
            target = st_value
            break

    if target is None:
        raise SystemExit("error: symbol 'module_main' not found in %s" % path)

    struct.pack_into('<I', d, 0x18, target)
    open(out, 'wb').write(bytes(d))
    print("patched %s: e_entry = 0x%X (module_main st_value)" % (out, target))


if __name__ == '__main__':
    fix(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
