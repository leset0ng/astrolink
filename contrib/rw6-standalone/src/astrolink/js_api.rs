//! `canopus.astrolink` 原生原语的接口复刻层。
//!
//! 逐条对齐 astrolink `src/qjs/js.rs` 与 `src/qjs/feature.rs`：
//! - 四个方法（magic 0..3）：getCapabilities / createSession / request / subscribe
//! - 参数校验顺序与错误码（负数返回）
//! - 能力对象与事件对象的字段名、顺序、类型
//! - 每个 JS 上下文一个 owner，最多 4 个 owner；subscribe 传函数或 undefined
//!
//! 与固件 QuickJS 的绑定放在宿主层：宿主只需要提供把 JSValue 解成 `JsArg`、
//! 以及把 `Reply`/`FieldSink` 写回 JSValue 的能力。这样协议/状态机可以在
//! 宿主机上完整测试，而不依赖私有 QJS 符号表。

use super::api::*;

/// 原生方法表：名字（含结尾 NUL，与 js.rs 一致）、magic、声明参数个数。
pub const METHODS: [(&[u8], i32, i32); 4] = [
    (b"getCapabilities\0", 0, 0),
    (b"createSession\0", 1, 1),
    (b"request\0", 2, 6),
    (b"subscribe\0", 3, 1),
];

pub const OWNER_COUNT: usize = 4;
pub const MAX_DATA_BYTES: usize = 512;
pub const MAX_PEER_BYTES: usize = 14;

/// 宿主层解出来的参数值。`Other` 代表 JS 的 number/object 等未支持类型。
#[derive(Clone, Copy, Debug)]
pub enum JsArg<'a> {
    Undefined,
    Bool(bool),
    Int(i32),
    String(&'a [u8]),
    Binary(&'a [u8]),
    Function(u64),
    Other,
}

/// 对 `request` 各个参数的最终解释结果，供测试与宿主校验共用。
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct RequestCall<'a> {
    pub operation: u32,
    pub handle: u32,
    pub token: u32,
    pub data: &'a [u8],
    pub peer: &'a [u8],
    pub flag: bool,
}

/// 对应 js.rs `unsigned(value)`：JS 小整数（高 32 位为 0，低 32 位 <= i32::MAX）。
pub fn unsigned_low(value: u64) -> Option<u32> {
    if value >> 32 == 0 && (value as u32) <= i32::MAX as u32 {
        Some(value as u32)
    } else {
        None
    }
}

/// 对应 js.rs 里 `integer(value)`: 负错误码以小整数形式回到 JS。
pub fn integer(value: i32) -> u64 {
    value as u32 as u64
}

/// 解析 `request` 的六个参数（与 js.rs 的校验顺序一致）。
pub fn decode_request_args<'a>(
    arg_count: i32,
    args: &[JsArg<'a>],
) -> Result<RequestCall<'a>, i32> {
    if arg_count < 0 || arg_count as usize > args.len() || args.len() < 3 {
        return Err(-ERROR_INVALID_ARGUMENT);
    }
    let operation = match args[0] {
        JsArg::Int(v) if v >= 0 => v as u32,
        _ => return Err(-ERROR_INVALID_ARGUMENT),
    };
    let handle = match args[1] {
        JsArg::Int(v) if v >= 0 => v as u32,
        _ => return Err(-ERROR_INVALID_ARGUMENT),
    };
    let token = match args[2] {
        JsArg::Int(v) if v >= 0 => v as u32,
        _ => return Err(-ERROR_INVALID_ARGUMENT),
    };
    if !(OP_START_SCAN..=OP_CLOSE).contains(&operation) || token == 0 {
        return Err(-ERROR_INVALID_ARGUMENT);
    }
    let data: &[u8] = match args.get(3).copied().unwrap_or(JsArg::Undefined) {
        JsArg::Undefined => &[],
        JsArg::Binary(bytes) if bytes.len() <= MAX_DATA_BYTES => bytes,
        _ => return Err(-ERROR_INVALID_ARGUMENT),
    };
    let peer: &[u8] = match args.get(4).copied().unwrap_or(JsArg::Undefined) {
        JsArg::Undefined => &[],
        JsArg::String(bytes) if bytes.len() <= MAX_PEER_BYTES => bytes,
        _ => return Err(-ERROR_INVALID_ARGUMENT),
    };
    let flag = match args.get(5).copied().unwrap_or(JsArg::Undefined) {
        JsArg::Undefined => false,
        JsArg::Bool(v) => v,
        _ => return Err(-ERROR_INVALID_ARGUMENT),
    };
    Ok(RequestCall {
        operation,
        handle,
        token,
        data,
        peer,
        flag,
    })
}

