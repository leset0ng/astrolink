#!/usr/bin/env bash
# 宿主机回归：编译本工程的 astrolink 源码（含 protocol/core/runtime/js_api/selftest），
# 跑 selftest::run() 与 canopus.astrolink 原语契约测试。
set -euo pipefail
HERE="$(cd "$(dirname "$0")/.." && pwd)"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT
# 交付目录没有展开 src/ 时，自动从同目录源码包解出到临时目录
if [ ! -f "$HERE/src/astrolink/mod.rs" ]; then
  TARBALL="$(ls "$HERE"/*-src.tar.gz 2>/dev/null | head -n1 || true)"
  if [ -n "$TARBALL" ]; then
    tar -xzf "$TARBALL" -C "$TMP"
    HERE="$TMP/p65-astrolink"
  fi
fi
mkdir -p "$TMP/src"
cat > "$TMP/Cargo.toml" <<'EOF'
[package]
name = "astrolink-hosttest"
version = "0.1.0"
edition = "2021"
EOF
cat > "$TMP/src/lib.rs" <<EOF
#![allow(dead_code)]
pub const FW_OPEN: usize = 0;
pub const FW_READ: usize = 0;
pub const FW_WRITE: usize = 0;
pub const FW_CLOSE: usize = 0;

#[path = "$HERE/src/astrolink/mod.rs"]
pub mod astrolink;

#[cfg(test)]
mod tests {
    use crate::astrolink::api::*;
    use crate::astrolink::js_api::*;

    static MOCK_ADAPTER: Adapter = Adapter {
        capabilities: || Capabilities {
            supported: true,
            max_links: 16,
            max_service_id_bytes: 64,
            max_advertising_data_bytes: 8,
        },
        create_session: |_owner, service| {
            if service == b"bad" { Err(ERROR_INVALID_ARGUMENT) } else { Ok(42) }
        },
        request: |_owner, op, handle, _token, data, peer, flag| {
            if op == OP_SEND && handle == 9 && data == b"hi" && peer.is_empty() && flag {
                Ok(())
            } else {
                Err(ERROR_BUSY)
            }
        },
        close_owner: |_owner| {},
        next_event: |_owner, event| {
            event.kind = EVENT_DATA;
            event.link = 5;
            event.data_len = 2;
            event.data[0] = b'o';
            event.data[1] = b'k';
            true
        },
    };

    #[test]
    fn selftest_passes() {
        let (p, f) = crate::astrolink::selftest::run();
        assert_eq!((p, f), (19, 0), "passed={p} failed_mask={f:#x}");
    }

    #[test]
    fn primitive_surface_matches_contract() {
        let mut prim = Primitive::new(&MOCK_ADAPTER);
        let owner = prim.open_owner().unwrap();
        match prim.invoke(owner, 0, 0, &[]) {
            Reply::Capabilities(c) => assert!(c.supported && c.max_links == 16),
            _ => panic!("expected capabilities"),
        }
        assert_eq!(prim.invoke(owner, 1, 1, &[JsArg::String(b"chat")]), Reply::Int(42));
        assert_eq!(prim.invoke(owner, 1, 1, &[JsArg::String(b"bad")]), Reply::Int(-ERROR_INVALID_ARGUMENT));
        assert_eq!(prim.invoke(owner, 1, 1, &[JsArg::Int(1)]), Reply::Int(-ERROR_INVALID_ARGUMENT));
        let ok = [
            JsArg::Int(OP_SEND as i32),
            JsArg::Int(9),
            JsArg::Int(1),
            JsArg::Binary(b"hi"),
            JsArg::Undefined,
            JsArg::Bool(true),
        ];
        assert_eq!(prim.invoke(owner, 2, 6, &ok), Reply::Int(0));
        let mut bad = ok;
        bad[2] = JsArg::Int(0);
        assert_eq!(prim.invoke(owner, 2, 6, &bad), Reply::Int(-ERROR_INVALID_ARGUMENT));
        let mut busy = ok;
        busy[1] = JsArg::Int(10);
        assert_eq!(prim.invoke(owner, 2, 6, &busy), Reply::Int(-ERROR_BUSY));
        assert_eq!(prim.invoke(owner, 3, 1, &[JsArg::Function(77)]), Reply::Int(0));
        assert_eq!(prim.callback(owner), Some(77));
        assert_eq!(prim.invoke(owner, 3, 1, &[JsArg::Undefined]), Reply::Int(0));
        assert_eq!(prim.callback(owner), None);
        assert_eq!(prim.invoke(owner, 3, 1, &[JsArg::Int(1)]), Reply::Int(-ERROR_INVALID_ARGUMENT));
        let ev = prim.next_event(owner).unwrap();
        assert_eq!(ev.kind, EVENT_DATA);
        assert_eq!(&ev.data[..ev.data_len], b"ok");
        prim.close_owner(owner);
        assert_eq!(prim.invoke(owner, 0, 0, &[]), Reply::Int(-ERROR_BUSY));
    }

    #[test]
    fn p65_abi_table_is_well_formed() {
        use crate::astrolink::p65_abi as abi;
        assert_eq!(abi::SYMBOL_COUNT, 35);
        assert_eq!(abi::SIGNATURES.len(), 29);
        assert!(abi::table_is_well_formed());
        // 已修正项必须与文档一致，不能再落回目标包 r3 的旧值。
        assert_eq!(abi::CANOPUS_FW_QJS_DEFINE_PROPERTY_VALUE_STR_CALLABLE, 0x0c6d3210);
        assert_eq!(abi::CANOPUS_FW_BT_QUEUE_EXTERNAL_CALLABLE, 0x1c167d40);
        assert_eq!(abi::canopus_fw_nuttx_current_task, 0x201738f8);
        assert_eq!(abi::CANOPUS_FW_QJS_NEW_C_FUNCTION2_CALLABLE, 0x0c6daae0);
        assert_eq!(abi::CANOPUS_FW_QJS_IS_FUNCTION_CALLABLE, 0x0c6bc588);
        assert_eq!(abi::canopus_fw_legacy_extension_list, 0x3c3cf238);
        assert_eq!(abi::thumb(abi::CANOPUS_FW_QJS_CALL_CALLABLE), 0xc704989);
    }
}
EOF
cd "$TMP" && cargo test --quiet 2>&1 | tail -15
