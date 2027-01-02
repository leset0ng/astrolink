#!/usr/bin/env python3
"""AstroLink 表盘 Lua 离线自测：语法检查 + mock lvgl/insmod 走完整注入状态机。"""
import hashlib
import os
import shutil
import sys
from lupa.lua54 import LuaRuntime

LUA = sys.argv[1]
KO = sys.argv[2]
SIM = '/tmp/sim_astrolink'

MOCK = r'''
local SIM = "/tmp/sim_astrolink"
local REAL_OPEN = io.open
local REAL_EXEC = os.execute
local timers = {}

function io.open(p, m)
  if type(p) == "string" then p = p:gsub("^/data/astrolink", SIM) end
  return REAL_OPEN(p, m)
end

local function file_has(path, pat)
  local f = REAL_OPEN(path, "rb")
  if not f then return false end
  local s = f:read("*a"); f:close()
  return s and string.find(s, pat, 1, true) ~= nil
end

function os.execute(cmd)
  cmd = cmd:gsub("/data/astrolink", SIM)
  if string.find(cmd, "lsmod", 1, true) then
    local dst = string.match(cmd, ">%s*(%S+)")
    local f = REAL_OPEN(dst, "wb")
    if f then
      if file_has(SIM .. "/loaded", "astrolink_p65") then f:write("astrolink_p65 1 0x1000 101684\n") end
      f:close()
    end
    return true, "exit", 0
  end
  if string.find(cmd, "insmod", 1, true) then
    local f = REAL_OPEN(SIM .. "/cmds", "ab")
    if f then f:write(cmd .. "\n"); f:close() end
    if file_has(SIM .. "/astrolink.ko", "ELF") then
      local g = REAL_OPEN(SIM .. "/loaded", "wb")
      if g then g:write("astrolink_p65\n"); g:close() end
    end
    return true, "exit", 0
  end
  if string.find(cmd, "mkdir", 1, true) then
    return true, "exit", 0
  end
  return REAL_EXEC(cmd)
end

local lvgl = {}
lvgl.HOR_RES = function() return 432 end
lvgl.VER_RES = function() return 514 end
lvgl.OPA = function(v) return v end
lvgl.ALIGN = { CENTER = 1 }
lvgl.FLAG = { SCROLLABLE = 1, CLICKABLE = 2, EVENT_BUBBLE = 3 }
lvgl.Font = function(name, size) return { name = name, size = size } end
local function mkobj(parent, spec)
  local o = { _spec = spec or {}, _text = "", _flags = {} }
  function o:set(t) if t and t.text then self._text = t.text end; if t then for k,v in pairs(t) do self._spec[k]=v end end end
  function o:clear_flag(f) end
  function o:add_flag(f) end
  function o:onClicked(cb) self._cb = cb; __clicks = __clicks or {}; __clicks[#__clicks + 1] = cb end
  function o:delete() self._deleted = true end
  return o
end
function lvgl.Object(parent, spec) return mkobj(parent, spec) end
function lvgl.Label(parent, spec) local o = mkobj(parent, spec); o._text = spec and spec.text or ""; return o end
function lvgl.Timer(spec)
  local t = { spec = spec, period = spec.period, cb = spec.cb, paused = true, deleted = false }
  function t:resume() self.paused = false end
  function t:ready() end
  function t:delete() self.deleted = true end
  timers[#timers + 1] = t
  return t
end
package.loaded['lvgl'] = lvgl
function __tick(n)
  for k = 1, n do
    for _, t in ipairs(timers) do
      if not t.deleted and not t.paused and t.cb then t.cb() end
    end
  end
end
function __click_last()
  if __clicks and #__clicks > 0 then __clicks[#__clicks](); return true end
  return false
end
function __live_timers()
  local c = 0
  for _, t in ipairs(timers) do if not t.deleted then c = c + 1 end end
  return c
end
'''

def main():
    shutil.rmtree(SIM, ignore_errors=True)
    os.makedirs(SIM, exist_ok=True)
    src = open(LUA, 'r', encoding='utf-8').read()
    rt = LuaRuntime(unpack_returned_tuples=True)
    # syntax check
    rt.compile(src)
    print('syntax  : OK')
    rt.execute(MOCK)
    rt.execute(src)
    # 进入表盘：不应自动写入/注入（只建树 + 显示状态）
    rt.execute('__tick(10)')
    assert not os.path.exists(SIM + '/astrolink.ko'), 'auto wrote ko'
    assert not os.path.exists(SIM + '/loaded'), 'auto insmod'
    c0 = open(SIM + '/cmds').read() if os.path.exists(SIM + '/cmds') else ''
    assert c0 == '', c0
    assert rt.eval('__live_timers()') == 0
    print('idle    : no auto inject on enter OK, timers = 0')

    # 手动点按钮 -> 注入
    assert rt.eval('__click_last()')
    for i in range(80):
        rt.execute('__tick(1)')
        if os.path.exists(SIM + '/loaded'):
            break
    rt.execute('__tick(2)')
    loaded = os.path.exists(SIM + '/loaded')
    print('loaded  :', loaded)
    ko_written = open(SIM + '/astrolink.ko', 'rb').read() if os.path.exists(SIM + '/astrolink.ko') else b''
    ref = open(KO, 'rb').read()
    print('ko bytes :', len(ko_written), 'vs', len(ref), 'IDENTICAL' if ko_written == ref else 'MISMATCH')
    cmds = open(SIM + '/cmds').read() if os.path.exists(SIM + '/cmds') else ''
    print('cmds    :', cmds.strip().replace('\n', ' | '))
    print('live    :', rt.eval('__live_timers()'))
    assert loaded and ko_written == ref
    assert 'insmod /tmp/sim_astrolink/astrolink.ko astrolink_p65' in cmds
    assert rt.eval('__live_timers()') == 0

    # 已加载后再点按钮：只复查显示「接口已注入」，不再 insmod
    open(SIM + '/cmds', 'wb').close()
    assert rt.eval('__click_last()')
    rt.execute('__tick(5)')
    cmds2 = open(SIM + '/cmds').read()
    assert cmds2 == '', cmds2
    print('reclick : skip insmod OK, timers =', rt.eval('__live_timers()'))

    # 重启后（模块未加载）再进入：仍不自动注入；点按钮重新注入
    os.remove(SIM + '/loaded')
    open(SIM + '/cmds', 'wb').close()
    rt.execute(src)
    rt.execute('__tick(10)')
    assert not os.path.exists(SIM + '/loaded'), 'auto insmod after reboot'
    c3 = open(SIM + '/cmds').read()
    assert c3 == '', c3
    print('reboot  : no auto inject OK, timers =', rt.eval('__live_timers()'))
    assert rt.eval('__click_last()')
    for i in range(80):
        rt.execute('__tick(1)')
        if os.path.exists(SIM + '/loaded'):
            break
    cmds4 = open(SIM + '/cmds').read()
    assert os.path.exists(SIM + '/loaded') and 'insmod /tmp/sim_astrolink/astrolink.ko astrolink_p65' in cmds4, cmds4
    print('manual  : button -> insmod OK, timers =', rt.eval('__live_timers()'))
    print('ALL FACE SIM TESTS PASSED')

if __name__ == '__main__':
    main()
