//! Redmi Watch 6（p65）固件 3.100.043 的 Canopus/QuickJS/L2CAP 私有 ABI 表。
//!
//! 来源与证据：
//! - 官方 Canopus SDK 仓库分支 `ds-newdevice-supports`（`xhrxgr/Canopus`）内的公开
//!   p65 目标包 `targets/redmi-watch-6-3.100.043`（目标包 revision 3，214 条
//!   `private_abi.*` 符号记录）与生成绑定
//!   `sdk/rust/canopus-target-generated/src/generated_redmi_watch_6_3_100_043.rs`。
//! - astrolink `docs/p65-native-publication.md` / `docs/p65-native-extension.md`
//!   的实测修正：
//!   1. `qjs_define_property_value_str` 真实入口 `0x0C6D3210`（目标包 r3 的
//!      `0x0C6D3320` 是全局构造器安装器）；
//!   2. `bt_queue_external` 真实入口 `0x1C167D40`（r3 的 `0x1C1676C8` 是
//!      owner-local 插入，缺少跨任务唤醒）；
//!   3. `CURRENT_TASK` = `0x201738F8`（`docs/evidence/p65-loop-ownership.md`）。
//! - 本文件所有函数入口的 12 字节签名均从官方 OTA 整包解出的 `vela_ap.bin`
//!   （sha256 `a19b6014...e475858`，与目标包 `EVID-PORT-P65-001` 一致）读取，
//!   并经本地 capstone 反汇编核对（例如 `0x0C6DAAE0` 的 6 参数
//!   `(ctx,fn,name,length,cproto,magic)` 调用形态、`0x0C6BC588` 的
//!   `JS_IsFunction` 类/id 判定、`0x0CA32034` 的引用计数 `cmn.w r3,#0xc`）。
//!
//! 本表只做「地址与身份」；任何调用都必须先通过 [`verify`]（固件身份串 +
//! 入口字节 + 链表哨兵），不匹配就拒绝调用。目标包记录状态为
//! `STATIC_RECOVERED`/`PENDING`，不含真机审批；`SUPPORTED` 仍保持 false。

#![allow(dead_code)]

/// 目标固件 SHA-256（vela_ap.bin，11,793,540 字节）。
pub const FIRMWARE_SHA256: &str = "a19b601477569765103eaf468b937bd8026b4d68ffa5c896bde222a79e475858";
pub const FIRMWARE_SIZE: usize = 11_793_540;
pub const TARGET_ID: &str = "redmi-watch-6-3.100.043";

/// 身份串：版本号（XIP）与构建串（XIP）。
pub const IDENTITY_VERSION: (usize, &[u8]) = (0x0c3bf9fd, b"3.100.043");
pub const IDENTITY_BUILD: (usize, &[u8]) = (0x0cbff458, b"d516af0:nx_best1502p_ap");

/// 把偶数入口换成 Thumb 可调用地址（置 bit0）。
#[inline(always)]
pub const fn thumb(entry: usize) -> usize {
    entry | 1
}

