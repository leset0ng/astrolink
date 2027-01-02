//! Serialized core integration. No firmware call or JS call runs with IRQs off.
#![cfg_attr(test, allow(dead_code))]

use super::{api as qjs, backend, core::*, protocol::*};
use ::core::{
    cell::UnsafeCell,
    sync::atomic::{AtomicBool, Ordering},
};

const REQUESTS: usize = 32;
const EVENTS: usize = 40;

#[derive(Clone, Copy)]
struct Request {
    owner: u32,
    operation: u32,
    handle: u32,
    session: SessionId,
    token: u32,
    send: Option<SendId>,
    completed: Option<Notice>,
}
#[derive(Clone, Copy)]
struct Slot {
    id: SessionId,
    owner: u32,
    service: Option<backend::Service>,
    spsm: u8,
    data: AdvertisingData,
    advertising_ready: bool,
    advertising_launching: bool,
    stop_scan_ready: bool,
    scan_ready: bool,
    stop_advertising_ready: bool,
    // v84: 首次 CoC 建链时 L2CAP owner/CID 可能尚未就绪，perform 返回 Busy/NotReady。
    // 保留参数在下一拍重试（至多 CONNECT_RETRY_MAX 次），避免"第一次没反应、要点第二次"。
    connect_retry: Option<(backend::Service, LinkId, Peer, u8, u8)>, // (service, link, peer, spsm, tries)
    // v85: 跨拍持久的自动重连计数。connect_retry 每发一拍就被清空，若把计数只放在
    // 它里面，CLOSED 后重连时 tries 永远从 0 重新开始 → 永不耗尽、无限占用链路。
    // 这个字段在整个 connect 会话内累计，连接成功或被终结时才清零。
    connect_retry_total: u8,
    closing: bool,
    close_submitted: bool,
}

const CONNECT_RETRY_MAX: u8 = 8; // 200ms 一拍 ≈ 1.6s 内持续重试
#[derive(Clone, Copy)]
enum Notice {
    Complete {
        token: u32,
        session: u32,
        link: u32,
        peer: Option<Peer>,
        max_message: u32,
        error: Option<Error>,
    },
    Advertisement {
        session: u32,
        peer: PeerRecord,
    },
    Connection {
        session: u32,
        link: u32,
        peer: Peer,
        max_message: u32,
    },
    Disconnect {
        session: u32,
        link: u32,
        reason: Error,
    },
}
#[derive(Clone, Copy)]
struct Envelope {
    owner: u32,
    notice: Notice,
}
struct Runtime {
    engine: Engine<DEVICE_MAX_LINKS>,
    slots: [Option<Slot>; MAX_SESSIONS],
    pending: [Option<Request>; REQUESTS],
    events: [Option<Envelope>; EVENTS],
    transmitting: [Option<LinkId>; DEVICE_MAX_LINKS],
    disconnecting: [Option<LinkId>; DEVICE_MAX_LINKS],
    now: u64,
    last_clock: u32,
}
impl Runtime {
    const fn new() -> Self {
        Self {
            engine: Engine::new(),
            slots: [None; MAX_SESSIONS],
            pending: [None; REQUESTS],
            events: [None; EVENTS],
            transmitting: [None; DEVICE_MAX_LINKS],
            disconnecting: [None; DEVICE_MAX_LINKS],
            now: 0,
            last_clock: 0,
        }
    }
    fn slot(&self, id: SessionId) -> Option<Slot> {
        self.slots
            .iter()
            .flatten()
            .find(|slot| slot.id == id)
            .copied()
    }
    fn slot_mut(&mut self, id: SessionId) -> Option<&mut Slot> {
        self.slots.iter_mut().flatten().find(|slot| slot.id == id)
    }
    fn session_owner(&self, id: SessionId) -> Option<u32> {
        self.slot(id).map(|slot| slot.owner)
    }
    fn push(&mut self, owner: u32, notice: Notice) {
        if owner == 0 {
            return;
        }
        // Advertisements are observations; reserve the last REQUESTS slots for
        // completions and disconnects so scan traffic cannot strand a Promise.
        let free = self.events.iter().filter(|event| event.is_none()).count();
        if matches!(notice, Notice::Advertisement { .. }) && free <= REQUESTS + 2 {
            return;
        }
        if let Some(slot) = self.events.iter_mut().find(|event| event.is_none()) {
            *slot = Some(Envelope { owner, notice });
        }
    }
    fn reserve(&mut self, request: Request) -> Result<usize, Error> {
        if self
            .pending
            .iter()
            .flatten()
            .any(|pending| pending.owner == request.owner && pending.token == request.token)
        {
            return Err(Error::InvalidArgument);
        }
        let used = self.pending.iter().flatten().count()
            + self
                .events
                .iter()
                .flatten()
                .filter(|event| !matches!(event.notice, Notice::Advertisement { .. }))
                .count();
        if used >= REQUESTS {
            return Err(Error::Busy);
        }
        let index = self
            .pending
            .iter()
            .position(Option::is_none)
            .ok_or(Error::Busy)?;
        self.pending[index] = Some(request);
        Ok(index)
    }
    fn finish(&mut self, index: usize, link: Option<LinkId>, result: Result<(), Error>) {
        let Some(request) = self.pending[index] else {
            return;
        };
        if request.completed.is_some() {
            return;
        }
        let info = link
            .and_then(|id| self.engine.link(id).ok())
            .map(|link| (link.id.0, Some(link.peer), link.max_message_bytes as u32));
        let (link, peer, max_message) = info.unwrap_or((0, None, 0));
        let session = request.session.0;
        let notice = Notice::Complete {
            token: request.token,
            session,
            link,
            peer,
            max_message,
            error: result.err(),
        };
        if self.events.iter().any(Option::is_none) {
            self.pending[index] = None;
            self.push(request.owner, notice);
        } else {
            self.pending[index].as_mut().unwrap().completed = Some(notice);
        }
    }
    fn flush_completions(&mut self) {
        for index in 0..REQUESTS {
            if !self.events.iter().any(Option::is_none) {
                break;
            }
            if let Some(request) = self.pending[index] {
                if let Some(notice) = request.completed {
                    self.pending[index] = None;
                    self.push(request.owner, notice);
                }
            }
        }
    }
    fn remove_owner_events(&mut self, owner: u32) {
        let mut write = 0;
        for read in 0..EVENTS {
            if let Some(event) = self.events[read] {
                if event.owner != owner {
                    self.events[write] = Some(event);
                    write += 1;
                }
            }
        }
        self.events[write..].fill(None);
    }
    fn complete_operation(&mut self, handle: u32, operation: u32, result: Result<(), Error>) {
        for i in 0..REQUESTS {
            if self.pending[i]
                .is_some_and(|request| request.handle == handle && request.operation == operation)
            {
                self.finish(i, None, result);
            }
        }
    }
    fn collect_core_events(&mut self) {
        while let Some(event) = self.engine.take_event() {
            match event {
                Event::Connected {
                    link,
                    session,
                    inbound,
                } => {
                    super::connect_stage(if inbound { 0x4d33 } else { 0x4d32 }); // 握手完成，连接成功
                    // v85: 建链成功，清零持久重连计数；下一次连接从 0 开始。
                    if let Some(slot) = self.slot_mut(session) {
                        slot.connect_retry_total = 0;
                    }
                    let Some(owner) = self.session_owner(session) else {
                        continue;
                    };
                    if inbound {
                        let info = self.engine.link(link).unwrap();
                        self.push(
                            owner,
                            Notice::Connection {
                                session: session.0,
                                link: link.0,
                                peer: info.peer,
                                max_message: info.max_message_bytes as u32,
                            },
                        );
                    } else {
                        for i in 0..REQUESTS {
                            if self.pending[i].is_some_and(|request| {
                                request.operation == qjs::OP_CONNECT
                                    && request.send == Some(SendId(link.0))
                            }) {
                                self.finish(i, Some(link), Ok(()));
                            }
                        }
                    }
                }
                Event::Disconnected {
                    link,
                    session,
                    reason,
                } => {
                    // v83: 把断开原因编码进阶段码，区分三类根因（原来统一 4d42 看不出差别）：
                    //  4d61 = InvalidArgument（HELLO 校验失败：UUID 不符/长度≠17）
                    //  4d62 = Timeout（15 秒没完成握手：对端 HELLO 没到 / data 事件没上来）
                    //  4d63 = Disconnected（固件/对端主动关闭：reason=0）
                    //  4d64 = Backend(n)（固件带错误码关闭，低 4 位为 n&0xf）
                    //  4d65 = ReceiveOverflow / 其它
                    let rc = match &reason {
                        Error::InvalidArgument => 0x4d61,
                        Error::Timeout => 0x4d62,
                        Error::Disconnected => 0x4d63,
                        Error::Backend(n) => 0x4d64 | ((*n as i32) & 0x0f),
                        _ => 0x4d65,
                    };
                    super::connect_stage(rc);
                    for slot in &mut self.transmitting {
                        if *slot == Some(link) {
                            *slot = None;
                        }
                    }
                    for slot in &mut self.disconnecting {
                        if *slot == Some(link) {
                            *slot = None;
                        }
                    }
                    let owner = self.session_owner(session).unwrap_or(0);
                    // v85: 关键修复——perform(Connect) 同步返回成功、但固件随后异步发来
                    // COC_EVENT_CLOSED(4d42) 时，若该 link 仍挂着未完成的 OP_CONNECT
                    // 请求，说明握手还没完成就被关（典型时序竞态）。v84 的 connect_retry
                    // 只覆盖 perform 同步失败，没覆盖这条异步路径，导致"要点两次、
                    // 成功率不稳"。这里改为有限次自动重连（等价于替用户再点一次）：
                    // 固件已发 CLOSED，旧 link 处于 Closed，必须重新分配新 link 并
                    // 把 pending 的 send 指向它，下一拍 Work::Connect 才能走通
                    // engine 的 Connecting→Opening 状态机。期间保留 pending、不向
                    // 快应用报 Disconnect；耗尽后按原路径失败。
                    let connecting = self.pending.iter().position(|request| {
                        request.is_some_and(|request| {
                            request.operation == qjs::OP_CONNECT
                                && request.send == Some(SendId(link.0))
                        })
                    });
                    let retryable = matches!(
                        reason,
                        Error::Disconnected | Error::Timeout | Error::Backend(0)
                    );
                    let peer = self.engine.link(link).ok().map(|info| info.peer);
                    let mut retried = false;
                    if let (Some(index), Some(peer)) = (connecting, peer) {
                        if retryable {
                            let slot = self.slot(session);
                            let service = slot.and_then(|slot| slot.service);
                            let spsm = slot.map(|slot| slot.spsm).unwrap_or(0);
                            let closing = slot.is_some_and(|slot| slot.closing);
                            // 用持久计数判耗尽：connect_retry 每拍被清空，不能用它计数。
                            let total = slot.map(|slot| slot.connect_retry_total).unwrap_or(0);
                            if !closing && total < CONNECT_RETRY_MAX {
                                if let Some(service) = service {
                                    if let Ok((new_link, _fresh)) =
                                        self.engine.connect(session, peer, self.now)
                                    {
                                        self.pending[index].as_mut().unwrap().send =
                                            Some(SendId(new_link.0));
                                        let next = total + 1;
                                        super::connect_stage(0x4d05 | ((next as i32) & 0x0f));
                                        if let Some(slot) = self.slot_mut(session) {
                                            slot.connect_retry_total = next;
                                            slot.connect_retry =
                                                Some((service, new_link, peer, spsm, next));
                                        }
                                        retried = true;
                                    }
                                }
                            }
                        }
                    }
                    if !retried {
                        for i in 0..REQUESTS {
                            if let Some(request) = self.pending[i] {
                                if request.operation == qjs::OP_CONNECT
                                    && request.send == Some(SendId(link.0))
                                    || request.operation == qjs::OP_SEND && request.handle == link.0
                                {
                                    self.finish(i, None, Err(reason));
                                }
                            }
                        }
                        self.push(
                            owner,
                            Notice::Disconnect {
                                session: session.0,
                                link: link.0,
                                reason,
                            },
                        );
                    }
                }
            }
        }
    }
}