/// 把 JS 原语调用返回值写回的抽象：QJS 宿主实现为 define/getCapabilities 对象，
/// 测试里直接收集字段。
pub trait FieldSink {
    fn int(&mut self, name: &[u8], value: i32);
    fn boolean(&mut self, name: &[u8], value: bool);
    fn string(&mut self, name: &[u8], value: &[u8]);
    fn binary(&mut self, name: &[u8], value: &[u8]);
}

/// 对应 js.rs `capabilities_object`：字段名带结尾 NUL，顺序一致。
pub fn write_capabilities(caps: &Capabilities, out: &mut impl FieldSink) {
    out.boolean(b"supported\0", caps.supported);
    out.int(b"maxLinks\0", caps.max_links as i32);
    out.int(b"maxServiceIdBytes\0", caps.max_service_id_bytes as i32);
    out.int(b"maxAdvertisingDataBytes\0", caps.max_advertising_data_bytes as i32);
}

/// 对应 js.rs `event_object`：字段名/顺序与 astrolink 完全一致。
pub fn write_event(event: &Event, out: &mut impl FieldSink) {
    out.int(b"kind\0", event.kind as i32);
    out.int(b"token\0", event.token as i32);
    out.int(b"session\0", event.session as i32);
    out.int(b"link\0", event.link as i32);
    out.int(b"maxMessageBytes\0", event.max_message_bytes as i32);
    out.int(b"rssi\0", event.rssi);
    out.int(b"error\0", event.error);
    out.int(b"backendError\0", event.backend_error);
    out.string(b"peerId\0", &event.peer[..event.peer_len]);
    out.binary(b"data\0", &event.data[..event.data_len]);
}

/// 一次原语调用的结果。
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Reply {
    /// magic 0：宿主拿去构对象。
    Capabilities(Capabilities),
    /// 小整数（成功句柄、0 或负错误码）。
    Int(i32),
}

#[derive(Clone, Copy)]
struct OwnerSlot {
    id: u32,
    callback: Option<u64>,
    queued: bool,
}

impl OwnerSlot {
    const EMPTY: Self = Self {
        id: 0,
        callback: None,
        queued: false,
    };
}

/// 原语门面：维护 owner 与订阅回调，行为对应 feature.rs 的 State/Owner。
pub struct Primitive {
    adapter: &'static Adapter,
    owners: [OwnerSlot; OWNER_COUNT],
    next_owner: u32,
}

impl Primitive {
    pub const fn new(adapter: &'static Adapter) -> Self {
        Self {
            adapter,
            owners: [OwnerSlot::EMPTY; OWNER_COUNT],
            next_owner: 1,
        }
    }

