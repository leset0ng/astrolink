#!/usr/bin/env bash
# p65_astrolink build.sh —— 独立接口注入模块（不含 Chaos 应用/UI）
# thumbv8m.main-none-eabi + build-std + rust-lld -r + merge_sections + fix_ko_layout + ko_entry_patch
# 用法：bash build.sh [alink-arm|alink-full|空]
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$HERE"
SYSROOT="$(rustc +nightly --print sysroot)"
LLD="$SYSROOT/lib/rustlib/x86_64-unknown-linux-gnu/bin/ld.lld"
if [ ! -x "$LLD" ]; then
  RLLD="$SYSROOT/lib/rustlib/x86_64-unknown-linux-gnu/bin/rust-lld"
  [ -x "$RLLD" ] && { ln -sf "$RLLD" "$LLD"; }
fi
[ -x "$LLD" ] || LLD="$(command -v ld.lld)"

TARGET=thumbv8m.main-none-eabi
OUT="$HERE/target/$TARGET/release"
FEATURES="${1:-}"

export RUSTFLAGS="-C link-arg=-fuse-ld=lld"
echo "[build] cargo build --release ($TARGET) features=$FEATURES"
(cd "$HERE" && cargo +nightly build --release --target "$TARGET" \
  -Z build-std=core,alloc \
  -Z build-std-features=compiler-builtins-mem \
  ${FEATURES:+--features "$FEATURES"})

STATIC="$OUT/libp65_astrolink.a"
if [ ! -f "$STATIC" ]; then
  echo "error: no staticlib in $OUT" >&2
  exit 1
fi

echo "[build] rust-lld -r relocatable link"
"$LLD" -r -o "$HERE/p65_astrolink.ko.raw" \
  --gc-sections -u module_main \
  -T "$ROOT/scripts/merge_sections.ld" \
  "$STATIC"

echo "[build] fix section layout"
python3 "$ROOT/scripts/fix_ko_layout.py" "$HERE/p65_astrolink.ko.raw" "$HERE/p65_astrolink.ko.laid"

echo "[build] patch e_entry -> module_main"
python3 "$ROOT/scripts/ko_entry_patch.py" "$HERE/p65_astrolink.ko.laid" "$HERE/p65_astrolink.ko"

echo "[build] verify"
python3 - "$HERE/p65_astrolink.ko" <<'PY'
import struct,sys
d=open(sys.argv[1],'rb').read()
e_entry,=struct.unpack_from('<I',d,0x18)
print(f"  ko size={len(d)} e_entry=0x{e_entry:X}")
PY
echo "[build] done: $HERE/p65_astrolink.ko"
