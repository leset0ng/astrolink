# AstroLink 独立可编译移植源码（Redmi Watch 6 / p65 3.100.043）

本源码包是从 Chaos 移植工程中单独剥离出的 `canopus.astrolink` 接口注入实现：一个**可独立交叉编译的 Rust `staticlib` 工程**（`p65_astrolink`），编译产物 `p65_astrolink.ko` 不依赖 Chaos 任何应用代码，也不安装原生应用、不建 LVGL 页面、不注册桌面图标；只需由表盘写入 `/data/astrolink/astrolink.ko` 并 `insmod /data/astrolink/astrolink.ko astrolink_p65`，即可把 QuickJS 扩展挂进固件，供快应用 `require('@app-module/canopus.astrolink')` 使用。

源码与 Chaos `src/astrolink/` 逐字节一致，另配最小入口 `src/lib.rs` 与独立链接/打包链；不依赖 Chaos 仓库即可完成构建、审计与移植。

## 1. 源码清单

### 1.1 原生模块（独立编译核心）

| 路径 | 作用 |
|---|---|
| `Cargo.toml` / `Cargo.lock` | `p65_astrolink` crate；features `alink-full` / `alink-arm`（`alink-arm = ["alink-full"]`），release `panic=abort, opt-level=z, lto, codegen-units=1` |
| `src/lib.rs` | 最小入口：`module_main` → `lv_timer_create(alink_tick, 200ms)`；首拍及每 25 拍（5 s）重试 `runtime::activate()`，每拍 `astrolink::tick(n*200)` |
| `src/astrolink/mod.rs` | 模块总装配：`boot/tick/set_enabled/is_active/abi_verified/detail`；`alink-full` 下用 `black_box(false)` 保留 `activate()` 可达性以防 `gc-sections` 裁掉 BLE/宿主代码 |
| `src/astrolink/protocol.rs` / `core.rs` | 线上协议格式、Session/Link 无堆状态机 |
| `src/astrolink/runtime.rs` | 串行化协调层：请求/事件队列、超时、泵与激活流程 |
| `src/astrolink/backend.rs` / `bluelet.rs` | BLE 传输适配与固件 BLE 事件汇 |
| `src/astrolink/p65_abi.rs` / `fw_abi.rs` | p65 3.100.043 固件身份串、35 个符号入口与 29 处 12B 签名；`SUPPORTED=true` |
| `src/astrolink/canopus_shim.rs` / `loop_dispatch.rs` | QuickJS 宿主安装与循环归属分派 |
| `src/astrolink/qjs.rs` / `qjs/{js,feature,legacy}.rs` | QuickJS 宿主与 `canopus.astrolink` 扩展链 |
| `src/astrolink/api.rs` / `js_api.rs` | 四个原语与通知、事件字段接口复刻 |
| `src/astrolink/gate.rs` / `selftest.rs` | 实验开关持久化与模块内纯逻辑自检 |
| `build.sh` | 独立构建链：`cargo +nightly build` → `rust-lld -r --gc-sections -u module_main` → `fix_ko_layout.py` → `ko_entry_patch.py` |
| `scripts/merge_sections.ld` / `fix_ko_layout.py` / `ko_entry_patch.py` | 段合并、ELF 布局修正、写入 `e_entry = module_main` |

### 1.2 表盘注入脚本与容器构建

| 路径 | 作用 |
|---|---|
| `lua/astrolink_face.lua.in` | 全新自写 Lua 表盘（v1 容器）：进入只 `lsmod` 显示状态，点「注入接口」才分块写 ko + `insmod` |
| `scripts/build_face.py` | 由 RW6 容器模板生成 `astrolink-face-rw6.bin` 与 `astrolink_face_rw6.lua`（2 条文件记录） |
| `assets/astrolink_rw6_header.bin` | RW6 0x0903 资源包头模板（名称 `AstroLink`、pkgName `979820266946`） |
| `scripts/build_face_rw6.py` | 用上述头模板把 LuaDevTemplate 版 `main.lua` 装进 0x0903 资源包 |
| `lua/astrolink_face_template_dev.lua.in` / `face-luadev/` | LuaDevTemplate 工程脚本与工程副本（`.fprj` + `app/lua/main.lua` + 预览图） |
| `scripts/rebuild_face_dev.sh` / `tools/facecomp-linux/` | 把 ko 的 base64 注入模板并重新打包 `.face`（跨平台编译器移植版） |