// ---- 35 个原 canopus_target_generated 引用符号 ----------------------------
/// NuttX 当前 TCB 指针全局（EVID p65-loop-ownership：0x0C4C61C0/0x0C4C5980 读取）
/// 目标包：`(astrolink evidence p65-loop-ownership.md)`
pub const canopus_fw_nuttx_current_task: usize = 0x201738f8;
/// thunk -> 0xC6BC560，读取并清空 rt+0x80 异常槽
/// 目标包：`qjs_get_exception`
pub const CANOPUS_FW_QJS_GET_EXCEPTION_CALLABLE: usize = 0x0ca32a74;
/// JSValue 引用计数释放存根，减计数归零转 0xC6B9D54/0xC6B721C
/// 目标包：`qjs_free_value`
pub const CANOPUS_FW_QJS_FREE_VALUE_CALLABLE: usize = 0x0ca32034;
/// JS_NewCFunction2(ctx,fn,name,length,cproto,magic)
/// 目标包：`qjs_new_c_function2`
pub const CANOPUS_FW_QJS_NEW_C_FUNCTION2_CALLABLE: usize = 0x0c6daae0;
/// thunk -> 普通对象构造（ctx+48 原型，class 1）
/// 目标包：`qjs_new_object`
pub const CANOPUS_FW_QJS_NEW_OBJECT_CALLABLE: usize = 0x0ca326f0;
/// thunk -> UTF-8 解码 0xC6D12C8
/// 目标包：`qjs_new_string_len`
pub const CANOPUS_FW_QJS_NEW_STRING_LEN_CALLABLE: usize = 0x0ca32738;
/// JS_ToCStringLen2(ctx,len*,val,cesu8)
/// 目标包：`qjs_to_cstring_len2`
pub const CANOPUS_FW_QJS_TO_CSTRING_LEN2_CALLABLE: usize = 0x0c6d0d40;
/// JS_FreeCString(ctx,str)
/// 目标包：`qjs_free_cstring`
pub const CANOPUS_FW_QJS_FREE_CSTRING_CALLABLE: usize = 0x0c6b9c48;
/// JS_IsFunction(ctx,val)
/// 目标包：`qjs_is_function`
pub const CANOPUS_FW_QJS_IS_FUNCTION_CALLABLE: usize = 0x0c6bc588;
/// JS_Call(ctx,fn,this,argc,argv)
/// 目标包：`qjs_call`
pub const CANOPUS_FW_QJS_CALL_CALLABLE: usize = 0x0c704988;
/// 已修正：字符串名属性定义；0xC6D3320 是全局构造器安装器
/// 目标包：`qjs_define_property_value_str (pack r3 误记 0xc6d3320)`
pub const CANOPUS_FW_QJS_DEFINE_PROPERTY_VALUE_STR_CALLABLE: usize = 0x0c6d3210;
/// JS_NewArrayBufferCopy，payload 写 object+40
/// 目标包：`qjs_new_array_buffer_copy`
pub const CANOPUS_FW_QJS_NEW_ARRAY_BUFFER_COPY_CALLABLE: usize = 0x0c7170d8;
/// JS_GetArrayBuffer：payload=object+0x28，detached +4，len +0，data +8
/// 目标包：`qjs_get_array_buffer`
pub const CANOPUS_FW_QJS_GET_ARRAY_BUFFER_CALLABLE: usize = 0x0c71725c;
/// JS_GetTypedArrayBuffer（class 21..29）
/// 目标包：`qjs_get_typed_array_buffer`
pub const CANOPUS_FW_QJS_GET_TYPED_ARRAY_BUFFER_CALLABLE: usize = 0x0c7172c4;
/// 单例 framework 对象实例指针槽
/// 目标包：`ferry_framework_instance`
pub const canopus_fw_ferry_framework_instance: usize = 0x3c492c60;
/// framework vtable 示例表（stock）
/// 目标包：`ferry_framework_vtable`
pub const canopus_fw_ferry_framework_vtable: usize = 0x3c32e0d0;
/// application vtable 示例表（stock，含 2 前缀字 + 28 slot）
/// 目标包：`ferry_application_vtable`
pub const canopus_fw_ferry_application_vtable: usize = 0x3c3275e0;
/// L2CAP owner 指针槽（[owner] 再解引用入队，20 字节 work 记录）
/// 目标包：`bt_l2cap_owner`
pub const canopus_fw_bt_l2cap_owner: usize = 0x3c492798;
/// 按 PSM+transport 在 owner+16 注册表查找（type3 动态 LE PSM）
/// 目标包：`l2cap_find_le_psm`
pub const CANOPUS_FW_L2CAP_FIND_LE_PSM_CALLABLE: usize = 0x1c064d70;
/// 公共包装 0x0C15ADBC 对应 owner handler
/// 目标包：`l2cap_register_psm_handler`
pub const CANOPUS_FW_L2CAP_REGISTER_PSM_HANDLER_CALLABLE: usize = 0x1c065da0;
/// 公共包装 0x0C15AE00
/// 目标包：`l2cap_unregister_psm_handler`
pub const CANOPUS_FW_L2CAP_UNREGISTER_PSM_HANDLER_CALLABLE: usize = 0x1c0686d4;
/// 公共包装 0x0C15AE48；注意 0x1C06B134 是 disconnect，不可用
/// 目标包：`l2cap_connect_handler`
pub const CANOPUS_FW_L2CAP_CONNECT_HANDLER_CALLABLE: usize = 0x1c067018;
/// 公共包装 0x0C15AEA0
/// 目标包：`l2cap_accept_handler`
pub const CANOPUS_FW_L2CAP_ACCEPT_HANDLER_CALLABLE: usize = 0x1c067ed8;
/// 公共包装 0x0C15AF24；空 SDU 会被丢弃，需显式 FRAGMENT 0x81
/// 目标包：`l2cap_send_handler`
pub const CANOPUS_FW_L2CAP_SEND_HANDLER_CALLABLE: usize = 0x1c067408;
/// 公共包装 0x0C15AE74
/// 目标包：`l2cap_disconnect_channel`
pub const CANOPUS_FW_L2CAP_DISCONNECT_CHANNEL_CALLABLE: usize = 0x1c066204;
/// channel+4 SDU/片段队列与 channel+12 pending 队列的侵入式入队
/// 目标包：`l2cap_queue_push`
pub const CANOPUS_FW_L2CAP_QUEUE_PUSH_CALLABLE: usize = 0x1c166688;
/// 信用队列排空 0x1C067374
/// 目标包：`l2cap_credit_queue_flush`
pub const CANOPUS_FW_L2CAP_CREDIT_QUEUE_FLUSH_CALLABLE: usize = 0x1c067374;
/// stock reject: result=4/detail=0/type=3
/// 目标包：`l2cap_le_connection_response`
pub const CANOPUS_FW_L2CAP_LE_CONNECTION_RESPONSE_CALLABLE: usize = 0x1c067cfc;
/// 其他状态的 stock teardown；disconnect/reject 原因码 1033
/// 目标包：`l2cap_teardown_channel`
pub const CANOPUS_FW_L2CAP_TEARDOWN_CHANNEL_CALLABLE: usize = 0x1c0668bc;
/// 已修正：跨任务 Bluelet 入队并唤醒；0x1C1676C8 是 owner-local 插入无唤醒
/// 目标包：`bt_queue_external (pack r3 误记 0x1c1676c8)`
pub const CANOPUS_FW_BT_QUEUE_EXTERNAL_CALLABLE: usize = 0x1c167d40;
/// @aiot/core 原生扩展链表哨兵，初始自链接
/// 目标包：`legacy_extension_list`
pub const canopus_fw_legacy_extension_list: usize = 0x3c3cf238;
/// thunk -> 0xC6BC504（读 ctx->rt? 全局对象 JSValue）
/// 目标包：`qjs_get_global_object`
pub const CANOPUS_FW_QJS_GET_GLOBAL_OBJECT_CALLABLE: usize = 0x0ca32660;
/// JS_GetOpaque(ctx,val,class_id)
/// 目标包：`qjs_get_opaque`
pub const CANOPUS_FW_QJS_GET_OPAQUE_CALLABLE: usize = 0x0ca32a2c;
/// JS_AddModuleExport；原生导出挂接 0x0C71321C
/// 目标包：`qjs_add_module_export`
pub const CANOPUS_FW_QJS_ADD_MODULE_EXPORT_CALLABLE: usize = 0x0c71321c;
/// JS_SetModuleExport(模块导出值)；0x0C7132D8
/// 目标包：`qjs_set_module_export`
pub const CANOPUS_FW_QJS_SET_MODULE_EXPORT_CALLABLE: usize = 0x0c7132d8;