struct Shared(UnsafeCell<Runtime>);
unsafe impl Sync for Shared {}
static RUNTIME: Shared = Shared(UnsafeCell::new(Runtime::new()));
static PUMPING: AtomicBool = AtomicBool::new(false);
static ACTIVE: AtomicBool = AtomicBool::new(false);
/// 固件 RAM 一次性熔断标记：步骤 3 的 qjs::install 会改写 @aiot/core 的
/// vtable 与扩展链表（写死在固件 RAM，deactivate 无法撤销）。若用户在设置页
/// 反复点「开→关→开」，每次 activate 都会重复挂扩展链，导致链表出现重复节点、
/// 固件 BLE 子系统异常（真机表现为 hci worker 持续刷屏后不稳定/被迫恢复出厂）。
/// 该标记在本模块生命周期内一旦置位就不再清除：宿主只挂一次，之后任何次数的
/// 开关切换都绝不再次写固件 RAM。仅在重启（insmod 重新加载）时归零。
static FIRMWARE_PATCHED: AtomicBool = AtomicBool::new(false);

fn locked<T>(call: impl FnOnce(&mut Runtime) -> T) -> T {
    #[cfg(target_arch = "arm")]
    {
        // Single-core Cortex-M33: masking IRQs prevents task switches while touching
        // bounded state. Firmware allocations, IPC, callbacks and JS stay outside.
        let primask: u32;
        unsafe {
            ::core::arch::asm!("mrs {0}, PRIMASK", "cpsid i", out(reg) primask, options(nostack));
            let result = call(&mut *RUNTIME.0.get());
            if primask & 1 == 0 {
                ::core::arch::asm!("cpsie i", options(nostack));
            }
            result
        }
    }
    #[cfg(not(target_arch = "arm"))]
    {
        unsafe { call(&mut *RUNTIME.0.get()) }
    }
}

