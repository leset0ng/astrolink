# AstroLink 表盘工程（基于 LuaDevTemplate）

本目录是 https://github.com/FangAiden/LuaDevTemplate 的工程副本，表盘内容替换为 AstroLink 接口注入表盘；
LVGL/Lua API 按 https://github.com/FangAiden/Vela_Application_Documentation 的 `docs-lua` 编写。

- `watchface/fprj/app/lua/main.lua`：表盘脚本（内嵌 `p65_astrolink.ko` base64；进入只显示状态，点击 INJECT INTERFACE 才注入）
- `watchface/fprj/images/preview.png`：432×514 预览图
- `watchface/fprj/AstroLink.fprj`：DeviceType=465（RedmiWatch5 432×514）、Widget Shape=34 `app_lua%2Fmain.lua`
- `watchface.config.json`：projectName=AstroLink，watchfaceId=1920266946
- `bin/AstroLink.face`：已构建的 .face（187,712 B）

## 重新构建

- Windows：直接运行模板自带任务「构建表盘二进制」（`scripts/build_face.ps1`）。
- Linux/无 Windows 环境：`bash ../scripts/rebuild_face_dev.sh`（使用 `../tools/facecomp-linux`，为模板 `Compiler.exe` 的跨平台移植版：
  纯托管 PNG 解码替代原 Magick.NET；输出格式与原 DefaultPacker 一致，预览 RLE 解码逐像素回验通过）。