// ---- 平铺别名（astrolink `abi::*` 命名） ----------------------------------
pub const CURRENT_TASK: usize = canopus_fw_nuttx_current_task;
pub const D_FRAMEWORK: usize = canopus_fw_ferry_framework_instance;
pub const D_FRAMEWORK_VTABLE: usize = canopus_fw_ferry_framework_vtable;
pub const D_APPLICATION_VTABLE: usize = canopus_fw_ferry_application_vtable;
pub const D_L2CAP_OWNER: usize = canopus_fw_bt_l2cap_owner;
pub const LEGACY_EXTENSION_LIST: usize = canopus_fw_legacy_extension_list;

// ---- 入口 12 字节签名（来自 vela_ap.bin） ---------------------------------
/// (entry, symbol, 12-byte entry signature)。运行时逐字节比对，任一不符即拒绝。
pub const SIGNATURES: &[(usize, &str, [u8; 12])] = &[
    (0x0ca32a74, "qjs_get_exception", [0x80, 0xb5, 0x00, 0xaf, 0x89, 0xf4, 0x72, 0xfd, 0x80, 0xbd, 0x00, 0xbf]),
    (0x0ca32034, "qjs_free_value", [0x13, 0xf1, 0x0c, 0x0f, 0x07, 0xd9, 0x98, 0xb5, 0x14, 0x68, 0x00, 0xaf]),
    (0x0c6daae0, "qjs_new_c_function2", [0x2d, 0xe9, 0xf0, 0x4f, 0x2d, 0xed, 0x02, 0x8b, 0x0c, 0x24, 0x8d, 0xb0]),
    (0x0ca326f0, "qjs_new_object", [0x80, 0xb5, 0x00, 0xaf, 0xa6, 0xf4, 0x4c, 0xfb, 0x80, 0xbd, 0x00, 0xbf]),
    (0x0ca32738, "qjs_new_string_len", [0x80, 0xb5, 0x00, 0xaf, 0x9e, 0xf4, 0xc4, 0xfd, 0x80, 0xbd, 0x00, 0xbf]),
    (0x0c6d0d40, "qjs_to_cstring_len2", [0x2d, 0xe9, 0xf0, 0x4f, 0x87, 0xb0, 0x02, 0xaf, 0xc7, 0xe9, 0x02, 0x01]),
    (0x0c6b9c48, "qjs_free_cstring", [0x41, 0xb1, 0x51, 0xf8, 0x10, 0x3c, 0xa1, 0xf1, 0x10, 0x02, 0x01, 0x3b]),
    (0x0c6bc588, "qjs_is_function", [0x80, 0xb4, 0x01, 0x33, 0x00, 0xaf, 0x0a, 0xd1, 0xd3, 0x88, 0x0d, 0x2b]),
    (0x0c704988, "qjs_call", [0x90, 0xb5, 0x89, 0xb0, 0x08, 0xaf, 0x97, 0xed, 0x04, 0x7b, 0x02, 0x21]),
    (0x0c6d3210, "qjs_define_property_value_str", [0x2d, 0xe9, 0xf0, 0x4f, 0x2d, 0xed, 0x02, 0x8b, 0x8b, 0xb0, 0x0a, 0xaf]),
    (0x0c7170d8, "qjs_new_array_buffer_copy", [0x2d, 0xe9, 0xf0, 0x4f, 0x85, 0xb0, 0x03, 0x6b, 0x06, 0x46, 0xd3, 0xe9]),
    (0x0c71725c, "qjs_get_array_buffer", [0xb0, 0xb5, 0x01, 0x33, 0x90, 0xb0, 0x05, 0x46, 0x0c, 0x46, 0x00, 0xaf]),
    (0x0c7172c4, "qjs_get_typed_array_buffer", [0xf8, 0xb5, 0x01, 0x33, 0x00, 0xaf, 0x84, 0x46, 0xd7, 0xe9, 0x06, 0x54]),
    (0x1c064d70, "l2cap_find_le_psm", [0x80, 0xb4, 0x47, 0x4b, 0x00, 0xaf, 0x1b, 0x68, 0x1b, 0x68, 0x1b, 0x69]),
    (0x1c065da0, "l2cap_register_psm_handler", [0xb0, 0xb5, 0x14, 0x46, 0x2a, 0x4d, 0x11, 0x46, 0x2b, 0x68, 0x00, 0xaf]),
    (0x1c0686d4, "l2cap_unregister_psm_handler", [0x2d, 0xe9, 0xf0, 0x43, 0x85, 0xb0, 0x43, 0x4d, 0x16, 0x46, 0x2b, 0x68]),
    (0x1c067018, "l2cap_connect_handler", [0x2d, 0xe9, 0xf0, 0x47, 0x82, 0xb0, 0x16, 0x7a, 0x14, 0x46, 0x16, 0xf0]),
    (0x1c067ed8, "l2cap_accept_handler", [0xf0, 0xb5, 0x85, 0xb0, 0x19, 0x4b, 0x15, 0x46, 0x1b, 0x68, 0x11, 0x88]),
    (0x1c067408, "l2cap_send_handler", [0x2d, 0xe9, 0xf0, 0x4f, 0x2d, 0xed, 0x02, 0x8b, 0x89, 0xb0, 0xd2, 0xf8]),
    (0x1c066204, "l2cap_disconnect_channel", [0x2d, 0xe9, 0xf8, 0x43, 0x04, 0x46, 0xd4, 0xf8, 0x00, 0x80, 0x00, 0xaf]),
    (0x1c166688, "l2cap_queue_push", [0x5f, 0xf8, 0x00, 0xf0, 0xf9, 0xf0, 0x98, 0x0c, 0x5f, 0xf8, 0x00, 0xf0]),
    (0x1c067374, "l2cap_credit_queue_flush", [0xc3, 0x89, 0x00, 0x2b, 0x3d, 0xd0, 0x2d, 0xe9, 0xf0, 0x41, 0x06, 0x46]),
    (0x1c067cfc, "l2cap_le_connection_response", [0x2d, 0xe9, 0xf0, 0x4f, 0x85, 0xb0, 0x99, 0x46, 0x90, 0xf8, 0x2b, 0x30]),
    (0x1c0668bc, "l2cap_teardown_channel", [0x2d, 0xe9, 0xf0, 0x47, 0x05, 0x46, 0xdf, 0xf8, 0x50, 0xa1, 0x00, 0xaf]),
    (0x1c167d40, "bt_queue_external", [0x5f, 0xf8, 0x00, 0xf0, 0xd1, 0xfd, 0x98, 0x0c, 0x5f, 0xf8, 0x00, 0xf0]),
    (0x0ca32660, "qjs_get_global_object", [0x80, 0xb5, 0x00, 0xaf, 0x89, 0xf4, 0x4e, 0xff, 0x80, 0xbd, 0x00, 0xbf]),
    (0x0ca32a2c, "qjs_get_opaque", [0x80, 0xb5, 0x82, 0xb0, 0x02, 0xaf, 0xb9, 0x68, 0x00, 0x91, 0x9a, 0xf4]),
    (0x0c71321c, "qjs_add_module_export", [0x2d, 0xe9, 0xf0, 0x43, 0x83, 0xb0, 0x06, 0x46, 0x26, 0x4b, 0x10, 0x46]),
    (0x0c7132d8, "qjs_set_module_export", [0x2d, 0xe9, 0xf0, 0x47, 0x44, 0x4b, 0x00, 0xaf, 0x04, 0x46, 0xd7, 0xe9]),
];

