//! 蓝牙传输层接口（对应 astrolink `src/backend/mod.rs`）。
//!
//! 这一层是唯一碰固件 BLE 的地方。p65 固件 3.100.043 的 35 个私有 ABI 符号
//! 已完整落实在 [`super::p65_abi`]（并带固件身份串 + 入口 12 字节签名校验）。
//! 但 astrolink 的 legacy QuickJS 宿主（`src/qjs/legacy.rs`）与 Bluelet
//! GAP/LE CoC 后端（`src/backend/bluelet.rs` + `src/loop_dispatch.rs`）尚未
//! 移植进 Chaos，因此本构建仍绑定 `unavailable` 操作：所有操作返回
//! `Error::Unsupported`，`supported()` 恒为 false，绝不触碰任何固件地址。
//! 接线位置与文件级清单见 `docs/Astrolink_Chaos移植说明.md` 第 4 节。

use super::core::{Error, LinkId, Peer, SendId, SessionId};

#[derive(Clone, Copy, Debug, Eq, PartialEq)]
pub struct Service {
    pub(crate) slot: u8,
    pub(crate) session: SessionId,
}

#[derive(Clone, Copy, Debug, Eq, PartialEq)]
pub struct IncomingId(pub u32);

#[derive(Clone, Copy, Debug)]
pub enum Event<'a> {
    ClientReady,
    ClientFailed {
        error: Error,
    },
    Registered {
        session: SessionId,
        spsm: u8,
    },
    ScanStarted {
        session: SessionId,
        status: u8,
    },
    ScanStopped {
        session: SessionId,
    },
    Advertisement {
        session: SessionId,
        peer: Peer,
        rssi: i8,
        packet_type: u8,
        data: &'a [u8],
    },
    AdvertisingStarted {
        session: SessionId,
        status: u8,
    },
    AdvertisingStopped {
        session: SessionId,
        status: u8,
    },
    Incoming {
        session: SessionId,
        request: IncomingId,
        peer: Peer,
        cid: u16,
        spsm: u8,
    },
    Assigned {
        link: LinkId,
        cid: u16,
    },
    Opened {
        link: LinkId,
        cid: u16,
        remote_receive_mtu: u16,
    },
    Data {
        link: LinkId,
        cid: u16,
        data: &'a [u8],
    },
    Credits {
        link: LinkId,
        cid: u16,
        added: u16,
    },
    Closed {
        link: LinkId,
        cid: u16,
        reason: u16,
    },
    Submitted {
        link: LinkId,
        send: Option<SendId>,
    },
    Failed {
        session: SessionId,
        link: Option<LinkId>,
        operation: u8,
        error: Error,
    },
    ServiceClosed {
        session: SessionId,
    },
}

pub type EventSink = for<'a> fn(Event<'a>);

/// 真实 BLE 后端是否编入本构建（由 `alink-full` feature 决定；默认构建不含）。
#[cfg(feature = "alink-full")]
pub const REAL_BACKEND: bool = true;
#[cfg(not(feature = "alink-full"))]
pub const REAL_BACKEND: bool = false;

/// 只读校验本机固件是否与 p65 3.100.043 ABI 表吻合。
pub fn firmware_verified() -> bool {
    unsafe { super::p65_abi::verify() }
}

/// 只读校验失败阶段码（0=通过），供真机诊断显示。
pub fn firmware_verify_detail() -> i32 {
    unsafe { super::p65_abi::verify_detail() }
}

/// 固件是否具备可用的 BLE 后端（后端代码已接入 + ABI 校验通过）。
pub fn supported() -> bool {
    #[cfg(feature = "alink-full")]
    {
        super::bluelet::supported() && firmware_verified()
    }
    #[cfg(not(feature = "alink-full"))]
    {
        false && firmware_verified()
    }
}

// ---- 默认构建：unavailable 桩，绝不触碰固件地址 ---------------------------
#[cfg(not(feature = "alink-full"))]
pub fn install(_sink: EventSink) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn acquire(_: SessionId) -> Result<Service, Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn ensure_client() -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn client_ready() -> bool { false }
#[cfg(not(feature = "alink-full"))]
pub fn register(_: Service) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn start_scan(_: Service) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn stop_scan(_: Service) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn start_advertising(_: Service, _: &[u8]) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn stop_advertising(_: Service) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn connect(_: Service, _: LinkId, _: Peer, _: u8) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn accept(_: Service, _: IncomingId, _: LinkId) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn reject(_: Service, _: IncomingId) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn send(_: Service, _: LinkId, _: Option<SendId>, _: &[u8]) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn disconnect(_: Service, _: LinkId) -> Result<(), Error> { Err(Error::Unsupported) }
#[cfg(not(feature = "alink-full"))]
pub fn close(_: Service) -> Result<(), Error> { Err(Error::Unsupported) }

// ---- alink-full 构建：转发到已移植的 bluelet 真实后端 ----------------------
#[cfg(feature = "alink-full")]
pub use super::bluelet::{
    accept, acquire, client_ready, close, connect, disconnect, ensure_client, install, register,
    reject, send, start_advertising, start_scan, stop_advertising, stop_scan,
};
