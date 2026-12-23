// SnS Slinger Burst First (SnsBurstFirst)
//
// While the main player has Sword & Shield drawn, the slinger starts in Slinger Burst mode instead of normal fire.
//
// How it works: the game keeps the slinger mode of the Sword & Shield in one byte of the weapon object
// (Weapon + 0x20F0 on build 421810: 0 = normal fire, 1 = Slinger Burst), and whether the weapon is drawn in one byte
// of the player object (Player + 0x76A8: 1 = drawn). Sheathing puts the mode back to normal fire.
// Each time the drawn byte changes from "not drawn" to "drawn", this plugin reads the mode byte once; if it is the
// normal value it writes the burst value, exactly once. It does not write again during that draw, so when the player
// switches back to normal fire by hand, that choice is kept until the weapon is sheathed and drawn again.
// A manual switch (Sword & Shield actions 3:136 / 3:135) is also remembered until a real sheathe (action 3:6, 3:9 or
// 3:10, or the drawn byte staying off for at least half a second), so a brief flicker of the drawn byte cannot cause a
// second write.
//
// Safety: every read and write of game memory goes through ReadProcessMemory / WriteProcessMemory on the own process,
// which return false instead of crashing when an address is wrong. Nothing is written when the mode byte holds any
// value other than the normal value, and nothing at all is read or written unless the game exe is build 421810
// (PE timestamp 0x66D13CB6). After repeated write failures the plugin stops writing until the game is restarted.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Actions;
using SharpPluginLoader.Core.Configuration;
using SharpPluginLoader.Core.Entities;
using SharpPluginLoader.Core.IO;

namespace SnsBurstFirst
{
    public class Config : IConfig
    {
        public string Name { get; set; } = "SnsBurstFirst";
        // SharpPluginLoader's config-format field (not the mod version).
        public string Version { get; set; } = "1";
        // On/off. The toggle key changes it and saves it.
        public bool Enabled { get; set; } = true;
        // Key that turns the plugin on/off (a SharpPluginLoader Key name such as F6). Empty or "None" = no key (the default since
        // 1.0.2: switch it with Enabled or with the optional menu mod, which writes _config.Enabled).
        public string ToggleKey { get; set; } = "";
        // Show "SnS Burst First: ON/OFF" on screen when the toggle key is pressed.
        public bool ShowToggleMessage { get; set; } = true;
        // Write what the plugin does to the SharpPluginLoader log. No log file of its own is created.
        public bool WriteLog { get; set; } = false;
        // Offset of the slinger mode byte inside the weapon object (hex or decimal).
        public string BurstFlagOffset { get; set; } = "0x20F0";
        // Offset of the drawn byte inside the player object (hex or decimal).
        public string DrawnFlagOffset { get; set; } = "0x76A8";
        // Mode byte value for normal fire.
        public int NormalValue { get; set; } = 0;
        // Mode byte value for Slinger Burst.
        public int BurstValue { get; set; } = 1;
        // Drawn byte value while the weapon is drawn.
        public int DrawnValue { get; set; } = 1;
    }

    public unsafe class Plugin : IPlugin
    {
        public string Name => "SnsBurstFirst";
        public string Author => "LoneWolfYamamoto";
        private const string Ver = "1.0.3";
        private const uint Build421810Timestamp = 0x66D13CB6;
        private const int MaxWriteFailures = 5;
        // Sword & Shield actions (action set 3): switching the slinger mode by hand shows 3:136 and 3:135.
        // Sheathing shows 3:6 WP_OFF, 3:9 WALK_OFF (sheathe while walking) or 3:10 DODGE_OFF (sheathe while dodging).
        private const int SwitchActionA = 136, SwitchActionB = 135;
        private static bool IsSheatheAction(int id) => id == 6 || id == 9 || id == 10;
        // A not-drawn state this long also counts as a sheathe. This is the main signal: many real sheathes (glider,
        // being knocked off a clutch-claw cling, a slam) go through no sheathe action at all.
        private const double SheatheSeconds = 0.5;

        private Config _config;
        private bool _buildOk;
        private bool _settingsOk;
        private long _burstOffset, _drawnOffset;
        private Key _toggleKey;
        private bool _hasToggleKey;