fn error_code(error: Error) -> i32 {
    match error {
        Error::Unsupported => qjs::ERROR_UNSUPPORTED,
        Error::InvalidArgument => qjs::ERROR_INVALID_ARGUMENT,
        Error::Busy => qjs::ERROR_BUSY,
        Error::Timeout => qjs::ERROR_TIMEOUT,
        Error::Disconnected => qjs::ERROR_DISCONNECTED,
        Error::ReceiveOverflow => qjs::ERROR_RECEIVE_OVERFLOW,
        Error::Backend(_) => qjs::ERROR_BACKEND,
        Error::NotReady => qjs::ERROR_BUSY,
    }
}
fn wake_owners() {
    let owners = locked(|runtime| {
        let mut owners = [0; MAX_SESSIONS + EVENTS + REQUESTS];
        for (index, event) in runtime.events.iter().enumerate() {
            if let Some(event) = event {
                owners[index] = event.owner;
            }
        }
        for (index, slot) in runtime.slots.iter().enumerate() {
            if let Some(slot) = slot {
                if slot.advertising_ready
                    || slot.scan_ready
                    || slot.stop_scan_ready
                    || slot.stop_advertising_ready
                    || (slot.closing && !slot.close_submitted)
                    || runtime.engine.links().any(|link| {
                        link.owner == slot.owner
                            && (runtime.engine.has_received(link.id)
                                || link.state == LinkState::CheckingService
                                || (!runtime.transmitting.contains(&Some(link.id))
                                    && runtime.pending.iter().flatten().any(|request| {
                                        request.operation == qjs::OP_SEND
                                            && request.handle == link.id.0
                                    })))
                    })
                {
                    owners[EVENTS + index] = slot.owner;
                }
            }
        }
        for (index, request) in runtime.pending.iter().enumerate() {
            if let Some(request) = request {
                if request.completed.is_some() {
                    owners[EVENTS + MAX_SESSIONS + index] = request.owner;
                }
            }
        }
        owners
    });
    for (index, owner) in owners.iter().copied().enumerate() {
        if owner != 0 && !owners[..index].contains(&owner) {
            qjs::notify(owner);
        }
    }
}
fn capabilities() -> qjs::Capabilities {
    qjs::Capabilities {
        supported: ACTIVE.load(Ordering::Acquire),
        max_links: DEVICE_MAX_LINKS as u32,
        max_service_id_bytes: MAX_SERVICE_ID_BYTES as u32,
        max_advertising_data_bytes: MAX_ADVERTISING_DATA_BYTES as u32,
    }
}
fn create_session(owner: u32, bytes: &[u8]) -> Result<u32, i32> {
    unsafe {
        qjs::trace(130);
    }
    if !ACTIVE.load(Ordering::Acquire) {
        return Err(qjs::ERROR_UNSUPPORTED);
    }
    let service = ::core::str::from_utf8(bytes).map_err(|_| qjs::ERROR_INVALID_ARGUMENT)?;
    let id = locked(|runtime| {
        let slot = runtime
            .slots
            .iter()
            .position(Option::is_none)
            .ok_or(Error::Busy)?;
        let id = runtime.engine.create_session(owner, service)?;
        runtime.slots[slot] = Some(Slot {
            id,
            owner,
            service: None,
            spsm: 0,
            data: AdvertisingData::EMPTY,
            advertising_ready: false,
            advertising_launching: false,
            stop_scan_ready: false,
            scan_ready: false,
            stop_advertising_ready: false,
            connect_retry: None,
            connect_retry_total: 0,
            closing: false,
            close_submitted: false,
        });
        Ok::<_, Error>(id)
    })
    .map_err(error_code)?;
    match backend::acquire(id) {
        Ok(service) => {
            unsafe {
                qjs::trace(131);
            }
            locked(|runtime| runtime.slot_mut(id).unwrap().service = Some(service));
            Ok(id.0)
        }
        Err(error) => {
            unsafe {
                qjs::trace(180 + error_code(error) as u32);
            }
            locked(|runtime| {
                runtime.engine.close_session(id);
                if let Some(index) = runtime
                    .slots
                    .iter()
                    .position(|slot| slot.is_some_and(|slot| slot.id == id))
                {
                    runtime.slots[index] = None;
                }
            });
            Err(error_code(error))
        }
    }
}

