//! `canopus.astrolink` QuickJS 宿主层（p65 legacy 路径，alink-full feature）。
//! 移植自 astrolink `qjs/{mod,js,feature,legacy}.rs`；QJS 值 ABI 走 p65_abi。
//! 快应用 `require('@app-module/canopus.astrolink')` 的可调用性依赖本层的
//! `install` 挂接成功——真机 require 行为尚未验收。
//!
//! 常量/类型直接复用 `api`（与 astrolink qjs::{Capabilities,Event,Adapter} 逐字段一致）。

pub use crate::astrolink::api::{Adapter, Capabilities, Event, Request};
pub use crate::astrolink::api::{
    ERROR_BACKEND, ERROR_BUSY, ERROR_DISCONNECTED, ERROR_INVALID_ARGUMENT,
    ERROR_RECEIVE_OVERFLOW, ERROR_TIMEOUT, ERROR_UNSUPPORTED, EVENT_ADVERTISEMENT,
    EVENT_COMPLETE, EVENT_CONNECTION, EVENT_DATA, EVENT_DISCONNECT, OP_CLOSE,
    OP_CONNECT, OP_SEND, OP_START_ADVERTISING, OP_START_SCAN, OP_STOP_ADVERTISING,
    OP_STOP_SCAN,
};

#[cfg(feature = "alink-full")]
mod js;
#[cfg(feature = "alink-full")]
mod feature;
#[cfg(feature = "alink-full")]
pub(crate) use feature::{install, notify};
#[cfg(feature = "alink-full")]
pub(crate) use js::trace;
