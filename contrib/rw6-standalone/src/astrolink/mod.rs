//! AstroLink for Chaos (p65)：`canopus.astrolink` 接口在 Chaos 模块内的移植。
//!
//! 结构：
//! - `protocol` / `core`：astrolink 的线上格式与 Session/Link 无堆状态机（原样移植）
//! - `runtime`：astrolink 的串行化协调层（请求队列、事件队列、超时、泵）
//! - `backend`：BLE 传输层接口；当前构建为 unavailable（未绑定 p65 固件 BLE）
//! - `js_api`：canopus.astrolink 四个原语方法/事件字段的接口复刻（可宿主测试）
//! - `gate`：实验开关（默认关，持久化到 /data/chaos/astrolink.cfg）
//! - `selftest`：模块内纯逻辑自检

pub mod api;
pub mod backend;
pub mod core;
pub mod gate;
pub mod js_api;
pub mod p65_abi;
pub mod protocol;
#[cfg(feature = "alink-full")]
mod bluelet;
#[cfg(feature = "alink-full")]
pub mod canopus_shim;
#[cfg(feature = "alink-full")]
pub mod fw_abi;
#[cfg(feature = "alink-full")]
mod loop_dispatch;
#[cfg(feature = "alink-full")]
mod qjs;
pub mod runtime;
pub mod selftest;

use ::core::sync::atomic::{AtomicBool, AtomicI32, Ordering};

static BOOTED: AtomicBool = AtomicBool::new(false);
static LAST_ERROR: AtomicI32 = AtomicI32::new(0);

/// 模块启动时调用一次：读开关；若开着则尝试激活 runtime（会检查 BLE 后端）。
pub unsafe fn boot() {
    if BOOTED.swap(true, Ordering::AcqRel) {
        return;
    }
    #[cfg(feature = "alink-full")]
    {
        // 防 bootloop 保险：含真实固件写操作的构建（alink-full / alink-arm）
        // 开机一律不自动激活，强制维持默认关闭态。用户须进「设置→高级工具→
        // AstroLink」页手动点实验开关才触发 activate()。
        // 理由：activate() 步骤 3 会写 framework vtable / 扩展链表等固件 RAM，
        // 若上次开启后崩溃重启，开机自动激活会形成
        //   「开机 → 自动激活 → 崩溃 → 重启」死循环（真机仅一台，不可接受）。
        // 手动开启把激活限定为一次显式用户行为，彻底切断该循环；开关是否
        // 持久化到文件也不再影响开机安全性。
        gate::set_memory(false);
        LAST_ERROR.store(0, Ordering::Release);
        // 链接可达性锚点：本构建用 --gc-sections -u module_main 链接，BLE/宿主
        // 代码正是靠 boot()->activate() 这条调用链被保留的。移除开机自动激活后
        // 必须在此保留对 activate() 的引用，否则 gc-sections 会把约 60KB 真实
        // BLE/宿主代码全部裁掉，arming 档退化成默认档。
        // black_box(false) 使编译器无法折叠该分支：activate 保持可达（真机用户
        // 手动开启时 set_enabled() 会真正调用它），但开机永远不会执行。
        if ::core::hint::black_box(false) {
            let _ = runtime::activate();
        }
    }
    #[cfg(not(feature = "alink-full"))]
    {
        // 默认安全档：后端为桩，activate 在 ABI/后端闸处安全返回，不写固件 RAM，
        // 故保留原开机恢复行为（显示上次开关状态）无害。
        if gate::load() {
            match runtime::activate() {
                Ok(()) => LAST_ERROR.store(0, Ordering::Release),
                Err(e) => LAST_ERROR.store(e, Ordering::Release),
            }
        }
    }
}

/// 由 chaos 的 200ms 定时拍调用。
pub fn tick(now_ms: u64) {
    #[cfg(feature = "alink-full")]
    canopus_shim::drain_ui_tasks();
    runtime::tick(::core::hint::black_box(now_ms));
}

/// bluelet 采用的阶段码写入口（alink-full 时记录，否则为空操作）。
#[inline(always)]
pub fn activation_detail(value: i32) {
    #[cfg(feature = "alink-full")]
    canopus_shim::activation_detail(value);
    #[cfg(not(feature = "alink-full"))]
    let _ = value;
}

/// 切换实验开关并落盘。返回激活错误码（0 表示无错误；开关开但后端未绑定则为
/// ERROR_UNSUPPORTED）。
pub unsafe fn set_enabled(on: bool) -> i32 {
    let _ = gate::store(on);
    if on {
        match runtime::activate() {
            Ok(()) => {
                LAST_ERROR.store(0, Ordering::Release);
                0
            }
            Err(e) => {
                LAST_ERROR.store(e, Ordering::Release);
                e
            }
        }
    } else {
        runtime::deactivate();
        LAST_ERROR.store(0, Ordering::Release);
        0
    }
}

pub fn is_enabled() -> bool {
    gate::enabled()
}

pub fn is_active() -> bool {
    runtime::is_active()
}

pub fn backend_supported() -> bool {
    backend::supported()
}

/// 本机固件是否与 p65 3.100.043 私有 ABI 完全吻合（身份串 + 入口签名）。
pub fn abi_verified() -> bool {
    backend::firmware_verified()
}

/// ABI 校验失败阶段码（0=通过；1/2 身份串，3 扩展链表指针，0x100+i 入口签名）。
pub fn abi_detail() -> i32 {
    backend::firmware_verify_detail()
}

pub fn last_error() -> i32 {
    LAST_ERROR.load(Ordering::Acquire)
}

/// 最近一次激活流程的阶段码（alink-full 时记录分步进度/失败点）。
pub fn detail() -> i32 {
    #[cfg(feature = "alink-full")]
    { canopus_shim::detail() }
    #[cfg(not(feature = "alink-full"))]
    { 0 }
}

/// connect 链路独立阶段码写入（alink-full 时记录，否则为空操作）。
#[inline(always)]
pub fn connect_stage(value: i32) {
    #[cfg(feature = "alink-full")]
    canopus_shim::connect_stage(value);
    #[cfg(not(feature = "alink-full"))]
    let _ = value;
}

/// 读 connect 链路阶段码，供诊断页显示。
pub fn connect_detail() -> i32 {
    #[cfg(feature = "alink-full")]
    { canopus_shim::connect_detail() }
    #[cfg(not(feature = "alink-full"))]
    { 0 }
}

pub fn capabilities() -> api::Capabilities {
    (runtime::ADAPTER.capabilities)()
}

pub fn selftest_result() -> (u32, u32) {
    let packed = selftest::astrolink_selftest_run();
    ((packed >> 32) as u32, packed as u32)
}
