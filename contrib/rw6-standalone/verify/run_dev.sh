#!/usr/bin/env bash
# AstroLink 表盘（LuaDevTemplate 版）验证入口
# 用法：bash verify/run.sh [face_dir]
#   face_dir 默认 = <repo>/face-luadev
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/.." && pwd)"
if [ $# -ge 1 ]; then
  FACEDIR="$1"
elif [ -d "$ROOT/AstroLink-luadev" ]; then
  FACEDIR="$ROOT/AstroLink-luadev"
else
  FACEDIR="$ROOT/face-luadev"
fi

FACE="$ROOT/AstroLink.face"
[ -f "$FACE" ] || FACE="$FACEDIR/bin/AstroLink.face"

echo "== [1/3] .face 产物审计 =="
python3 "$HERE/verify_face_dev.py" \
  "$FACE" \
  "$FACEDIR/watchface/fprj/app/lua/main.lua" \
  "$FACEDIR/watchface/fprj/images/preview.png" \
  "$ROOT/p65_astrolink.ko"

echo "== [2/3] Lua 表盘离线模拟（mock lvgl per Vela docs / insmod）=="
python3 "$HERE/sim_face_dev.py" "$FACEDIR/watchface/fprj/app/lua/main.lua" "$ROOT/p65_astrolink.ko"

echo "== [3/3] 宿主回归（selftest + Primitive 契约 + p65_abi 表）=="
bash "$HERE/test_astrolink_host.sh"

echo "ALL ASTROLINK DEV VERIFY PASSED"