#[derive(Clone, Copy)]
#[allow(clippy::large_enum_variant)] // Bounded owned SDU crosses the lock without heap allocation.
enum Work {
    None,
    Scan(backend::Service),
    StopScan(backend::Service),
    Register(backend::Service),
    Advertise(SessionId, backend::Service, [u8; 31], usize),
    StopAdvertising(backend::Service),
    Connect(backend::Service, LinkId, Peer, u8),
    Close(backend::Service),
    Disconnect(backend::Service, LinkId),
    Send(backend::Service, Transmission),
}
fn perform(work: Work) -> Result<(), Error> {
    match work {
        Work::None => Ok(()),
        Work::Scan(service) => backend::start_scan(service),
        Work::StopScan(service) => backend::stop_scan(service),
        Work::Register(service) => backend::register(service),
        Work::Advertise(_, service, data, len) => backend::start_advertising(service, &data[..len]),
        Work::StopAdvertising(service) => backend::stop_advertising(service),
        Work::Connect(service, link, peer, spsm) => {
            super::connect_stage(0x4d10); // 提交到蓝色后端
            backend::connect(service, link, peer, spsm)
        }
        Work::Close(service) => backend::close(service),
        Work::Disconnect(service, link) => backend::disconnect(service, link),
        Work::Send(service, tx) => backend::send(service, tx.link, tx.send, tx.message.as_bytes()),
    }
}
fn request(
    owner: u32,
    operation: u32,
    handle: u32,
    token: u32,
    data: &[u8],
    peer_bytes: &[u8],
    flag: bool,
) -> Result<(), i32> {
    if !ACTIVE.load(Ordering::Acquire) {
        return Err(qjs::ERROR_UNSUPPORTED);
    }
    let (index, work) = locked(|runtime| -> Result<_, Error> {
        let link_operation = operation == qjs::OP_SEND || operation == qjs::OP_DISCONNECT;
        let session = if link_operation {
            runtime.engine.link(LinkId(handle))?.session
        } else {
            SessionId(handle)
        };
        let slot = runtime
            .slot(session)
            .filter(|slot| slot.owner == owner)
            .ok_or(Error::Disconnected)?;
        if slot.closing && operation != qjs::OP_CLOSE {
            return Err(Error::Disconnected);
        }
        let service = slot.service.ok_or(Error::Busy)?;
        let index = runtime.reserve(Request {
            owner,
            operation,
            handle,
            session,
            token,
            send: None,
            completed: None,
        })?;
        let result = (|| -> Result<Work, Error> {
            Ok(match operation {
                qjs::OP_START_SCAN => {
                    runtime.engine.begin_scan(session, flag)?;
                    if backend::client_ready() {
                        Work::Scan(service)
                    } else {
                        runtime.slot_mut(session).unwrap().scan_ready = true;
                        Work::None
                    }
                }
                qjs::OP_STOP_SCAN => {
                    if runtime.engine.begin_stop_scan(session)? {
                        runtime.slot_mut(session).unwrap().stop_scan_ready = true;
                        runtime.complete_operation(
                            handle,
                            qjs::OP_START_SCAN,
                            Err(Error::Disconnected),
                        );
                        Work::None
                    } else if runtime.engine.session(session)?.scan == ResourceState::Idle {
                        runtime.finish(index, None, Ok(()));
                        Work::None
                    } else {
                        Work::None
                    }
                }
                qjs::OP_START_ADVERTISING => {
                    let data = AdvertisingData::new(data)?;
                    runtime.engine.begin_advertising(session)?;
                    let slot = runtime.slot_mut(session).unwrap();
                    slot.data = data;
                    if slot.spsm == 0 {
                        Work::Register(service)
                    } else {
                        slot.advertising_ready = true;
                        Work::None
                    }
                }
                qjs::OP_STOP_ADVERTISING => {
                    if runtime.engine.begin_stop_advertising(session)? {
                        runtime.slot_mut(session).unwrap().advertising_ready = false;
                        runtime.complete_operation(
                            handle,
                            qjs::OP_START_ADVERTISING,
                            Err(Error::Disconnected),
                        );
                        if slot.advertising_launching {
                            runtime.slot_mut(session).unwrap().stop_advertising_ready = true;
                        } else {
                            runtime.engine.advertising_stopped(session)?;
                            runtime.finish(index, None, Ok(()));
                        }
                        Work::None
                    } else if runtime.engine.session(session)?.advertising == ResourceState::Idle {
                        runtime.finish(index, None, Ok(()));
                        Work::None
                    } else {
                        Work::None
                    }
                }
                qjs::OP_CONNECT => {
                    super::connect_stage(0x4d00); // OP_CONNECT 进入
                    // v85: 新一轮用户主动连接，持久重连计数归零（自动重连走 next_work，
                    // 不经过本分支，故不会误清零）。
                    if let Some(slot) = runtime.slot_mut(session) {
                        slot.connect_retry_total = 0;
                    }
                    let peer = Peer::decode(
                        ::core::str::from_utf8(peer_bytes).map_err(|_| Error::InvalidArgument)?,
                    )?;
                    super::connect_stage(0x4d01); // peer 解析成功
                    let spsm = runtime
                        .engine
                        .session(session)?
                        .peer(peer)
                        .ok_or(Error::InvalidArgument)?
                        .spsm;
                    let (link, fresh) = runtime.engine.connect(session, peer, runtime.now)?;
                    super::connect_stage(0x4d02); // link 已分配
                    runtime.pending[index].as_mut().unwrap().send = Some(SendId(link.0));
                    if runtime.engine.link(link)?.state == LinkState::Connected {
                        super::connect_stage(0x4d32); // 复用已连接链路
                        runtime.finish(index, Some(link), Ok(()));
                        Work::None
                    } else if fresh {
                        super::connect_stage(0x4d03); // fresh，准备蓝色后端发起 CoC
                        Work::Connect(service, link, peer, spsm)
                    } else {
                        super::connect_stage(0x4d04); // 已有在途链路，等待其完成
                        Work::None
                    }
                }
                qjs::OP_SEND => {
                    let send = runtime.engine.send(LinkId(handle), data)?;
                    runtime.pending[index].as_mut().unwrap().send = Some(send);
                    Work::None
                }
                qjs::OP_DISCONNECT => {
                    runtime
                        .engine
                        .close_link(LinkId(handle), Error::Disconnected)?;
                    // Completion waits until the backend actually reports Closed.
                    if runtime.engine.link(LinkId(handle))?.channel.is_none() {
                        runtime.finish(index, None, Ok(()));
                    }
                    Work::None
                }
                qjs::OP_CLOSE => {
                    if !slot.closing {
                        runtime.engine.close_session(session);
                        let slot = runtime.slot_mut(session).unwrap();
                        slot.closing = true;
                        slot.advertising_ready = false;
                        slot.connect_retry = None;
                        for i in 0..REQUESTS {
                            if i != index
                                && runtime.pending[i].is_some_and(|request| {
                                    request.handle == handle && request.operation != qjs::OP_CLOSE
                                })
                            {
                                runtime.finish(i, None, Err(Error::Disconnected));
                            }
                        }
                    }
                    Work::None
                }
                _ => return Err(Error::InvalidArgument),
            })
        })();
        match result {
            Ok(work) => {
                runtime.collect_core_events();
                Ok((index, work))
            }
            Err(error) => {
                runtime.pending[index] = None;
                Err(error)
            }
        }
    })
    .map_err(error_code)?;
    if !backend::client_ready()
        && matches!(operation, qjs::OP_START_SCAN | qjs::OP_START_ADVERTISING)
    {
        if let Err(error) = backend::ensure_client() {
            locked(|runtime| {
                runtime.finish(index, None, Err(error));
                runtime.collect_core_events();
            });
            wake_owners();
            return Ok(());
        }
    }
    // v84: Work 是 Copy，perform 前留一份，供 connect 首次失败时登记重试。
    let work_snapshot = work;
    if let Err(error) = perform(work) {
        unsafe {
            qjs::trace(if operation == qjs::OP_CLOSE { 159 } else { 158 });
            qjs::trace(error_code(error) as u32);
        }
        if operation == qjs::OP_CONNECT {
            // 0x4d40 + 错误码：提交 CoC 失败（ready/Busy/Backend 等）。
            super::connect_stage(0x4d40 | (error_code(error) as i32 & 0x0f));
        }
        if error == Error::NotReady || (operation == qjs::OP_CONNECT && error == Error::Busy) {
            // v84: connect 的 NotReady/Busy 是底层未就绪（owner/CID 竞态），
            // 登记 connect_retry 下一拍重试；绝不能像旧代码那样转成 scan_ready（会吞掉连接）。
            if let Work::Connect(service, link, peer, spsm) = work_snapshot {
                let scheduled = locked(|runtime| {
                    let slot = runtime.slot_mut(SessionId(handle))?;
                    let tries = slot.connect_retry.map_or(0, |(_, _, _, _, t)| t);
                    if tries >= CONNECT_RETRY_MAX {
                        return None;
                    }
                    super::connect_stage(0x4d05 | (((tries + 1) as i32) & 0x0f));
                    slot.connect_retry = Some((service, link, peer, spsm, tries + 1));
                    Some(())
                });
                if scheduled.is_some() {
                    wake_owners();
                    return Ok(());
                }
                // 重试耗尽：落到下面的终结逻辑。
            } else if error == Error::NotReady {
                if operation == qjs::OP_CONNECT {
                    super::connect_stage(0x4d41);
                }
                locked(|runtime| {
                    if let Some(slot) = runtime.slot_mut(SessionId(handle)) {
                        slot.scan_ready = true;
                    }
                });
                wake_owners();
                return Ok(());
            }
        }
        locked(|runtime| {
            if let Some(request) = runtime.pending[index] {
                match request.operation {
                    qjs::OP_START_SCAN => {
                        let _ = runtime.engine.scan_started(SessionId(handle), Err(error));
                    }
                    qjs::OP_START_ADVERTISING => {
                        let _ = runtime
                            .engine
                            .advertising_started(SessionId(handle), Err(error));
                    }
                    qjs::OP_CONNECT => {
                        if let Some(link) = request.send {
                            let _ = runtime.engine.close_link(LinkId(link.0), error);
                        }
                    }
                    _ => (),
                }
            }
            runtime.finish(index, None, Err(error));
            runtime.collect_core_events();
        });
    }
    pump();
    wake_owners();
    Ok(())
}

