#!/usr/bin/env bash
# AstroLink 独立表盘验证入口
# 用法：bash verify/run.sh [dist_dir]
#   默认 dist_dir = <repo>/dist
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/.." && pwd)"
if [ $# -ge 1 ]; then
  DIST="$1"
elif [ -d "$ROOT/dist" ]; then
  DIST="$ROOT/dist"
else
  DIST="$ROOT"
fi

echo "== [1/3] dist 审计 =="
python3 "$HERE/verify_dist.py" \
  "$DIST/astrolink-face-rw6.bin" \
  "$DIST/astrolink_face_rw6.lua" \
  "$ROOT/p65_astrolink.ko"

echo "== [2/3] Lua 表盘离线模拟（mock lvgl/insmod）=="
python3 "$HERE/sim_face.py" "$DIST/astrolink_face_rw6.lua" "$ROOT/p65_astrolink.ko"

echo "== [3/3] 宿主回归（selftest 19/0 + Primitive 契约 + p65_abi 表）=="
bash "$HERE/test_astrolink_host.sh"

echo "ALL ASTROLINK VERIFY PASSED"
