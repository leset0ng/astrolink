//! canopus.astrolink 原生接口的公共定义。
//!
//! 这些常量/结构逐条对应 astrolink 仓库 `src/qjs/mod.rs` 与 `src/qjs/js.rs`：
//! 操作码、事件种类、错误码、能力对象、事件对象与 `Adapter` 回调表。
//! JS 侧（@lesetong/astrolink）只认这一层原始 ABI：
//!   getCapabilities() -> { supported, maxLinks, maxServiceIdBytes, maxAdvertisingDataBytes }
//!   createSession(serviceId) -> number
//!   request(op, handle, token, data, peerId, flag) -> number(0 或负错误码)
//!   subscribe(callback) -> number(0 或负错误码)

pub const OP_START_SCAN: u32 = 1;
pub const OP_STOP_SCAN: u32 = 2;
pub const OP_START_ADVERTISING: u32 = 3;
pub const OP_STOP_ADVERTISING: u32 = 4;
pub const OP_CONNECT: u32 = 5;
pub const OP_SEND: u32 = 6;
pub const OP_DISCONNECT: u32 = 7;
pub const OP_CLOSE: u32 = 8;

pub const EVENT_COMPLETE: u32 = 1;
pub const EVENT_ADVERTISEMENT: u32 = 2;
pub const EVENT_CONNECTION: u32 = 3;
pub const EVENT_DATA: u32 = 4;
pub const EVENT_DISCONNECT: u32 = 5;

pub const ERROR_UNSUPPORTED: i32 = 1;
pub const ERROR_INVALID_ARGUMENT: i32 = 2;
pub const ERROR_BUSY: i32 = 3;
pub const ERROR_TIMEOUT: i32 = 4;
pub const ERROR_DISCONNECTED: i32 = 5;
pub const ERROR_RECEIVE_OVERFLOW: i32 = 6;
pub const ERROR_BACKEND: i32 = 7;

#[derive(Clone, Copy, Debug, Eq, PartialEq)]
pub struct Capabilities {
    pub supported: bool,
    pub max_links: u32,
    pub max_service_id_bytes: u32,
    pub max_advertising_data_bytes: u32,
}

/// 交给 JS 的事件快照。字段与 astrolink `qjs::Event` 完全一致。
#[derive(Clone, Copy)]
pub struct Event {
    pub kind: u32,
    pub token: u32,
    pub session: u32,
    pub link: u32,
    pub peer: [u8; 14],
    pub peer_len: usize,
    pub max_message_bytes: u32,
    pub rssi: i32,
    pub error: i32,
    pub backend_error: i32,
    pub data: [u8; 512],
    pub data_len: usize,
}

impl Event {
    pub const EMPTY: Self = Self {
        kind: 0,
        token: 0,
        session: 0,
        link: 0,
        peer: [0; 14],
        peer_len: 0,
        max_message_bytes: 0,
        rssi: 0,
        error: 0,
        backend_error: 0,
        data: [0; 512],
        data_len: 0,
    };
}

/// 对应 JS 里一次 `request(op, handle, token, data, peerId, flag)` 调用。
pub type Request = fn(
    owner: u32,
    operation: u32,
    handle: u32,
    token: u32,
    data: &[u8],
    peer: &[u8],
    flag: bool,
) -> Result<(), i32>;

/// 与 astrolink `qjs::Adapter` 同形，runtime 把这五个入口交给 JS 宿主层。
pub struct Adapter {
    pub capabilities: fn() -> Capabilities,
    pub create_session: fn(owner: u32, service: &[u8]) -> Result<u32, i32>,
    pub request: Request,
    pub close_owner: fn(owner: u32),
    pub next_event: fn(owner: u32, event: &mut Event) -> bool,
}

/// 事件就绪通知。astrolink 里这是往 QJS 所属任务写 uv_async 管道；
/// 在 chaos 里默认没有 JS 宿主，登记一个可选回调即可（休眠不调用）。
static mut NOTIFY: Option<fn(u32)> = None;

pub fn set_notify(callback: Option<fn(u32)>) {
    // 只在初始化/测试时设置，运行期只有读取。
    unsafe {
        core::ptr::write_volatile(core::ptr::addr_of_mut!(NOTIFY), callback);
    }
}

pub fn notify(owner: u32) {
    let cb = unsafe { core::ptr::read_volatile(core::ptr::addr_of!(NOTIFY)) };
    if let Some(cb) = cb {
        cb(owner);
    }
}

/// 简易 trace 计数，便于诊断页观察 runtime 走到了哪一步（对应 astrolink qjs::trace）。
static TRACE_NEXT: core::sync::atomic::AtomicU32 = core::sync::atomic::AtomicU32::new(0);
static TRACE_RING: [core::sync::atomic::AtomicU32; 16] = [
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
    core::sync::atomic::AtomicU32::new(0),
];

pub fn trace(stage: u32) {
    let i = TRACE_NEXT.fetch_add(1, core::sync::atomic::Ordering::Relaxed) as usize % 16;
    TRACE_RING[i].store(stage, core::sync::atomic::Ordering::Relaxed);
}

pub fn trace_last(back: usize) -> u32 {
    let total = TRACE_NEXT.load(core::sync::atomic::Ordering::Relaxed) as usize;
    if total == 0 || back >= total.min(16) {
        return 0;
    }
    let i = (total - 1 - back) % 16;
    TRACE_RING[i].load(core::sync::atomic::Ordering::Relaxed)
}

pub fn trace_total() -> u32 {
    TRACE_NEXT.load(core::sync::atomic::Ordering::Relaxed)
}