    pub fn adapter(&self) -> &'static Adapter {
        self.adapter
    }

    /// 对应 feature.rs open_owner：为一个 JS 上下文登记 owner，满了返回 None。
    pub fn open_owner(&mut self) -> Option<u32> {
        let index = self.owners.iter().position(|owner| owner.id == 0)?;
        let id = self.next_owner.checked_add(1)?;
        self.next_owner = id;
        self.owners[index] = OwnerSlot {
            id,
            callback: None,
            queued: false,
        };
        Some(id)
    }

    /// 对应 on_destroy/close_owner：注销 owner 并清掉其事件。
    pub fn close_owner(&mut self, id: u32) {
        if let Some(slot) = self.owners.iter_mut().find(|o| o.id == id) {
            *slot = OwnerSlot::EMPTY;
        }
        (self.adapter.close_owner)(id);
    }

    pub fn is_open(&self, id: u32) -> bool {
        self.owners.iter().any(|o| o.id == id)
    }

    pub fn callback(&self, id: u32) -> Option<u64> {
        self.owners
            .iter()
            .find(|o| o.id == id)
            .and_then(|o| o.callback)
    }

    /// 对应 feature.rs native_call：magic 0..3。
    pub fn invoke(&mut self, owner: u32, magic: i32, argc: i32, args: &[JsArg<'_>]) -> Reply {
        let Some(_) = self.owners.iter().find(|o| o.id == owner && o.id != 0) else {
            return Reply::Int(-ERROR_BUSY);
        };
        if magic != 2 {
            // 与 js.rs 一致：magic 2 之外的入口不消费 argv 形状错误
            if argc < 0 || (argc > 0 && args.is_empty()) {
                return Reply::Int(-ERROR_INVALID_ARGUMENT);
            }
        }
        match magic {
            0 => Reply::Capabilities((self.adapter.capabilities)()),
            1 => {
                let Some(JsArg::String(service)) = args.first().copied() else {
                    return Reply::Int(-ERROR_INVALID_ARGUMENT);
                };
                match (self.adapter.create_session)(owner, service) {
                    Ok(handle) if handle <= i32::MAX as u32 => Reply::Int(handle as i32),
                    Ok(_) => Reply::Int(-ERROR_BUSY),
                    Err(error) => Reply::Int(-error.checked_abs().unwrap_or(ERROR_BACKEND)),
                }
            }
            2 => match decode_request_args(argc, args) {
                Err(code) => Reply::Int(code),
                Ok(call) => match (self.adapter.request)(
                    owner,
                    call.operation,
                    call.handle,
                    call.token,
                    call.data,
                    call.peer,
                    call.flag,
                ) {
                    Ok(()) => {
                        notify(owner);
                        Reply::Int(0)
                    }
                    Err(error) => Reply::Int(-error.checked_abs().unwrap_or(ERROR_BACKEND)),
                },
            },
            3 => {
                let value = args.first().copied().unwrap_or(JsArg::Undefined);
                match value {
                    JsArg::Undefined | JsArg::Function(_) => {
                        let callback = match value {
                            JsArg::Function(id) => Some(id),
                            _ => None,
                        };
                        // subscribe 之后立刻 notify（feature.rs 里的 subscribe）。
                        if let Some(slot) =
                            self.owners.iter_mut().find(|o| o.id == owner && o.id != 0)
                        {
                            slot.callback = callback;
                            slot.queued = false;
                        }
                        notify(owner);
                        Reply::Int(0)
                    }
                    _ => Reply::Int(-ERROR_INVALID_ARGUMENT),
                }
            }
            _ => Reply::Int(-ERROR_INVALID_ARGUMENT),
        }
    }

    /// 取走一条事件；调用方随后按 js.rs `deliver` 的规则调用 JS 回调。
    pub fn next_event(&mut self, owner: u32) -> Option<Event> {
        let mut event = Event::EMPTY;
        if (self.adapter.next_event)(owner, &mut event) {
            if let Some(slot) = self.owners.iter_mut().find(|o| o.id == owner) {
                slot.queued = false;
            }
            Some(event)
        } else {
            None
        }
    }

    /// 宿主 notify 回调写入入口（对应 feature.rs 的 notify(owner)）。
    pub fn mark_queued(&mut self, owner: u32, queued: bool) {
        if let Some(slot) = self.owners.iter_mut().find(|o| o.id == owner && o.id != 0) {
            slot.queued = queued;
        }
    }

    pub fn is_queued(&self, owner: u32) -> bool {
        self.owners
            .iter()
            .find(|o| o.id == owner && o.id != 0)
            .is_some_and(|o| o.queued)
    }
}
