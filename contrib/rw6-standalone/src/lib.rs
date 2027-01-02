//! p65_astrolink —— 独立的 AstroLink 接口注入模块（Redmi Watch 6 / p65 3.100.043）。
//!
//! 与 Chaos 的 `p65_chaos.ko` 不同：本模块**不安装任何原生应用**、不建 LVGL 页面、
//! 不注册桌面图标、不含 NES/模糊/截屏等 Chaos 功能；只做一件事：
//!   1. 把 `canopus.astrolink` 的 QuickJS 扩展挂进固件 `@aiot/core` 扩展链
//!      （`runtime::activate()`，即 `alink::qjs::install`）；
//!   2. 每 200ms 拍驱一次 `runtime::tick` / `canopus_shim::drain_ui_tasks`。
//!
//! 入口由 Lua 表盘（`astrolink.lua`）写入 `/data/astrolink/astrolink.ko` 后
//! `insmod /data/astrolink/astrolink.ko astrolink_p65` 载入。模块载入后的第一拍
//! 自动执行 `activate()`（含 p65 固件身份 + 入口签名校验；不匹配则拒绝），
//! 之后快应用即可 `require('@app-module/canopus.astrolink')`。
//!
//! 构建：`bash build.sh alink-arm`（默认/未武装档可 `bash build.sh`，SUPPORTED=false
//! 会在安全闸 0x4c84 停住，不写固件 RAM）。

#![no_std]
#![allow(dead_code)]
#![allow(non_upper_case_globals)]
#![allow(static_mut_refs)]

mod astrolink;

use core::panic::PanicInfo;
use core::sync::atomic::{AtomicU32, Ordering};

/// 固件已验证锚点（与 chaos 的 lib.rs 相同）：
///   TIMER_CREATE = lv_timer_create（回调在主循环执行，已验证）
///   FW_*         = 固件 VFS 入口（gate.rs 读/写 /data/chaos/astrolink.cfg 用）
const TIMER_CREATE: usize = 0x0C74_14D9;
const FW_OPEN: usize = 0x1C15_80E4;
const FW_READ: usize = 0x1C15_8720;
const FW_WRITE: usize = 0x1C15_9A2C;
const FW_CLOSE: usize = 0x1C15_4D9C;

static TICKS: AtomicU32 = AtomicU32::new(0);
static STARTED: AtomicU32 = AtomicU32::new(0);

/// 200ms 拍：第一拍自动注入接口，之后推进 runtime/超时/事件泵。
/// 不碰 LVGL（本模块没有任何界面）。
pub extern "C" fn alink_tick(_t: u32) {
    let n = TICKS.fetch_add(1, Ordering::Relaxed).wrapping_add(1);
    // 第一拍自动注入；失败（例如刚开机框架尚未就绪）每 25 拍（5s）重试一次。
    // 只注入接口：不做任何 UI / app 注册。ABI 校验不过会被 activate 内部拒绝。
    if !astrolink::is_active() && (n == 1 || n % 25 == 0) {
        let _ = astrolink::runtime::activate();
    }
    astrolink::tick((n as u64).wrapping_mul(200));
}

#[no_mangle]
pub unsafe extern "C" fn module_main(_argc: i32, _argv: *const *const u8) -> i32 {
    let create: unsafe extern "C" fn(u32, u32, u32) -> u32 = core::mem::transmute(TIMER_CREATE);
    let _ = create(alink_tick as *const () as usize as u32, 200, 0);
    0
}

#[panic_handler]
fn panic(_: &PanicInfo) -> ! {
    loop {}
}
