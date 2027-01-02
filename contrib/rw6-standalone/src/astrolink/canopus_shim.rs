//! Canopus ABI 类型 shim：让 astrolink 的 bluelet / qjs 宿主在没有 Canopus
//! Supervisor 的 Chaos `.ko` 里也能编译并运行。
//!
//! 关键差异：原版靠 `(*context).ui.post` 把回调投递到 MiWear business loop
//! 任务去捕获 GAP pipe；Chaos 没有 Supervisor 的 ui.post。这里改为「登记一个
//! 一次性 UI 任务，由 chaos_tick 在下一拍的任务上下文里执行」——tick 任务与
//! 固件 UI 任务同属能访问用户 fd 表的上下文，且不会在回调里分配/持锁跨任务。
//!
//! 仅 `alink-full` feature 参与编译；默认构建不包含本模块。

use ::core::sync::atomic::{AtomicI32, AtomicUsize, Ordering};

/// 不透明的 Canopus ContextV1。Chaos 侧没有真实实例，所有回调只把它当占位符。
#[repr(C)]
pub struct ContextV1 {
    _opaque: [u8; 0],
}

/// UI-post 回调签名（对齐 canopus_abi::CbUiTask）。
pub type CbUiTask = unsafe extern "C" fn(ctx: *const ContextV1, user_data: *mut ::core::ffi::c_void);

/// 一次性 UI 任务槽：函数指针 + user_data。0 表示空。
static PENDING_CB: AtomicUsize = AtomicUsize::new(0);
static PENDING_DATA: AtomicUsize = AtomicUsize::new(0);

/// 阶段码环（供 DIAG/诊断页读取）。返回最近一次写入值。
static DETAIL: AtomicI32 = AtomicI32::new(0);

#[inline(always)]
pub fn activation_detail(value: i32) {
    DETAIL.store(value, Ordering::Release);
}

#[inline(always)]
pub fn detail() -> i32 {
    DETAIL.load(Ordering::Acquire)
}

/// connect 链路独立阶段码：与激活阶段码分开，避免扫描/广播阶段覆盖。
/// 编码 0x4dXX（见 bluelet/runtime 各打点）：
///   0x4d00 OP_CONNECT 进入 → 01 peer 解析 → 02 分配 link → 03 fresh 发起
///   0x4d10 enqueue/submit → 11 run_work 执行 perform → 12 CID/通道预检
///   0x4d13 调用 F_L2CAP_CONNECT 前 → 14 固件返回(低字节=ret) → 15 event2 已到
///   0x4d20 COC_ASSIGNED → 21 acl_connected → 22 COC_OPEN → 23 channel_opened
///   0x4d30 HELLO 发送 → 31 HELLO 收到 → 32 Connected/Complete
///   0x4d4X 失败：40 engine error / 41 perform not ready / 42 failed event
///   0x4d5X 固件错误：5X = 0x4d50 | (errno & 0x0f)
static CONNECT_STAGE: AtomicI32 = AtomicI32::new(0);

#[inline(always)]
pub fn connect_stage(value: i32) {
    CONNECT_STAGE.store(value, Ordering::Release);
}

#[inline(always)]
pub fn connect_detail() -> i32 {
    CONNECT_STAGE.load(Ordering::Acquire)
}

/// 登记一个 UI 任务，下一拍由 [`drain_ui_tasks`] 执行。签名与原版 post_ui 一致。
pub fn post_ui(callback: CbUiTask) -> Result<(), super::core::Error> {
    if PENDING_CB.load(Ordering::Acquire) != 0 {
        return Err(super::core::Error::Busy);
    }
    PENDING_DATA.store(0, Ordering::Relaxed);
    PENDING_CB.store(callback as usize, Ordering::Release);
    Ok(())
}

/// 由 chaos_tick 每拍调用：若有一级 UI 任务则执行之（在 tick 的任务上下文）。
/// 回调执行期间清槽，避免重入；回调只能做有界的 fd 捕获，不碰 LVGL。
pub fn drain_ui_tasks() {
    let cb = PENDING_CB.swap(0, Ordering::AcqRel);
    if cb == 0 {
        return;
    }
    let data = PENDING_DATA.swap(0, Ordering::AcqRel) as *mut ::core::ffi::c_void;
    let func: CbUiTask = unsafe { ::core::mem::transmute(cb) };
    unsafe { func(::core::ptr::null(), data) };
}
