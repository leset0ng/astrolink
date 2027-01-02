//! 模块内自检（不碰固件）：协议编解码、状态机、接口参数校验与事件字段布局。

use super::api::*;
use super::core::*;
use super::js_api::*;
use super::protocol::*;

struct Spy {
    names: [u8; 256],
    len: usize,
    ints: u32,
    bools: u32,
    strings: u32,
    binaries: u32,
}

impl Spy {
    fn new() -> Self {
        Self {
            names: [0; 256],
            len: 0,
            ints: 0,
            bools: 0,
            strings: 0,
            binaries: 0,
        }
    }
    fn push_name(&mut self, name: &[u8]) {
        let mut i = 0;
        while i < name.len() && self.len < 256 {
            self.names[self.len] = name[i];
            self.len += 1;
            i += 1;
        }
    }
}

impl FieldSink for Spy {
    fn int(&mut self, name: &[u8], _: i32) {
        self.ints += 1;
        self.push_name(name);
    }
    fn boolean(&mut self, name: &[u8], _: bool) {
        self.bools += 1;
        self.push_name(name);
    }
    fn string(&mut self, name: &[u8], _: &[u8]) {
        self.strings += 1;
        self.push_name(name);
    }
    fn binary(&mut self, name: &[u8], _: &[u8]) {
        self.binaries += 1;
        self.push_name(name);
    }
}

fn hello_of(service: &str) -> [u8; MAX_HELLO_BYTES] {
    let uuid = ServiceId::new(service).unwrap().uuid();
    let mut out = [0u8; MAX_HELLO_BYTES];
    let n = encode_hello(uuid, &mut out);
    debug_assert_eq!(n, MAX_HELLO_BYTES);
    out
}

/// 建一条已握手完成的出站链路。
fn ready_link(engine: &mut Engine<16>, now: u64) -> (SessionId, LinkId, Peer) {
    let now = core::hint::black_box(now);
    let service = core::hint::black_box("chat");
    let sid = engine.create_session(1, service).unwrap();
    engine.begin_scan(sid, false).unwrap();
    engine.scan_started(sid, Ok(())).unwrap();
    let uuid = ServiceId::new(service).unwrap().uuid();
    let adv = Advertisement {
        uuid,
        spsm: 0x90,
        data: AdvertisingData::new(&[1, 2, 3]).unwrap(),
    };
    let mut buf = [0u8; LEGACY_ADVERTISING_BYTES];
    let n = adv.encode(&mut buf).unwrap();
    let _ = core::hint::black_box(&mut buf);
    let peer = Peer {
        address: [1, 2, 3, 4, 5, 6],
        address_type: 1,
    };
    assert!(engine.advertisement(sid, peer, -40, &buf[..n]).is_some());
    let (link, fresh) = engine.connect(sid, peer, now).unwrap();
    assert!(fresh);
    engine.acl_connected(link).unwrap();
    engine.channel_opened(link, 0x40, 4096).unwrap();
    let tx = engine.next_transmission().unwrap();
    assert!(tx.send.is_none());
    engine.transmission_submitted(link, None).unwrap();
    let hello = hello_of(service);
    engine.receive(link, &hello).unwrap();
    match engine.take_event() {
        Some(super::core::Event::Connected { link: l, .. }) if l == link => {}
        _ => panic!("expected Connected event"),
    }
    (sid, link, peer)
}

