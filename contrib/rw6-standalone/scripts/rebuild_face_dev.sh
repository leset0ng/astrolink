#!/usr/bin/env bash
# 重新生成 AstroLink 表盘（LuaDevTemplate 工程）：
#   1) 把 p65_astrolink.ko base64 注入 main.lua 模板
#   2) 用 facecomp（Compiler.exe 的 Linux/跨平台移植版）按 .fprj 打包 .face
#   3) 按 set_face_id.ps1 规则写入 watchfaceId（offset 40，长度 byte[5]=10）
# 用法：bash scripts/rebuild_face_dev.sh [watchfaceId]
set -euo pipefail
HERE="$(cd "$(dirname "$0")/.." && pwd)"
FACE="$HERE/face-luadev"
ID="${1:-1920266946}"
KO="$HERE/p65_astrolink.ko"

python3 - "$HERE/lua/astrolink_face_template_dev.lua.in" "$KO" "$FACE/watchface/fprj/app/lua/main.lua" <<'PY'
import base64, sys
tpl, kop, outp = sys.argv[1:4]
ko = open(kop, 'rb').read()
b64 = base64.b64encode(ko).decode('ascii')
lines = [b64[i:i + 4000] for i in range(0, len(b64), 4000)]
block = '\n'.join(('  "' if i == 0 else '  .. "') + c + '"' for i, c in enumerate(lines))
s = open(tpl, encoding='utf-8').read().replace('@@KO@@', block)
open(outp, 'w', encoding='utf-8').write(s)
print('[face] main.lua =', len(s.encode('utf-8')), 'B (ko', len(ko), 'B)')
PY

DLL="$HERE/tools/facecomp-linux/bin/Release/net6.0/facecomp.dll"
if [ ! -f "$DLL" ]; then
  echo "[face] build facecomp ..."
  (cd "$HERE/tools/facecomp-linux" && dotnet build -c Release -v q >/dev/null)
fi

mkdir -p "$FACE/watchface/fprj/output" "$FACE/bin"
dotnet "$DLL" -b "$FACE/watchface/fprj/AstroLink.fprj" "$FACE/bin" "AstroLink.face" "$ID"

python3 - "$FACE/bin/AstroLink.face" "$ID" <<'PY'
import sys
p, wid = sys.argv[1], sys.argv[2].encode('ascii')
d = bytearray(open(p, 'rb').read())
assert d[:4] == bytes([0x5A, 0xA5, 0x34, 0x12])
assert len(wid) <= 10
d[5] = 10
d[40:50] = b'\0' * 10
d[40:40 + len(wid)] = wid
open(p, 'wb').write(d)
print('[face] patched id =', bytes(d[40:50]).split(b'\0')[0].decode())
PY
