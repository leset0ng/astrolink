#!/usr/bin/env python3
"""AstroLink 表盘（LuaDevTemplate 版 main.lua）离线自测。
按 Vela_Application_Documentation 的 lvgl API 做 mock：
  lvgl.HOR_RES / VER_RES 为常量（文档）；另跑一遍函数形式（模板示例兼容）。
验证：进入不自动注入 / 点击后写入 ko 并 insmod / 已加载不重复 insmod / 重启后再进入仍不自动、点击重新注入。
用法：python3 sim_face_dev.py <main.lua> <p65_astrolink.ko>
"""
import os
import shutil
import sys

from lupa.lua54 import LuaRuntime

LUA = sys.argv[1]
KO = sys.argv[2]
SIM = '/tmp/sim_astrolink_dev'

MOCK = r'''
local SIM = "/tmp/sim_astrolink_dev"
local REAL_OPEN = io.open
local REAL_EXEC = os.execute
timers = {}
clicks = {}
objects = {}

function __reset_timers() timers = {} end
function __live_timers()
  local c = 0
  for _, t in ipairs(timers) do if not t.deleted then c = c + 1 end end
  return c
end
function __tick(n)
  for k = 1, n do
    for _, t in ipairs(timers) do
      if not t.deleted and not t.paused and t.cb then t.cb(t) end
    end
  end
end
function __click_last()
  if #clicks == 0 then return false end
  clicks[#clicks]({})
  return true
end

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
      if file_has(SIM .. "/loaded", "astrolink_p65") then
        f:write("astrolink_p65 1 0x1000 101592\n")
      end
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
  if string.find(cmd, "mkdir", 1, true) then return true, "exit", 0 end
  return REAL_EXEC(cmd)
end

local lvgl = {}
lvgl.HOR_RES = __HOR__
lvgl.VER_RES = __VER__
lvgl.ALIGN = { CENTER = 9, TOP_MID = 2, BOTTOM_MID = 5, TOP_LEFT = 1, TOP_RIGHT = 3, BOTTOM_LEFT = 4, BOTTOM_RIGHT = 6, LEFT_MID = 7, RIGHT_MID = 8 }
lvgl.FLAG = { SCROLLABLE = 16, CLICKABLE = 2, EVENT_BUBBLE = 16384, HIDDEN = 1 }
lvgl.EVENT = { CLICKED = 7, PRESSED = 1 }
lvgl.Font = function(name, size, weight) return { name = name, size = size, weight = weight } end

local function mkobj(parent, spec)
  local o = { spec = spec or {}, text = "", children = {} }
  if parent and parent.children then parent.children[#parent.children + 1] = o end
  function o:set(t)
    if type(t) ~= "table" then return end
    for k, v in pairs(t) do
      self.spec[k] = v
      if k == "text" then self.text = v end
    end
  end
  function o:clear_flag(f) end
  function o:add_flag(f) end
  function o:add_state(s) end
  function o:clear_state(s) end
  function o:onevent(ev, cb) if ev == lvgl.EVENT.CLICKED then clicks[#clicks + 1] = cb end end
  function o:onClicked(cb) clicks[#clicks + 1] = cb end
  function o:delete() self.deleted = true end
  function o:get_text() return self.text end
  function o:align_to(x) end
  objects[#objects + 1] = o
  return o
end

function lvgl.Object(parent, spec) return mkobj(parent, spec) end
function lvgl.Label(parent, spec) return mkobj(parent, spec) end
function lvgl.Timer(opts)
  local t = { period = opts.period, repeat_count = opts.repeat_count, paused = true, deleted = false, cb = opts.cb }
  function t:resume() self.paused = false end
  function t:pause() self.paused = true end
  function t:delete() self.deleted = true end
  function t:ready() if self.cb then self.cb(self) end end
  timers[#timers + 1] = t
  return t
end
package.loaded['lvgl'] = lvgl
'''


def run_case(src, res_is_const):
    shutil.rmtree(SIM, ignore_errors=True)
    os.makedirs(SIM, exist_ok=True)
    mock = MOCK.replace('__HOR__', '432' if res_is_const else 'function() return 432 end')
    mock = mock.replace('__VER__', '514' if res_is_const else 'function() return 514 end')
    rt = LuaRuntime(unpack_returned_tuples=True)
    rt.compile(src)
    rt.execute(mock)
    rt.execute(src)

    # 1) 进入表盘：不自动写入/注入
    rt.execute('__tick(10)')
    assert not os.path.exists(SIM + '/astrolink.ko'), 'auto wrote ko'
    assert not os.path.exists(SIM + '/loaded'), 'auto insmod'
    cmds = open(SIM + '/cmds').read() if os.path.exists(SIM + '/cmds') else ''
    assert cmds == '', cmds
    # 没有时钟定时器，注入定时器尚未创建
    assert rt.eval('__live_timers()') == 0, rt.eval('__live_timers()')

    # 2) 点击注入
    assert rt.eval('__click_last()')
    for _ in range(80):
        rt.execute('__tick(1)')
        if os.path.exists(SIM + '/loaded'):
            break
    rt.execute('__tick(2)')
    assert os.path.exists(SIM + '/loaded'), 'not loaded after click'
    ko = open(SIM + '/astrolink.ko', 'rb').read()
    ref = open(KO, 'rb').read()
    assert ko == ref, (len(ko), len(ref))
    cmds = open(SIM + '/cmds').read()
    assert 'insmod /tmp/sim_astrolink_dev/astrolink.ko astrolink_p65' in cmds, cmds
    assert rt.eval('__live_timers()') == 0, ('inject timer not deleted', rt.eval('__live_timers()'))

    # 3) 已加载再点击：不重复 insmod
    open(SIM + '/cmds', 'wb').close()
    assert rt.eval('__click_last()')
    rt.execute('__tick(5)')
    assert open(SIM + '/cmds').read() == ''
    assert rt.eval('__live_timers()') == 0

    # 4) 重启（模块不在）后再进入：仍不自动；点击后重新注入
    os.remove(SIM + '/loaded')
    open(SIM + '/cmds', 'wb').close()
    rt.execute('__reset_timers()')
    rt.execute('clicks = {}')
    rt.execute(src)
    rt.execute('__tick(10)')
    assert not os.path.exists(SIM + '/loaded'), 'auto insmod after reboot'
    assert open(SIM + '/cmds').read() == ''
    assert rt.eval('__live_timers()') == 0
    assert rt.eval('__click_last()')
    for _ in range(80):
        rt.execute('__tick(1)')
        if os.path.exists(SIM + '/loaded'):
            break
    assert os.path.exists(SIM + '/loaded'), 'not loaded after manual re-inject'


def main():
    src = open(LUA, 'r', encoding='utf-8').read()
    run_case(src, True)
    print('HOR_RES const : OK')
    run_case(src, False)
    print('HOR_RES func  : OK')
    print('sim timing    : idle / click-inject / reclick / reboot-reinject OK')
    print('ALL DEV FACE SIM TESTS PASSED')


if __name__ == '__main__':
    main()