/// 返回 (通过数, 失败掩码)；失败掩码按检查项编号占位。
#[inline(never)]
pub fn run() -> (u32, u32) {
    let mut passed = 0u32;
    let mut failed = 0u32;
    let mut check = |ok: bool, bit: u32| {
        if ok {
            passed += 1;
        } else {
            failed |= 1 << bit;
        }
    };

    // 0: UUID 向量
    let expect = [
        0x69, 0x7f, 0x5b, 0x54, 0xac, 0x75, 0x72, 0x77, 0xb8, 0x06, 0xe9, 0x7b, 0x40, 0x61, 0x45,
        0x53,
    ];
    let expect = core::hint::black_box(expect);
    check(derive_uuid(b"chat") == expect, 0);

    // 1: 广播编解码往返
    let adv = Advertisement {
        uuid: derive_uuid(b"chat"),
        spsm: 0x90,
        data: AdvertisingData::new(core::hint::black_box(&[0xa5u8, 1, 2, 3, 4, 5, 6, 7])).unwrap(),
    };
    let mut buf = [0u8; LEGACY_ADVERTISING_BYTES];
    let n = adv.encode(&mut buf);
    let _ = core::hint::black_box(&mut buf);
    let decoded = n
        .ok()
        .and_then(|n| Advertisement::decode(&buf[..n], adv.uuid));
    check(
        n == Ok(31) && decoded == Some(adv),
        1,
    );

    // 2: 过滤别的服务 UUID / 版本错误
    let other = derive_uuid(b"other");
    check(Advertisement::decode(&buf, other).is_none(), 2);
    let mut bad_ver = buf;
    // FLAGS_AD=3 字节，之后是 [len][type][uuid16][version]
    bad_ver[3 + 1 + 1 + 16] = 1;
    check(Advertisement::decode(&bad_ver, adv.uuid).is_none(), 3);

    // 3: HELLO 校验
    let hello = hello_of("chat");
    check(
        validate_hello(adv.uuid, &hello) == Ok(()) && validate_hello(other, &hello).is_err(),
        4,
    );

    // 4: Peer 编解码
    let peer = Peer {
        address: [0x0a, 0x0b, 0x0c, 0x0d, 0x0e, 0x0f],
        address_type: 2,
    };
    let enc = peer.encode();
    check(
        Peer::decode(core::str::from_utf8(&enc).unwrap()) == Ok(peer),
        5,
    );

    // 5: 会话名长度边界
    check(
        { let n64 = [b'x'; 64]; let n65 = [b'x'; 65]; ServiceId::new("").is_err() && unsafe { ServiceId::new(core::str::from_utf8_unchecked(&n64)).is_ok() && ServiceId::new(core::str::from_utf8_unchecked(&n65)).is_err() } },
        6,
    );

    // 6: 完整建链 + 发送 + 接收
    let mut engine: Engine<16> = Engine::new();
    let (sid, link, _) = ready_link(&mut engine, 1000);
    let send = engine.send(link, b"hi");
    check(send.is_ok(), 7);
    let tx = engine.next_transmission();
    let ok_tx = matches!(tx, Some(Transmission { send: Some(_), .. }))
        && engine.transmission_submitted(link, tx.map(|t| t.send).unwrap_or(None)).is_ok();
    check(ok_tx, 8);
    let inbound = hello_of("chat");
    let _ = inbound;
    check(engine.receive(link, b"peer-data").is_ok(), 9);
    let got = engine.take_received(link);
    check(
        matches!(got, Ok(Some(msg)) if msg.as_bytes() == b"peer-data"),
        10,
    );

    // 7: TX 队列 4 条上限
    let mut engine: Engine<16> = Engine::new();
    let (_, link, _) = ready_link(&mut engine, 0);
    let mut all_ok = true;
    for _ in 0..QUEUE_DEPTH {
        all_ok &= engine.send(link, b"m").is_ok();
    }
    check(all_ok && engine.send(link, b"m") == Err(Error::Busy), 11);

    // 8: RX 溢出关闭链路
    let mut engine: Engine<16> = Engine::new();
    let (_, link, _) = ready_link(&mut engine, 0);
    let mut overflow = false;
    for _ in 0..=QUEUE_DEPTH {
        if engine.receive(link, b"z") == Err(Error::ReceiveOverflow) {
            overflow = true;
            break;
        }
    }
    check(
        overflow
            && engine.link(link).map(|l| l.state) == Ok(LinkState::Closed),
        12,
    );

    // 9: 连接超时
    let mut engine: Engine<16> = Engine::new();
    let sid = engine.create_session(1, "chat").unwrap();
    engine.begin_scan(sid, false).unwrap();
    engine.scan_started(sid, Ok(())).unwrap();
    let uuid = ServiceId::new("chat").unwrap().uuid();
    let adv = Advertisement {
        uuid,
        spsm: 0x90,
        data: AdvertisingData::EMPTY,
    };
    let mut buf = [0u8; LEGACY_ADVERTISING_BYTES];
    let n = adv.encode(&mut buf).unwrap();
    let peer = Peer {
        address: [9, 8, 7, 6, 5, 4],
        address_type: 0,
    };
    engine.advertisement(sid, peer, -60, &buf[..n]).unwrap();
    let (link, _) = engine.connect(sid, peer, 10).unwrap();
    engine.tick(CONNECT_TIMEOUT_MS + 10);
    let disconnect = engine.next_disconnect().is_some();
    check(
        disconnect && engine.take_event().is_some(),
        13,
    );

    // 10: 请求参数校验
    let valid = [
        JsArg::Int(OP_SEND as i32),
        JsArg::Int(7),
        JsArg::Int(1),
        JsArg::Binary(&[1, 2, 3]),
        JsArg::Undefined,
        JsArg::Bool(true),
    ];
    let call = decode_request_args(6, core::hint::black_box(&valid)).ok();
    check(
        call.is_some_and(|c| c.operation == OP_SEND && c.handle == 7 && c.flag && c.data == [1, 2, 3]),
        14,
    );
    let mut bad_op = valid;
    bad_op[0] = JsArg::Int(9);
    let mut zero_tok = valid;
    zero_tok[2] = JsArg::Int(0);
    let mut big_data = [0u8; 513];
    let mut big_args = valid;
    big_args[3] = JsArg::Binary(&big_data);
    let mut bad_flag = valid;
    bad_flag[5] = JsArg::Int(1);
    check(
        decode_request_args(6, &bad_op) == Err(-ERROR_INVALID_ARGUMENT)
            && decode_request_args(6, &zero_tok) == Err(-ERROR_INVALID_ARGUMENT)
            && decode_request_args(6, &big_args) == Err(-ERROR_INVALID_ARGUMENT)
            && decode_request_args(6, &bad_flag) == Err(-ERROR_INVALID_ARGUMENT),
        15,
    );

    // 11: 能力对象 / 事件对象字段布局
    let caps = Capabilities {
        supported: false,
        max_links: 16,
        max_service_id_bytes: 64,
        max_advertising_data_bytes: 8,
    };
    let mut spy = Spy::new();
    write_capabilities(&caps, &mut spy);
    let expect_caps = b"supported\0maxLinks\0maxServiceIdBytes\0maxAdvertisingDataBytes\0";
    check(
        &spy.names[..spy.len] == &expect_caps[..]
            && spy.bools == 1
            && spy.ints == 3
            && spy.strings == 0
            && spy.binaries == 0,
        16,
    );
    let mut spy = Spy::new();
    let ev = super::api::Event::EMPTY;
    write_event(&ev, &mut spy);
    let expect_ev = b"kind\0token\0session\0link\0maxMessageBytes\0rssi\0error\0backendError\0peerId\0data\0";
    check(
        &spy.names[..spy.len] == &expect_ev[..]
            && spy.ints == 8
            && spy.strings == 1
            && spy.binaries == 1,
        17,
    );

    // 12: 会话关闭清理
    let mut engine: Engine<16> = Engine::new();
    let (sid, _, _) = ready_link(&mut engine, 0);
    engine.begin_advertising(sid).unwrap();
    engine.advertising_started(sid, Ok(())).unwrap();
    let cleanup = engine.close_session(sid);
    check(
        cleanup.is_some_and(|c| c.advertising == ResourceState::Active),
        18,
    );

    let _ = passed;
    (passed, failed)
}

/// C ABI 包装，保证链接后有一个明确的入口符号；返回值高 32 位=通过数，低 32 位=失败掩码。
#[no_mangle]
#[inline(never)]
pub extern "C" fn astrolink_selftest_run() -> u64 {
    let (passed, failed) = run();
    ((passed as u64) << 32) | failed as u64
}