fn apply_event(
    runtime: &mut Runtime,
    event: backend::Event<'_>,
) -> Option<(backend::Service, backend::IncomingId, Result<LinkId, Error>)> {
    let mut incoming = None;
    match event {
        backend::Event::ClientReady => {
            // Deferred GAP work proceeds on the owner drain/background pump.
        }
        backend::Event::ClientFailed { error } => {
            for index in 0..MAX_SESSIONS {
                let Some((id, stop_scan, stop_advertising)) = (|| {
                    let slot = runtime.slots[index].as_mut()?;
                    let id = slot.id;
                    slot.scan_ready = false;
                    slot.advertising_ready = false;
                    let scan_state = runtime.engine.session(id).map(|session| session.scan);
                    let adv_state = runtime
                        .engine
                        .session(id)
                        .map(|session| session.advertising);
                    if scan_state == Ok(ResourceState::Stopping) {
                        let _ = runtime.engine.scan_stopped(id);
                        slot.stop_scan_ready = false;
                    } else {
                        let _ = runtime.engine.scan_started(id, Err(error));
                    }
                    if adv_state == Ok(ResourceState::Stopping) {
                        let _ = runtime.engine.advertising_stopped(id);
                        slot.stop_advertising_ready = false;
                    } else {
                        let _ = runtime.engine.advertising_started(id, Err(error));
                    }
                    Some((
                        id,
                        scan_state == Ok(ResourceState::Stopping),
                        adv_state == Ok(ResourceState::Stopping),
                    ))
                })() else {
                    continue;
                };
                if stop_scan {
                    runtime.complete_operation(id.0, qjs::OP_STOP_SCAN, Ok(()));
                }
                if stop_advertising {
                    runtime.complete_operation(id.0, qjs::OP_STOP_ADVERTISING, Ok(()));
                }
                runtime.complete_operation(id.0, qjs::OP_START_SCAN, Err(error));
                runtime.complete_operation(id.0, qjs::OP_START_ADVERTISING, Err(error));
            }
        }
        backend::Event::Registered { session, spsm } => {
            if let Some(slot) = runtime.slot_mut(session) {
                slot.spsm = spsm;
                if !slot.closing {
                    slot.advertising_ready = true;
                }
            }
        }
        backend::Event::ScanStarted { session, status } => {
            let result = if status == 0 {
                Ok(())
            } else {
                Err(Error::Backend(status as i32))
            };
            let previous = runtime.engine.session(session).map(|session| session.scan);
            if previous == Ok(ResourceState::Starting) {
                let _ = runtime.engine.scan_started(session, result);
            } else if previous == Ok(ResourceState::Stopping) && status != 0 {
                let _ = runtime.engine.scan_stopped(session);
                if let Some(slot) = runtime.slot_mut(session) {
                    slot.stop_scan_ready = false;
                }
                runtime.complete_operation(session.0, qjs::OP_STOP_SCAN, Ok(()));
            }
            runtime.complete_operation(
                session.0,
                qjs::OP_START_SCAN,
                if previous == Ok(ResourceState::Stopping) {
                    Err(Error::Disconnected)
                } else {
                    result
                },
            );
        }
        backend::Event::ScanStopped { session } => {
            let _ = runtime.engine.scan_stopped(session);
            if let Some(slot) = runtime.slot_mut(session) {
                slot.stop_scan_ready = false;
            }
            runtime.complete_operation(session.0, qjs::OP_STOP_SCAN, Ok(()));
        }
        backend::Event::Advertisement {
            session,
            peer,
            rssi,
            data,
            ..
        } => {
            if let Some(record) = runtime.engine.advertisement(session, peer, rssi, data) {
                if let Some(owner) = runtime.session_owner(session) {
                    runtime.push(
                        owner,
                        Notice::Advertisement {
                            session: session.0,
                            peer: record,
                        },
                    );
                }
            }
        }
        backend::Event::AdvertisingStarted { session, status } => {
            if let Some(slot) = runtime.slot_mut(session) {
                slot.advertising_launching = status == 0;
            }
            let result = if status == 0 {
                Ok(())
            } else {
                Err(Error::Backend(status as i32))
            };
            let previous = runtime
                .engine
                .session(session)
                .map(|session| session.advertising);
            if previous == Ok(ResourceState::Starting) {
                let _ = runtime.engine.advertising_started(session, result);
            } else if previous == Ok(ResourceState::Stopping) && status != 0 {
                let _ = runtime.engine.advertising_stopped(session);
                if let Some(slot) = runtime.slot_mut(session) {
                    slot.stop_advertising_ready = false;
                }
                runtime.complete_operation(session.0, qjs::OP_STOP_ADVERTISING, Ok(()));
            }
            runtime.complete_operation(
                session.0,
                qjs::OP_START_ADVERTISING,
                if previous == Ok(ResourceState::Stopping) {
                    Err(Error::Disconnected)
                } else {
                    result
                },
            );
        }
        backend::Event::AdvertisingStopped { session, status } => {
            if let Some(slot) = runtime.slot_mut(session) {
                slot.stop_advertising_ready = false;
                slot.advertising_launching = false;
            }
            let _ = runtime.engine.advertising_stopped(session);
            runtime.complete_operation(
                session.0,
                qjs::OP_STOP_ADVERTISING,
                if status == 0 {
                    Ok(())
                } else {
                    Err(Error::Backend(status as i32))
                },
            );
        }
        backend::Event::Incoming {
            session,
            request,
            peer,
            ..
        } => {
            if let Some(service) = runtime.slot(session).and_then(|slot| slot.service) {
                let available = runtime
                    .events
                    .iter()
                    .filter(|event| event.is_none())
                    .count();
                let reserved = runtime.pending.iter().flatten().count();
                let link = if available >= reserved + 2 {
                    runtime.engine.accept(session, peer, runtime.now)
                } else {
                    Err(Error::Busy)
                };
                incoming = Some((service, request, link));
            }
        }
        backend::Event::Assigned { link, .. } => {
            super::connect_stage(0x4d20); // CoC channel CID 已分配 (event2)
            let _ = runtime.engine.acl_connected(link);
            super::connect_stage(0x4d21); // acl_connected -> Opening
        }
        backend::Event::Opened {
            link,
            cid,
            remote_receive_mtu,
        } => {
            super::connect_stage(0x4d22); // CoC channel 打开 (event3)
            let _ = runtime.engine.channel_opened(link, cid, remote_receive_mtu);
            super::connect_stage(0x4d23); // channel_opened -> CheckingService
        }
        backend::Event::Data { link, data, .. } => {
            super::connect_stage(0x4d31); // 收到对端数据帧（多数是 HELLO）
            let _ = runtime.engine.receive(link, data);
        }
        backend::Event::Credits { .. } => (),
        backend::Event::Submitted { link, send } => {
            for slot in &mut runtime.transmitting {
                if *slot == Some(link) {
                    *slot = None;
                }
            }
            let _ = runtime.engine.transmission_submitted(link, send);
            if let Some(send) = send {
                for i in 0..REQUESTS {
                    if runtime.pending[i].is_some_and(|request| {
                        request.operation == qjs::OP_SEND
                            && request.handle == link.0
                            && request.send == Some(send)
                    }) {
                        runtime.finish(i, None, Ok(()));
                    }
                }
            }
        }
        backend::Event::Closed { link, reason, .. } => {
            let _ = runtime.engine.channel_closed(
                link,
                if reason == 0 {
                    Error::Disconnected
                } else {
                    Error::Backend(reason as i32)
                },
            );
            runtime.complete_operation(link.0, qjs::OP_DISCONNECT, Ok(()));
        }
        backend::Event::Failed {
            session,
            link,
            operation,
            error,
        } => {
            if let Some(link) = link {
                for slot in &mut runtime.disconnecting {
                    if *slot == Some(link) {
                        *slot = None;
                    }
                }
                let _ = runtime.engine.close_link(link, error);
            } else if error == Error::NotReady && matches!(operation, 1 | 3) {
                // GAP may have enabled an OFF adapter. Keep the original
                // request pending until a later owner drain observes ON.
                if let Some(slot) = runtime.slot_mut(session) {
                    if operation == 1 {
                        slot.scan_ready = true;
                    } else {
                        slot.advertising_ready = true;
                    }
                }
            } else {
                match operation {
                    1 => {
                        if runtime.engine.session(session).map(|session| session.scan)
                            == Ok(ResourceState::Stopping)
                        {
                            let _ = runtime.engine.scan_stopped(session);
                            if let Some(slot) = runtime.slot_mut(session) {
                                slot.stop_scan_ready = false;
                            }
                            runtime.complete_operation(session.0, qjs::OP_STOP_SCAN, Ok(()));
                        } else {
                            let _ = runtime.engine.scan_started(session, Err(error));
                        }
                        runtime.complete_operation(session.0, qjs::OP_START_SCAN, Err(error));
                    }
                    2 => {
                        if let Some(slot) = runtime.slot_mut(session) {
                            slot.stop_scan_ready = true;
                        }
                        runtime.complete_operation(session.0, qjs::OP_STOP_SCAN, Err(error));
                    }
                    3 => {
                        if runtime
                            .engine
                            .session(session)
                            .map(|session| session.advertising)
                            == Ok(ResourceState::Stopping)
                        {
                            let _ = runtime.engine.advertising_stopped(session);
                            if let Some(slot) = runtime.slot_mut(session) {
                                slot.stop_advertising_ready = false;
                            }
                            runtime.complete_operation(session.0, qjs::OP_STOP_ADVERTISING, Ok(()));
                        } else {
                            let _ = runtime.engine.advertising_started(session, Err(error));
                        }
                        runtime.complete_operation(
                            session.0,
                            qjs::OP_START_ADVERTISING,
                            Err(error),
                        );
                    }
                    4 => {
                        if let Some(slot) = runtime.slot_mut(session) {
                            slot.stop_advertising_ready = true;
                        }
                        runtime.complete_operation(session.0, qjs::OP_STOP_ADVERTISING, Err(error));
                    }
                    _ => {
                        if let Some(slot) = runtime.slot_mut(session) {
                            if slot.closing {
                                slot.close_submitted = false;
                            }
                        }
                        runtime.complete_operation(
                            session.0,
                            qjs::OP_START_ADVERTISING,
                            Err(error),
                        );
                        let _ = runtime.engine.advertising_started(session, Err(error));
                    }
                }
            }
        }
        backend::Event::ServiceClosed { session } => {
            let links: [Option<LinkId>; DEVICE_MAX_LINKS] = ::core::array::from_fn(|index| {
                runtime
                    .engine
                    .links()
                    .filter(|link| link.session == session)
                    .nth(index)
                    .map(|link| link.id)
            });
            for link in links.into_iter().flatten() {
                let _ = runtime.engine.channel_closed(link, Error::Disconnected);
                runtime.complete_operation(link.0, qjs::OP_DISCONNECT, Ok(()));
            }
            runtime.complete_operation(session.0, qjs::OP_CLOSE, Ok(()));
            if let Some(slot) = runtime
                .slots
                .iter_mut()
                .find(|slot| slot.is_some_and(|slot| slot.id == session))
            {
                *slot = None;
            }
        }
    }
    runtime.collect_core_events();
    incoming
}
fn receive(event: backend::Event<'_>) {
    let event_stage = match event {
        backend::Event::Registered { .. } => 140,
        backend::Event::ScanStarted { .. } => 141,
        backend::Event::ScanStopped { .. } => 142,
        backend::Event::AdvertisingStarted { .. } => 143,
        backend::Event::AdvertisingStopped { .. } => 144,
        backend::Event::ServiceClosed { .. } => 145,
        backend::Event::Submitted { .. } => 146,
        backend::Event::Closed { .. } => 147,
        backend::Event::Failed { .. } => 148,
        backend::Event::Incoming { .. } => 149,
        backend::Event::Assigned { .. } => 150,
        backend::Event::Opened { .. } => 151,
        backend::Event::Data { .. } => 152,
        backend::Event::Advertisement { .. } => 153,
        backend::Event::Credits { .. } => 154,
        backend::Event::ClientReady => 155,
        backend::Event::ClientFailed { .. } => 156,
    };
    unsafe {
        qjs::trace(event_stage);
    }
    let incoming = locked(|runtime| apply_event(runtime, event));
    if let Some((service, request, link)) = incoming {
        match link {
            Ok(link) => {
                if let Err(error) = backend::accept(service, request, link) {
                    let _ = backend::reject(service, request);
                    locked(|runtime| {
                        let _ = runtime.engine.close_link(link, error);
                        runtime.collect_core_events();
                    });
                }
            }
            Err(_) => {
                let _ = backend::reject(service, request);
            }
        }
    }
    wake_owners();
}