        // drawn tracking for the main player
        private long _player;          // player object the state below belongs to
        private bool _known;           // _wasDrawn holds a real reading
        private bool _wasDrawn;
        private double _notDrawnSince; // clock time when the drawn byte last left the drawn value
        private bool _manualSwitch;    // the player switched the slinger mode by hand and has not sheathed since
        private int _writeFailures;
        private bool _writingStopped;

        // optional check a moment after a write (only when WriteLog is on)
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private long _checkAddress;
        private double _checkAt;

        // ---------- safe memory access ----------
        [DllImport("kernel32.dll", SetLastError = false)]
        private static extern bool ReadProcessMemory(IntPtr process, IntPtr address, void* buffer, nint size, out nint done);
        [DllImport("kernel32.dll", SetLastError = false)]
        private static extern bool WriteProcessMemory(IntPtr process, IntPtr address, void* buffer, nint size, out nint done);
        private static readonly IntPtr Self = new(-1); // GetCurrentProcess() pseudo handle

        private static bool Plausible(long p) => p >= 0x10000 && p < 0x7FFF_FFFF_0000;

        private static bool TryReadByte(long address, out byte value)
        {
            value = 0;
            if (!Plausible(address)) return false;
            byte v;
            if (!ReadProcessMemory(Self, new IntPtr(address), &v, 1, out var n) || n != 1) return false;
            value = v;
            return true;
        }

        private static bool TryReadUInt(long address, out uint value)
        {
            value = 0;
            if (!Plausible(address)) return false;
            uint v;
            if (!ReadProcessMemory(Self, new IntPtr(address), &v, sizeof(uint), out var n) || n != sizeof(uint)) return false;
            value = v;
            return true;
        }

        private static bool TryWriteByte(long address, byte value)
        {
            if (!Plausible(address)) return false;
            byte v = value;
            return WriteProcessMemory(Self, new IntPtr(address), &v, 1, out var n) && n == 1;
        }

        // ---------- log (SharpPluginLoader log only, and only when WriteLog is on) ----------
        private void Info(string s)
        {
            if (_config != null && _config.WriteLog) Log.Info("[SnsBurstFirst] " + s);
        }

        private void Warn(string s)
        {
            if (_config != null && _config.WriteLog) Log.Warn("[SnsBurstFirst] " + s);
        }

        public PluginData Initialize() => new PluginData();

        public void OnImGuiFreeRender() => EmbeddedModMenu.EmbeddedMenu.Draw();

        public void OnUnload() => EmbeddedModMenu.EmbeddedMenu.Detach();

        public void OnLoad()
        {
            EmbeddedModMenu.EmbeddedMenu.Attach(this);
            try
            {
                bool loaded = false;
                try
                {
                    _config = ConfigManager.GetConfig<Config>(this);
                    loaded = _config != null;
                }
                catch (Exception e)
                {
                    _config = null;
                    Log.Warn($"[SnsBurstFirst] could not read the config, using defaults: {e.Message}");
                }
                if (_config == null) _config = new Config();

                if (loaded)
                {
                    // Writes the file with defaults on first start. A failed save keeps the loaded settings.
                    try { ConfigManager.SaveConfig<Config>(this); }
                    catch (Exception e)
                    {
                        try { Log.Warn($"[SnsBurstFirst] could not save the config (settings are still used): {e.Message}"); } catch { }
                    }
                }

                ApplySettings();
                CheckBuild();
                ResetState();
            }
            catch (Exception e)
            {
                _buildOk = false;
                try { Log.Warn($"[SnsBurstFirst] load failed, the plugin does nothing: {e.Message}"); } catch { }
            }
        }

        private void ApplySettings()
        {
            _settingsOk = true;
            if (!TryParseOffset(_config.BurstFlagOffset, out _burstOffset))
            {
                Warn($"bad BurstFlagOffset '{_config.BurstFlagOffset}'; nothing will be written");
                _settingsOk = false;
            }
            if (!TryParseOffset(_config.DrawnFlagOffset, out _drawnOffset))
            {
                Warn($"bad DrawnFlagOffset '{_config.DrawnFlagOffset}'; nothing will be written");
                _settingsOk = false;
            }
            if (!IsByte(_config.NormalValue) || !IsByte(_config.BurstValue) || !IsByte(_config.DrawnValue)
                || _config.NormalValue == _config.BurstValue)
            {
                Warn($"bad values (NormalValue {_config.NormalValue}, BurstValue {_config.BurstValue}, DrawnValue {_config.DrawnValue}); " +
                     "each must be 0-255 and NormalValue must differ from BurstValue; nothing will be written");
                _settingsOk = false;
            }

            _hasToggleKey = false;
            var k = (_config.ToggleKey ?? "").Trim();
            if (k.Length > 0 && !k.Equals("None", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(k, out _) && Enum.TryParse(k, true, out Key key) && Enum.IsDefined(typeof(Key), key))
                {
                    _toggleKey = key;
                    _hasToggleKey = true;
                }
                else Warn($"unknown ToggleKey '{k}'; the toggle key is off");
            }
        }

