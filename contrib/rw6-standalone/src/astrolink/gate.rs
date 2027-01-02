//! 实验开关：持久化到 `/data/chaos/astrolink.cfg`（8 字节，带魔数）。
//!
//! 默认关：文件不存在、魔数不对、长度不对都按「关」处理。
//! 开关只是「是否允许启用 canopus.astrolink 接口」；真正的 BLE 后端是否可用
//! 由 backend::supported() 决定 —— 后端未绑定时即使开关打开，
//! capabilities.supported 仍为 false，且任何固件 BLE 入口都不会被调用。

use core::sync::atomic::{AtomicBool, Ordering};

const CFG_PATH: &[u8] = b"/data/chaos/astrolink.cfg\0";
const MAGIC: [u8; 4] = *b"ALK1";

static ENABLED: AtomicBool = AtomicBool::new(false);

pub fn enabled() -> bool {
    ENABLED.load(Ordering::Acquire)
}

pub(crate) fn set_memory(on: bool) {
    ENABLED.store(on, Ordering::Release);
}

/// 从文件读开关；缺失或损坏保持默认「关」。
pub unsafe fn load() -> bool {
    let op: unsafe extern "C" fn(*const u8, i32, u32) -> i32 =
        core::mem::transmute(crate::FW_OPEN | 1);
    let rd: unsafe extern "C" fn(i32, *mut u8, u32) -> i32 =
        core::mem::transmute(crate::FW_READ | 1);
    let cl: unsafe extern "C" fn(i32) -> i32 = core::mem::transmute(crate::FW_CLOSE | 1);
    let fd = op(CFG_PATH.as_ptr(), 1, 0);
    if fd < 0 {
        ENABLED.store(false, Ordering::Release);
        return false;
    }
    let mut b = [0u8; 8];
    let n = rd(fd, b.as_mut_ptr(), 8);
    let _ = cl(fd);
    let on = n == 8 && b[0..4] == MAGIC && b[4] != 0;
    ENABLED.store(on, Ordering::Release);
    on
}

/// 写开关到文件；目录不存在/只读时只改内存态并返回 false。
pub unsafe fn store(on: bool) -> bool {
    set_memory(on);
    let mut b = [0u8; 8];
    b[0..4].copy_from_slice(&MAGIC);
    b[4] = if on { 1 } else { 0 };
    let op: unsafe extern "C" fn(*const u8, i32, u32) -> i32 =
        core::mem::transmute(crate::FW_OPEN | 1);
    let wr: unsafe extern "C" fn(i32, *const u8, u32) -> i32 =
        core::mem::transmute(crate::FW_WRITE | 1);
    let cl: unsafe extern "C" fn(i32) -> i32 = core::mem::transmute(crate::FW_CLOSE | 1);
    let fd = op(CFG_PATH.as_ptr(), 6, 0o640);
    if fd < 0 {
        return false;
    }
    let n = wr(fd, b.as_ptr(), 8);
    let _ = cl(fd);
    n == 8
}