fn next_work(runtime: &mut Runtime) -> Work {
    for slot in runtime.slots.iter_mut().flatten() {
        let Some(service) = slot.service else {
            continue;
        };
        if slot.closing && !slot.close_submitted {
            slot.close_submitted = true;
            return Work::Close(service);
        }
        if slot.stop_scan_ready && !slot.closing {
            slot.stop_scan_ready = false;
            return Work::StopScan(service);
        }
        if slot.scan_ready && !slot.closing && backend::client_ready() {
            unsafe {
                qjs::trace(190);
            }
            slot.scan_ready = false;
            return Work::Scan(service);
        }
        // v84: 首次 connect 若因底层未就绪失败，下一拍重发同一 CoC 请求。
        if let Some((retry_service, link, peer, spsm, tries)) = slot.connect_retry {
            if !slot.closing && backend::client_ready() {
                slot.connect_retry = None;
                super::connect_stage(0x4d06 | ((tries as i32) & 0x0f)); // 重试发起：06=第1次,07=第2次...
                return Work::Connect(retry_service, link, peer, spsm);
            }
        }
        if slot.stop_advertising_ready && !slot.closing {
            slot.stop_advertising_ready = false;
            return Work::StopAdvertising(service);
        }
        if slot.advertising_ready && !slot.closing && backend::client_ready() {
            slot.advertising_ready = false;
            if let Ok(session) = runtime.engine.session(slot.id) {
                if session.advertising != ResourceState::Starting {
                    continue;
                }
                let advertisement = Advertisement {
                    uuid: session.uuid,
                    spsm: slot.spsm,
                    data: slot.data,
                };
                let mut data = [0; 31];
                if let Ok(len) = advertisement.encode(&mut data) {
                    slot.advertising_launching = true;
                    return Work::Advertise(slot.id, service, data, len);
                }
            }
        }
    }
    if let Some((link, _)) = runtime.engine.next_disconnect() {
        if !runtime.disconnecting.contains(&Some(link)) {
            if let Ok(info) = runtime.engine.link(link) {
                if let Some(slot) = runtime.slot(info.session) {
                    if let Some(service) = slot.service {
                        if let Some(slot) =
                            runtime.disconnecting.iter_mut().find(|slot| slot.is_none())
                        {
                            *slot = Some(link);
                        }
                        return Work::Disconnect(service, link);
                    }
                }
            }
        }
    }
    for _ in 0..DEVICE_MAX_LINKS {
        if let Some(tx) = runtime.engine.next_transmission() {
            if runtime.transmitting.contains(&Some(tx.link)) {
                continue;
            }
            if let Ok(info) = runtime.engine.link(tx.link) {
                if let Some(service) = runtime.slot(info.session).and_then(|slot| slot.service) {
                    if tx.send.is_none() {
                        super::connect_stage(0x4d30); // 发送 HELLO（service 校验帧）
                    }
                    if let Some(slot) = runtime.transmitting.iter_mut().find(|slot| slot.is_none())
                    {
                        *slot = Some(tx.link);
                    }
                    return Work::Send(service, tx);
                }
            }
        }
    }
    Work::None
}
fn pump() {
    if PUMPING.swap(true, Ordering::AcqRel) {
        return;
    }
    for _ in 0..16 {
        let work = locked(next_work);
        if matches!(work, Work::None) {
            break;
        }
        if let Err(error) = perform(work) {
            unsafe {
                qjs::trace(160);
                qjs::trace(error_code(error) as u32);
            }
            locked(|runtime| match work {
                Work::Send(_, tx) => {
                    for slot in &mut runtime.transmitting {
                        if *slot == Some(tx.link) {
                            *slot = None;
                        }
                    }
                    if error != Error::Busy {
                        let _ = runtime.engine.close_link(tx.link, error);
                    }
                }
                Work::Disconnect(_, link) => {
                    for slot in &mut runtime.disconnecting {
                        if *slot == Some(link) {
                            *slot = None;
                        }
                    }
                    if error != Error::Busy {
                        let _ = runtime.engine.channel_closed(link, error);
                    }
                }
                Work::Close(service) => {
                    for slot in runtime.slots.iter_mut().flatten() {
                        if slot.service == Some(service) {
                            slot.close_submitted = false;
                        }
                    }
                }
                Work::Advertise(id, _, _, _) => {
                    if error == Error::NotReady {
                        if let Some(slot) = runtime.slot_mut(id) {
                            slot.advertising_ready = true;
                        }
                    } else {
                        if let Some(slot) = runtime.slot_mut(id) {
                            slot.advertising_launching = false;
                        }
                        let _ = runtime.engine.advertising_started(id, Err(error));
                        runtime.complete_operation(id.0, qjs::OP_START_ADVERTISING, Err(error));
                    }
                }
                Work::Scan(service) => {
                    let mut failed = None;
                    for slot in runtime.slots.iter_mut().flatten() {
                        if slot.service == Some(service) {
                            if error == Error::NotReady {
                                slot.scan_ready = true;
                            } else {
                                failed = Some(slot.id);
                            }
                        }
                    }
                    if let Some(id) = failed {
                        let _ = runtime.engine.scan_started(id, Err(error));
                        runtime.complete_operation(id.0, qjs::OP_START_SCAN, Err(error));
                    }
                }
                Work::StopScan(service) | Work::StopAdvertising(service) => {
                    for slot in runtime.slots.iter_mut().flatten() {
                        if slot.service == Some(service) {
                            if matches!(work, Work::StopScan(_)) {
                                slot.stop_scan_ready = true;
                            } else {
                                slot.stop_advertising_ready = true;
                            }
                        }
                    }
                }
                Work::Connect(service, link, peer, spsm) => {
                    // v84: 首次建链因底层未就绪(Busy/NotReady)失败时，登记到 slot 下一拍重试；
                    // 不 close_link，让 pending 请求保持挂起（快应用停留在"连接中"直到成功）。
                    // 其它错误或重试耗尽才按原路径终结。
                    let retryable = matches!(error, Error::Busy | Error::NotReady)
                        || matches!(error, Error::Backend(n) if n == 0);
                    let mut exhausted = false;
                    let mut scheduled = false;
                    for slot in runtime.slots.iter_mut().flatten() {
                        if slot.service != Some(service) {
                            continue;
                        }
                        if !retryable {
                            exhausted = true;
                            break;
                        }
                        let tries = match slot.connect_retry {
                            Some((_, _, _, _, t)) => t,
                            None => 0,
                        };
                        if tries >= CONNECT_RETRY_MAX {
                            exhausted = true;
                            slot.connect_retry = None;
                            break;
                        }
                        slot.connect_retry = Some((service, link, peer, spsm, tries + 1));
                        super::connect_stage(0x4d05 | (((tries + 1) as i32) & 0x0f)); // 05=已登记重试
                        scheduled = true;
                        break;
                    }
                    if exhausted {
                        // 与原行为一致：终结该 link 上的 pending 请求。
                        for i in 0..runtime.pending.len() {
                            if runtime.pending[i].and_then(|r| r.send) == Some(SendId(link.0)) {
                                let _ = runtime.engine.close_link(link, error);
                                runtime.finish(i, None, Err(error));
                                break;
                            }
                        }
                    }
                    let _ = scheduled;
                }
                _ => (),
            });
            if error == Error::Busy {
                break;
            }
        }
        locked(|runtime| runtime.collect_core_events());
    }
    PUMPING.store(false, Ordering::Release);
}