/// 符号条目数（应为 35：34 个函数/表项 + 1 个 CURRENT_TASK 全局）。
pub const SYMBOL_COUNT: usize = 35;

/// 只读校验失败阶段码（0=通过），供真机诊断：
///   1 身份版本串不符 / 2 构建串不符 / 3 扩展链表哨兵指针异常
///   0x100 + i = 第 i 个入口 12 字节签名不符
///
/// v88 修复：`legacy_extension_list` 是**运行时可变**的双向链表哨兵。
/// 旧版要求它恒为自链接（`*sentinel == sentinel`），但系统里只要有任意
/// @aiot/core 原生扩展插入（本模块激活时 append_extension、切换表盘后
/// 重启/表盘与系统组件重新注册扩展都会插节点），哨兵就被改写指向节点，
/// 旧校验随即误报「固件 ABI 不匹配」（装完切表盘重启、gate 持久化为开
/// 但 alink-full 开机不自动激活时，状态行正好落在 abi_verified 分支）。
/// 现在只做不解引用的指针合法性判断：0 / 哨兵自身 / 可写 RAM 对齐地址。
/// 固件身份由两条 XIP 只读身份串 + 31 个 XIP 只读入口签名锁定（均为
/// 不可变数据），链表检查仅作辅助。
///
/// 仅在有固件映射的设备上编译为真操作；宿主构建始终返回 1（校验失败）。
///
/// # Safety
/// 必须在固件地址可读（内核模块/固件进程）环境调用。
#[cfg(target_arch = "arm")]
pub unsafe fn verify_detail() -> i32 {
    unsafe fn bytes_eq(addr: usize, want: &[u8]) -> bool {
        let mut i = 0;
        while i < want.len() {
            if unsafe { ::core::ptr::read_volatile((addr + i) as *const u8) } != want[i] {
                return false;
            }
            i += 1;
        }
        true
    }
    let (ver_addr, ver) = IDENTITY_VERSION;
    let (build_addr, build) = IDENTITY_BUILD;
    if !unsafe { bytes_eq(ver_addr, ver) } {
        return 1;
    }
    if !unsafe { bytes_eq(build_addr, build) } {
        return 2;
    }
    let head = unsafe { ::core::ptr::read_volatile(LEGACY_EXTENSION_LIST as *const usize) };
    let prev = unsafe { ::core::ptr::read_volatile((LEGACY_EXTENSION_LIST + 8) as *const usize) };
    let link_ok = |v: usize| -> bool {
        v == 0 || v == LEGACY_EXTENSION_LIST || ((0x2000_0000..0x4000_0000).contains(&v) && v & 3 == 0)
    };
    if !link_ok(head) || !link_ok(prev) {
        return 3;
    }
    let mut i = 0usize;
    while i < SIGNATURES.len() {
        let (entry, _name, sig) = SIGNATURES[i];
        if !unsafe { bytes_eq(entry, &sig) } {
            return 0x100 + i as i32;
        }
        i += 1;
    }
    0
}

#[cfg(target_arch = "arm")]
pub unsafe fn verify() -> bool {
    unsafe { verify_detail() == 0 }
}

#[cfg(not(target_arch = "arm"))]
pub unsafe fn verify_detail() -> i32 {
    1
}

#[cfg(not(target_arch = "arm"))]
pub unsafe fn verify() -> bool {
    false
}

/// 纯数据全局（非函数入口）的条数：CURRENT_TASK 与 5 个指针/表槽。
pub const GLOBAL_COUNT: usize = 6;

/// 宿主侧自检：签名表内部一致性（条数、唯一性、无零项）。
pub fn table_is_well_formed() -> bool {
    if SIGNATURES.len() + GLOBAL_COUNT != SYMBOL_COUNT {
        return false;
    }
    let mut i = 0;
    while i < SIGNATURES.len() {
        let (entry, name, sig) = SIGNATURES[i];
        if entry == 0 || name.is_empty() || sig.iter().all(|b| *b == 0) {
            return false;
        }
        let mut j = i + 1;
        while j < SIGNATURES.len() {
            if SIGNATURES[j].0 == entry {
                return false;
            }
            j += 1;
        }
        i += 1;
    }
    true
}