### 1.3 验证脚本

| 路径 | 作用 |
|---|---|
| `verify/test_astrolink_host.sh` | 宿主回归：selftest 19/0、Primitive 契约、p65_abi 表（3 项） |
| `verify/run.sh` / `verify/verify_dist.py` / `verify/sim_face.py` | v1 表盘产物审计 + Lua 离线模拟 |
| `verify/run_dev.sh` / `verify/verify_face_dev.py` / `verify/sim_face_dev.py` | LuaDevTemplate `.face` 审计 + Lua 模拟 |
| `verify/verify_face_rw6.py` | 0x0903 资源包审计 |

## 2. 编译与移植

需要 Rust nightly（含 `rust-src`）、`ld.lld` / `rust-lld`、Python 3；交叉目标 `thumbv8m.main-none-eabi`。

```bash
cd astrolink-standalone-src
bash build.sh alink-arm                 # 产出 p65_astrolink.ko
bash verify/test_astrolink_host.sh      # 宿主回归

# 生成全新表盘（v1 容器，需 RW6 0x0903 安装器作为模板）
python3 scripts/build_face.py <RW6-installer.bin> p65_astrolink.ko \
        dist/astrolink-face-rw6.bin dist/astrolink_face_rw6.lua 979820266946
bash verify/run.sh

# 或生成 LuaDevTemplate .face
bash scripts/rebuild_face_dev.sh 1920266946
bash verify/run_dev.sh
```

安全档说明：不带 `alink-arm` 时 `fw_abi::SUPPORTED=false`，安全闸会停住，不写固件 RAM；带 `alink-arm` 时入口 `activate()` 先做只读 ABI 校验（固件身份串 + 29 个入口 12B 签名），不匹配在 0x4c81 拒绝写入。

## 3. 激活与运行语义

1. 表盘进入时仅 `lsmod` 探测 `astrolink_p65`，不自动写文件、不 `insmod`。
2. 点击注入按钮：`STEP_CHECK → STEP_WRITE（16 KB 字符/拍增量 base64）→ STEP_HOLD → STEP_INSMOD`，之后 `lsmod` 复核。
3. 模块载入后第一拍 `runtime::activate()`：只读 ABI 校验 → 挂 BLE 事件汇 → 挂 QJS 宿主（一次性熔断 `FIRMWARE_PATCHED`）→ `api::set_notify`；失败每 5 s 重试。
4. 每 200 ms 拍推进 `runtime::tick` / `canopus_shim::drain_ui_tasks`；`insmod` 不持久，重启后需再次注入。

## 4. 验证记录

- `bash build.sh alink-arm`：交叉编译通过，产出 `p65_astrolink.ko`（101,592 B，`e_entry=0x69E5`），段 `.text 0x72D2 / .rodata 0x0850 / .data 0x73A0 / .bss 0x01F0`。
- 静态审计：ko 内 `qnes` / `extblur` / `chaos` / `data/chaos` 均为 0 次，UND 仅 0 号空项。
- `bash verify/test_astrolink_host.sh`：3 passed（selftest 19/0 + Primitive 契约 + p65_abi 表）。
- 表盘审计与 Lua 离线模拟：`verify_dist.py` 20 项 OK、`sim_face.py` 覆盖 idle / click / reclick / reboot 全状态机。

## 5. 未验证项与风险

| 项 | 状态 | 说明 |
|---|---|---|
| 真机注入与快应用调用 | **未验证** | 仅交叉编译 + ELF/容器审计 + Lua 5.4 模拟 + 宿主测试 |
| 表盘安装与名称显示 | 未验证 | 头部字段、pkgName `979820266946` 未上机安装 |
| 中文字形 | 未验证 | Depends on device font availability |

完整校验和见 `SHA256SUMS.txt`。