fn close_owner(owner: u32) {
    locked(|runtime| {
        for request in &mut runtime.pending {
            if request.is_some_and(|request| request.owner == owner) {
                *request = None;
            }
        }
        runtime.remove_owner_events(owner);
        let ids = runtime
            .slots
            .map(|slot| slot.filter(|slot| slot.owner == owner).map(|slot| slot.id));
        for id in ids.into_iter().flatten() {
            runtime.engine.close_session(id);
            let slot = runtime.slot_mut(id).unwrap();
            slot.owner = 0;
            slot.closing = true;
            slot.advertising_ready = false;
        }
        runtime.collect_core_events();
    });
    pump();
}
fn next_event(owner: u32, output: &mut qjs::Event) -> bool {
    pump();
    locked(|runtime| {
        runtime.collect_core_events();
        runtime.flush_completions();
        *output = qjs::Event::EMPTY;
        if let Some(index) = runtime
            .events
            .iter()
            .position(|event| event.is_some_and(|event| event.owner == owner))
        {
            unsafe {
                qjs::trace(170);
            }
            let event = runtime.events[index].take().unwrap();
            // Compact to preserve FIFO across reused slots.
            runtime.events[index..].rotate_left(1);
            match event.notice {
                Notice::Complete {
                    token,
                    session,
                    link,
                    peer,
                    max_message,
                    error,
                } => {
                    output.kind = qjs::EVENT_COMPLETE;
                    output.token = token;
                    output.session = session;
                    output.link = link;
                    output.max_message_bytes = max_message;
                    if let Some(peer) = peer {
                        output.peer = peer.encode();
                        output.peer_len = 14;
                    }
                    if let Some(error) = error {
                        output.error = error_code(error);
                        if let Error::Backend(raw) = error {
                            output.backend_error = raw;
                        }
                    }
                }
                Notice::Advertisement { session, peer } => {
                    output.kind = qjs::EVENT_ADVERTISEMENT;
                    output.session = session;
                    output.peer = peer.peer.encode();
                    output.peer_len = 14;
                    output.rssi = peer.rssi as i32;
                    output.data_len = peer.data.as_bytes().len();
                    output.data[..output.data_len].copy_from_slice(peer.data.as_bytes());
                }
                Notice::Connection {
                    session,
                    link,
                    peer,
                    max_message,
                } => {
                    output.kind = qjs::EVENT_CONNECTION;
                    output.session = session;
                    output.link = link;
                    output.peer = peer.encode();
                    output.peer_len = 14;
                    output.max_message_bytes = max_message;
                }
                Notice::Disconnect {
                    session,
                    link,
                    reason,
                } => {
                    output.kind = qjs::EVENT_DISCONNECT;
                    output.session = session;
                    output.link = link;
                    output.error = error_code(reason);
                    if let Error::Backend(raw) = reason {
                        output.backend_error = raw;
                    }
                }
            }
            return true;
        }
        let id = runtime
            .engine
            .links()
            .find(|link| link.owner == owner && link.state == LinkState::Connected)
            .map(|link| link.id);
        if let Some(id) = id {
            if let Ok(Some(message)) = runtime.engine.take_received(id) {
                output.kind = qjs::EVENT_DATA;
                output.session = runtime.engine.link(id).unwrap().session.0;
                output.link = id.0;
                output.data_len = message.as_bytes().len();
                output.data[..output.data_len].copy_from_slice(message.as_bytes());
                return true;
            }
        }
        false
    })
}