        private static bool IsByte(int v) => v >= 0 && v <= 255;

        private static bool TryParseOffset(string s, out long offset)
        {
            offset = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;
            s = s.Trim();
            bool ok = s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? long.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out offset)
                : long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out offset);
            return ok && offset >= 0 && offset < 0x100000;
        }

        private void CheckBuild()
        {
            long exe = 0;
            uint stamp = 0;
            try { exe = Process.GetCurrentProcess().MainModule?.BaseAddress.ToInt64() ?? 0; } catch { exe = 0; }
            if (exe != 0 && TryReadUInt(exe + 0x3C, out var lfanew) && lfanew > 0 && lfanew < 0x1000
                && TryReadUInt(exe + lfanew + 8, out var ts))
                stamp = ts;
            _buildOk = stamp == Build421810Timestamp;

            Info($"loaded {Ver}: enabled={_config.Enabled}, toggle key={(_hasToggleKey ? _toggleKey.ToString() : "none")}, " +
                 $"burst flag=Weapon+0x{_burstOffset:X} (normal {_config.NormalValue}, burst {_config.BurstValue}), " +
                 $"drawn flag=Player+0x{_drawnOffset:X} (drawn {_config.DrawnValue}), settings ok={_settingsOk}, " +
                 $"exe timestamp=0x{stamp:X8} ({(_buildOk ? "build 421810" : "NOT build 421810, the plugin does nothing")})");
        }

        private void ResetState()
        {
            _player = 0;
            _known = false;
            _wasDrawn = false;
            _notDrawnSince = 0;
            _manualSwitch = false;
            _checkAddress = 0;
        }

        private static bool IsSns(Player p)
        {
            try { return p != null && p.CurrentWeaponType == WeaponType.SwordAndShield; } catch { return false; }
        }

        public void OnUpdate(float deltaTime)
        {
            EmbeddedModMenu.EmbeddedMenu.Update();
            try
            {
                if (_config == null || !_buildOk) return;
                HandleToggleKey();
                if (!_settingsOk) return;
                Tick();
            }
            catch (Exception e)
            {
                try
                {
                    ResetState();
                    Warn($"update error: {e.GetType().Name}: {e.Message}");
                }
                catch { }
            }
        }

        private void HandleToggleKey()
        {
            if (!_hasToggleKey) return;
            bool pressed;
            try { pressed = Input.IsPressed(_toggleKey); } catch { return; }
            if (!pressed) return;

            _config.Enabled = !_config.Enabled;
            try { ConfigManager.SaveConfig<Config>(this); }
            catch (Exception e) { Warn($"could not save the config: {e.Message}"); }
            Info(_config.Enabled ? "turned on with the toggle key" : "turned off with the toggle key");

            if (_config.ShowToggleMessage)
            {
                try { Gui.DisplayMessage(_config.Enabled ? "SnS Burst First: ON" : "SnS Burst First: OFF"); }
                catch (Exception e) { Warn($"could not show the toggle message: {e.Message}"); }
            }
        }

        private void Tick()
        {
            Player main;
            try { main = Player.MainPlayer; } catch { main = null; }
            if (main == null || !IsSns(main))
            {
                ResetState();
                return;
            }

            long player = main.Instance.ToInt64();
            if (player != _player)
            {
                ResetState();
                _player = player;
            }

            if (_checkAddress != 0 && _clock.Elapsed.TotalSeconds >= _checkAt)
            {
                if (TryReadByte(_checkAddress, out var after))
                    Info($"mode byte half a second after the write: {after} ({(after == _config.BurstValue ? "still Slinger Burst" : "not Slinger Burst")})");
                _checkAddress = 0;
            }

            if (!TryReadByte(player + _drawnOffset, out var drawnByte))
            {
                _known = false;
                return;
            }
            bool drawn = drawnByte == _config.DrawnValue;

            if (!_known)
            {
                // First reading for this player: take it as it is, without writing.
                _known = true;
                _wasDrawn = drawn;
                return;
            }

            double now = _clock.Elapsed.TotalSeconds;
            if (!drawn)
            {
                if (_wasDrawn) _notDrawnSince = now;
                if (_manualSwitch && now - _notDrawnSince >= SheatheSeconds)
                {
                    _manualSwitch = false;
                    Info("not drawn for a while: a manual slinger switch no longer blocks the next draw");
                }
            }

            bool justDrawn = drawn && !_wasDrawn;
            _wasDrawn = drawn;
            if (!justDrawn) return;

            if (_manualSwitch)
            {
                // The drawn byte left the drawn value only briefly after a manual switch: not a real sheathe.
                Info("drawn again without a real sheathe after a manual slinger switch; not writing");
                return;
            }
            if (!_config.Enabled || _writingStopped) return;
            OnDrawn(main);
        }

        // Called once per draw (the frame the drawn byte changes to the drawn value).
        private void OnDrawn(Player main)
        {
            long weapon = 0;
            try { weapon = main.CurrentWeapon?.Instance.ToInt64() ?? 0; } catch { weapon = 0; }
            if (!Plausible(weapon))
            {
                Warn("drawn, but the weapon object was not found; nothing written for this draw");
                return;
            }

            long address = weapon + _burstOffset;
            if (!TryReadByte(address, out var mode))
            {
                Warn($"drawn, but the mode byte at 0x{address:X} could not be read; nothing written for this draw");
                return;
            }
            if (mode == _config.BurstValue)
            {
                Info("drawn: the slinger is already in Slinger Burst mode");
                return;
            }
            if (mode != _config.NormalValue)
            {
                Warn($"drawn: the mode byte holds {mode} (normal {_config.NormalValue}, burst {_config.BurstValue}); not touching it");
                return;
            }

            if (TryWriteByte(address, (byte)_config.BurstValue))
            {
                _writeFailures = 0;
                Info("drawn: switched the slinger to Slinger Burst");
                if (_config.WriteLog)
                {
                    _checkAddress = address;
                    _checkAt = _clock.Elapsed.TotalSeconds + 0.5;
                }
            }
            else
            {
                _writeFailures++;
                Warn($"drawn: could not write the mode byte at 0x{address:X} (failure {_writeFailures} of {MaxWriteFailures})");
                if (_writeFailures >= MaxWriteFailures)
                {
                    _writingStopped = true;
                    Warn("too many write failures; no more writes until the game is restarted");
                }
            }
        }

        // Remembers a manual slinger mode switch (actions 3:136 / 3:135) until the weapon is sheathed (3:6, 3:9 or 3:10).
        public void OnPlayerAction(Player player, ref ActionInfo action)
        {
            try
            {
                if (_config == null || !_buildOk || action.ActionSet != 3) return;
                int id = action.ActionId;
                bool sheathe = IsSheatheAction(id);
                if (id != SwitchActionA && id != SwitchActionB && !sheathe) return;
                if (!IsMainPlayer(player) || !IsSns(player)) return;

                if (sheathe)
                {
                    if (_manualSwitch) Info("sheathed: a manual slinger switch no longer blocks the next draw");
                    _manualSwitch = false;
                }
                else if (!_manualSwitch)
                {
                    _manualSwitch = true;
                    Info($"manual slinger mode switch seen (action 3:{id}); no write until the weapon is sheathed");
                }
            }
            catch { }
        }

        private static bool IsMainPlayer(Player player)
        {
            try
            {
                var main = Player.MainPlayer;
                return main != null && player != null && main.Instance == player.Instance;
            }
            catch { return false; }
        }

        public void OnWeaponChange(Player player, WeaponType weaponType, int weaponId)
        {
            try
            {
                if (IsMainPlayer(player)) ResetState();
            }
            catch { }
        }

        public void OnQuestEnter(int questId)
        {
            try { ResetState(); } catch { }
        }

        public void OnQuestLeave(int questId)
        {
            try { ResetState(); } catch { }
        }
    }
}