/// 打开实验开关后调用：分步把 runtime 标为 ACTIVE、挂 backend、挂 QJS 宿主。
///
/// 阶段码（可由 `astrolink::detail()` 读）：
///   0x4C01 ABI 校验 → 02 backend install → 03 QJS 宿主 attach → 04 完成。
/// 任一步失败立即回滚到关闭态，绝不留下半激活状态。
pub fn activate() -> Result<(), i32> {
    if ACTIVE.load(Ordering::Acquire) {
        return Ok(());
    }
    // 步骤 1：固件 ABI 只读取证。不匹配直接拒绝，绝不触碰任何入口地址。
    super::activation_detail(0x4c01);
    if !backend::firmware_verified() {
        super::activation_detail(0x4c81); // 校验失败
        return Err(qjs::ERROR_UNSUPPORTED);
    }
    // 步骤 2：安装 BLE 后端事件汇（alink-full 才真正挂固件；默认构建返回
    // Unsupported 并在这里安全退出）。
    super::activation_detail(0x4c02);
    if let Err(error) = backend::install(receive) {
        super::activation_detail(0x4c82);
        return Err(error_code(error));
    }
    // 步骤 3：alink-full 时把四个原语挂到 @aiot/core 的扩展链。install 只用
    // ctx 做非空判定，真实 Context 由框架初始化应用时回调传入；这里传占位符。
    #[cfg(feature = "alink-full")]
    {
        // 硬闸：fw_abi::SUPPORTED=false 时绝不挂 QJS 宿主（挂接会写 framework
        // vtable 与扩展链表等固件 RAM，是 bootloop 的主要风险面）。真机确认
        // 要启用时才把该常量改为 true 并重编/重打包。
        if !super::fw_abi::SUPPORTED {
            super::activation_detail(0x4c84); // 宿主被安全闸拦截
            return Err(qjs::ERROR_UNSUPPORTED);
        }
        // 一次性熔断：qjs::install 写死的固件 RAM 无法由 deactivate 撤销，
        // 反复开关若重复挂扩展链会破坏固件。已挂过就绝不再次写固件。
        if FIRMWARE_PATCHED.load(Ordering::Acquire) {
            // 宿主已在先前成功挂接，本次仅恢复本模块的 ACTIVE 标志，不碰固件。
            super::activation_detail(0x4c05); // 复用已挂宿主
        } else {
            super::activation_detail(0x4c03);
            // 占位非空指针：legacy::install 不解引用 ctx，只判空。
            let placeholder = core::ptr::NonNull::<u8>::dangling().as_ptr();
            // SAFETY: legacy::install 只把 ctx 当非空占位符判别，实际 Context 由
            // 框架初始化应用时回调传入；固件地址在步骤 1 已通过 ABI 校验。
            let install_result = unsafe { super::qjs::install(placeholder.cast(), &ADAPTER) };
            if let Err(code) = install_result {
                super::activation_detail(0x4c83);
                return Err(code);
            }
            // 只在真正写成功后置位，确保「最多一次」；失败不置位，允许重试。
            FIRMWARE_PATCHED.store(true, Ordering::Release);
        }
        // v86: 把 runtime 的通知出口接到 QJS 宿主（feature::notify）。
        // 之前 api::notify 依赖的静态回调 NOTIFY 从未被 set_notify 注册过——
        // runtime.rs 里的 qjs::notify() 实际落到 api::notify（空操作）。
        // 后果：BLE 侧收到 DATA/Connection 等事件时 wake_owners() 唤不醒快应用
        // 任务，必须等 JS 自己再调一次 request()/subscribe()（内部 notify）才
        // 顺带排空事件队列。真机表现就是"必须先发一次消息才能收到对端数据、
        // 不刷新看不到状态、对端久等判掉线"。这里在激活成功路径补上桥接。
        super::api::set_notify(Some(super::qjs::notify));
    }
    ACTIVE.store(true, Ordering::Release);
    super::activation_detail(0x4c04);
    Ok(())
}

/// 关闭实验开关：不再接新请求；已有会话等下次重启清空（与 astrolink
/// 的 resident-after-activation 语义一致，不强拆固件 BLE 句柄）。
pub fn deactivate() {
    ACTIVE.store(false, Ordering::Release);
}

pub fn is_active() -> bool {
    ACTIVE.load(Ordering::Acquire)
}

/// 把一次性 UI 任务登记到下一拍执行（对齐 astrolink `runtime::post_ui`）。
/// 默认构建无 `alink-full` 时直接返回 NotReady。
#[cfg(feature = "alink-full")]
pub(crate) fn post_ui(callback: super::canopus_shim::CbUiTask) -> Result<(), Error> {
    if !ACTIVE.load(Ordering::Acquire) {
        return Err(Error::NotReady);
    }
    super::canopus_shim::post_ui(callback)
}

#[cfg(not(feature = "alink-full"))]
pub(crate) fn post_ui(_callback: unsafe extern "C" fn(*const (), *mut ::core::ffi::c_void)) -> Result<(), Error> {
    Err(Error::Unsupported)
}

/// 由 chaos 的 200ms 定时拍驱动：推进连接超时并泵一次后台工作队列。
pub fn tick(now_ms: u64) {
    if !ACTIVE.load(Ordering::Acquire) {
        return;
    }
    locked(|runtime| {
        runtime.now = now_ms;
        runtime.engine.tick(now_ms);
        runtime.collect_core_events();
    });
    pump();
    wake_owners();
}

pub static ADAPTER: qjs::Adapter = qjs::Adapter {
    capabilities,
    create_session,
    request,
    close_owner,
    next_event,
};
