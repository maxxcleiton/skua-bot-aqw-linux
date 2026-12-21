/*
name: Butlerv4 (TCP)
description: Follows a leader using fresh TCP snapshots, with automatic recovery from stale connections.
tags: butler, follow, goto, tcp
*/

//cs_include /home/max/Skua-Linux/CustomScripts/ButlerV4/LeaderSnapshotReader.cs
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreAdvanced.cs

using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Skua.Core.Interfaces;
using Skua.Core.Options;

public class Butlerv4
{
    private static IScriptInterface Bot => IScriptInterface.Instance;
    private static CoreBots Core => CoreBots.Instance;

    private static CoreAdvanced Adv
    {
        get => _Adv ??= new CoreAdvanced();
        set => _Adv = value;
    }
    private static CoreAdvanced _Adv;

    public bool DontPreconfigure = true;
    public string OptionsStorage = "Butler1";

    public List<IOption> Options = new()
    {
        new Option<string>("Leader1Name", "Leader 1 Name", "Name of leader 1.", ""),
        new Option<string>("Leader1Butlers", "Butlers For Leader 1", "Comma-separated butler account names. Example: acc1,acc2,acc3", ""),
        new Option<string>("Leader2Name", "Leader 2 Name", "Name of leader 2.", ""),
        new Option<string>("Leader2Butlers", "Butlers For Leader 2", "Comma-separated butler account names. Example: acc1,acc2,acc3", ""),
        new Option<string>("Leader3Name", "Leader 3 Name", "Name of leader 3.", ""),
        new Option<string>("Leader3Butlers", "Butlers For Leader 3", "Comma-separated butler account names. Example: acc1,acc2,acc3", ""),
        new Option<string>("Leader4Name", "Leader 4 Name", "Name of leader 4.", ""),
        new Option<string>("Leader4Butlers", "Butlers For Leader 4", "Comma-separated butler account names. Example: acc1,acc2,acc3", ""),
        new Option<bool>("AutoEnhance", "Auto Enhance", "Automatically enhance equipped class on startup.", true),
        new Option<bool>("UseGoto", "Use Goto", "Use Goto to follow instead of direct Join+Jump.", true),
        CoreBots.Instance.SkipOptions,
    };

    string playerName = string.Empty;
    private volatile bool _gotoPending;
    private DateTime _lastGotoTime = DateTime.MinValue;
    private const int GotoMinIntervalMs = 2500;

    // ── TCP state ────────────────────────────────────────────────────
    private TcpClient? _tcp;
    private NetworkStream? _stream;
    private System.IO.StreamReader? _streamReader;
    private LeaderSnapshotReader? _snapshotReader;
    private string _tcpMap = "";
    private string _tcpRoom = "";
    private string _tcpFullMap = "";
    private bool _leaderMapLocked;
    private bool _missingFullMapLogged;
    private string _tcpCell = "";
    private string _tcpPad = "";
    private bool _tcpInCombat = false;
    private bool _tcpHasTarget = false;
    private bool _lockedZone = false;
    private bool _roomFull = false;
    private bool _pvpZone = false;
    private bool _gotoIgnored = false;
    private bool _differentServer = false;
    private bool _isParked = false;
    private bool _houseJoined = false;
    private bool _leaderPortLookupFailedLogged = false;
    private bool _wasAlive = true;
    private bool _waitingForMemberArea;

    public void ScriptMain(IScriptInterface bot)
    {
        Core.SetOptions(disableClassSwap: true);

        Bot.Events.ExtensionPacketReceived += ChatListener;

        string myUsername = Bot.Player.Username ?? "";

        for (int i = 1; i <= 4; i++)
        {
            string butlerList = Bot.Config!.Get<string>($"Leader{i}Butlers") ?? "";
            var butlers = butlerList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (butlers.Any(b => string.Equals(b, myUsername, StringComparison.OrdinalIgnoreCase)))
            {
                playerName = Bot.Config!.Get<string>($"Leader{i}Name") ?? "";
                break;
            }
        }

        if (string.IsNullOrEmpty(playerName))
        {
            Core.Logger($"This account is not assigned to any leader's butler list.", messageBox: true, stopBot: true);
            return;
        }

        ConnectToLeader();
        // Auto-enhance equipped class if enabled
        if (Bot.Config!.Get<bool>("AutoEnhance"))
        {
            string currentClass = Bot.Player.CurrentClass?.Name ?? "";
            if (!string.IsNullOrEmpty(currentClass) && Core.CheckInventory(currentClass))
            {
                Core.Logger($"[Butler] Auto-enhancing class: {currentClass}");
                Adv.SmartEnhance(currentClass);
            }
        }

        DontAttack();
        try { FollowLeader(); }
        finally
        {
            Disconnect();
            Bot.Events.ExtensionPacketReceived -= ChatListener;
            Core.SetOptions(false);
        }
    }

    private void FollowLeader()
    {
        while (!Bot.ShouldExit)
        {
            if (int.TryParse(Environment.GetEnvironmentVariable("SKUA_FROSTVALE_LEADER_PID"), out int assignedPid))
            {
                try { using var process = System.Diagnostics.Process.GetProcessById(assignedPid); if (process.HasExited) return; }
                catch (ArgumentException) { Core.Logger("[Butler] Assigned leader session ended; closing support."); return; }
            }
            while (!Bot.ShouldExit && Bot.Player?.Alive != true)
            {
                if (_wasAlive)
                    Core.Logger("[Butler] Player died; waiting for respawn.");
                _wasAlive = false;
                Core.Sleep(250);
            }

            if (!_wasAlive)
                Core.Logger("[Butler] Player revived.");
            _wasAlive = true;

            PollTcpData();

            if (_isParked)
            {
                _lockedZone = false;
                _roomFull = false;
                _pvpZone = false;
                _gotoIgnored = false;
                _differentServer = false;
                Core.Sleep(5000);
                _isParked = false;
                continue;
            }

            // Leader offline check — if TCP isn't connected, park
            if (_tcp == null || !_tcp.Connected)
            {
                EnterSafeState("Leader is offline or unreachable, parking");
                continue;
            }

            if (_differentServer)
            {
                EnterSafeState("Leader could not be found. Either in a different server or logged off, parking");
                continue;
            }

            if (_lockedZone)
            {
                Core.Logger($"[Butler] Locked zone — tcpMap=[{_tcpMap}] tcpRoom=[{_tcpRoom}]");
                _leaderMapLocked = true;
                if (JoinLeaderMap(_tcpMap, _tcpRoom))
                    Bot.Map.Jump(_tcpCell, _tcpPad);
                _lockedZone = false;
                continue;
            }

            if (_roomFull)
            {
                EnterSafeState("Room is full, parking");
                continue;
            }

            if (_pvpZone)
            {
                Core.Logger($"[Butler] PvP zone — tcpMap=[{_tcpMap}] tcpRoom=[{_tcpRoom}]");
                if (JoinLeaderMap(_tcpMap, _tcpRoom))
                    Bot.Map.Jump(_tcpCell, _tcpPad);
                _pvpZone = false;
                continue;
            }

            if (_gotoIgnored)
            {
                if (Bot.Config!.Get<bool>("UseGoto"))
                {
                    Core.Logger("Please disable incognito mode in CBO for your leader or turn on its Goto", messageBox: true, stopBot: true);
                    return;
                }
                _gotoIgnored = false;
                continue;
            }

            if (int.TryParse(_tcpRoom, out int roomNum) && roomNum < 1000)
            {
                EnterSafeState($"Leader in room {roomNum}. Please choose a room number higher than 1000, parking");
                continue;
            }

            // The Ultra Tibicenas cell is Member-only. A non-Member helper
            // must wait instead of repeatedly trying to jump through its gate.
            if (string.Equals(_tcpMap, "djinn", StringComparison.OrdinalIgnoreCase)
                && string.Equals(_tcpCell, "r6", StringComparison.OrdinalIgnoreCase)
                && !Core.IsMember)
            {
                if (!_waitingForMemberArea)
                {
                    Core.Logger("[Butler] Ultra Tibicenas requires active membership. Waiting for the leader to leave this cell.");
                    DontAttack();
                    _waitingForMemberArea = true;
                }
                Core.Sleep(1000);
                continue;
            }
            _waitingForMemberArea = false;

            TryGotoLeader();

            if ((_tcpInCombat || _tcpHasTarget) && InLeaderPosition())
            {
                Bot.Combat.Attack("*");
            }
            else if ((Bot.Player?.InCombat == true || Bot.Player?.HasTarget == true) && !IsLeaderInSameCell())
            {
                QuickDeaggro();
            }

            Core.Sleep(500);
        }
    }

    private bool InLeaderPosition() =>
        _tcp != null && _tcp.Connected && _snapshotReader?.IsStale == false && !_isParked && !_roomFull
        && IsLeaderInSameCell()
        && string.Equals(_tcpRoom, Bot.Map?.RoomID.ToString(), StringComparison.Ordinal);

    private void TryGotoLeader()
    {
        if (_gotoPending)
            return;

        var now = DateTime.UtcNow;
        if ((now - _lastGotoTime).TotalMilliseconds < GotoMinIntervalMs)
            return;

        // If we haven't received any TCP data yet, wait — don't attempt to follow
        if (string.IsNullOrEmpty(_tcpMap))
            return;

        // If we have TCP data and everything matches, skip the Goto
        if (!string.IsNullOrEmpty(_tcpCell) &&
            string.Equals(_tcpMap, Bot.Map?.Name, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(_tcpRoom, Bot.Map?.RoomID.ToString(), StringComparison.OrdinalIgnoreCase) &&
            string.Equals(_tcpCell, Bot.Player?.Cell, StringComparison.OrdinalIgnoreCase))
            return;

        // A follower must never use Core.Jump here: its unbounded retry loop
        // can hold _gotoPending forever on an inaccessible cell, even after
        // the leader has moved elsewhere. Map.Jump makes one bounded attempt.
        // Otherwise map/cell/pad differs → Goto to leader
        _lastGotoTime = now;
        _gotoPending = true;

        _ = Task.Run(() =>
        {
            try
            {
                if (Bot.ShouldExit) return;
                PrepareLeaderMap(_tcpMap);
                if (string.Equals(_tcpMap, Bot.Map?.Name, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(_tcpRoom, Bot.Map?.RoomID.ToString(), StringComparison.Ordinal))
                {
                    Bot.Map.Jump(_tcpCell, _tcpPad);
                    return;
                }
                if (Bot.Config!.Get<bool>("UseGoto") && !_leaderMapLocked)
                    Bot.Player?.Goto(playerName);
                else
                {
                    string map = _tcpMap;
                    string room = _tcpRoom;
                    string cell = _tcpCell;
                    string pad = _tcpPad;

                    if (Bot.ShouldExit) return;
                    if (JoinLeaderMap(map, room) && !Bot.ShouldExit)
                        Bot.Map.Jump(cell, pad);
                }
            }
            catch { }
            finally
            {
                _gotoPending = false;
            }
        });
    }

    // ================================================================
    //  JOIN LEADER MAP (with room validation)
    // ================================================================

    /// <summary>
    /// Join the full public/private map name and confirm its internal instance ID.
    /// Older broadcasters can still be followed with Goto, but do not supply
    /// enough information to enter a locked map directly.
    /// </summary>
    private void PrepareLeaderMap(string map)
    {
        // Mirror DragonOfTime/CoreBots tower entry preparation before direct
        // JoinPacket/Jump; otherwise the game sends followers to Prison.
        const string tower = "towerofdoom";
        if (!map.StartsWith(tower, StringComparison.OrdinalIgnoreCase)) return;
        string suffix = map[tower.Length..];
        int floor = 1;
        if (suffix.Length > 0 && (!int.TryParse(suffix, out floor) || floor < 2 || floor > 10)) return;
        Bot.Quests.UpdateQuest(floor, 159);
    }

    private bool JoinLeaderMap(string map, string room)
    {
        PrepareLeaderMap(map);
        if (string.IsNullOrWhiteSpace(map) || map == "unknown"
            || !int.TryParse(room, out int roomId) || roomId <= 0)
            return false;

        if (Bot.Map.Name.Equals(map, StringComparison.OrdinalIgnoreCase)
            && Bot.Map.RoomID == roomId)
            return true;

        string fullMap = _tcpFullMap;
        string prefix = map + "-";
        if (!fullMap.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            || !int.TryParse(fullMap[prefix.Length..], out _))
        {
            if (!_missingFullMapLogged)
            {
                Core.Logger("[Butler] Waiting for the leader's full map name. Update/restart the leader's client if this persists.");
                _missingFullMapLogged = true;
            }
            return false;
        }

        Core.Logger($"[Butler] Joining leader room {fullMap} (instance {roomId}).");
        // JoinPacket also transfers between two instances of the same base map.
        Bot.Map.JoinPacket(fullMap, "Enter", "Spawn");
        return Bot.Wait.ForTrue(
            () => !Bot.Map.Loading && Bot.Map.RoomID == roomId
                && Bot.Map.Name.Equals(map, StringComparison.OrdinalIgnoreCase),
            20);
    }

    // ================================================================
    //  TCP
    // ================================================================

    private void ConnectToLeader()
    {
        int port = ReadLeaderPort(playerName);
        if (port < 0)
            return;

        try
        {
            _tcp = new TcpClient();
            _tcp.Connect("127.0.0.1", port);
            _tcp.NoDelay = true;
            _stream = _tcp.GetStream();
            _streamReader = new StreamReader(_stream, Encoding.UTF8);

            string handshake = $"HELLO|{Bot.Player.Username}|{playerName}\n";
            byte[] hb = Encoding.UTF8.GetBytes(handshake);
            _stream.Write(hb, 0, hb.Length);
            _stream.Flush();

            _stream.ReadTimeout = 3000;
            if (_streamReader.ReadLine()?.TrimStart('\uFEFF') != "WELCOME") throw new IOException("Invalid leader handshake");
            _stream.ReadTimeout = System.Threading.Timeout.Infinite;
            _snapshotReader = new LeaderSnapshotReader(_tcp, _streamReader, TimeSpan.FromSeconds(10));
        }
        catch
        {
            Disconnect();
        }
    }

    private int ReadLeaderPort(string leaderName)
    {
        // A scoped local controller can supply its live leader socket directly.
        // Normal Butler launches retain the plugin's discovery behavior.
        if (int.TryParse(Environment.GetEnvironmentVariable("SKUA_BUTLER_LEADER_PORT"), out int assignedPort)
            && assignedPort > 0 && assignedPort <= 65535)
            return assignedPort;

        try
        {
            var pluginType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("LeaderButlerSyncv2.LeaderButlerSyncPlugin", false) ?? assembly.GetType("LeaderButlerSyncPlugin", false))
                .FirstOrDefault(type => type != null);

            var method = pluginType?.GetMethod("ReadLeaderPort", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (method?.Invoke(null, new object[] { leaderName }) is int port)
                return port;
        }
        catch (Exception ex)
        {
            if (!_leaderPortLookupFailedLogged)
            {
                Core.Logger($"[Butler] Failed to read leader port from LeaderButlerSyncv2.dll: {ex.Message}");
                _leaderPortLookupFailedLogged = true;
            }
        }

        if (!_leaderPortLookupFailedLogged)
        {
            Core.Logger("[Butler] LeaderButlerSyncv2.dll is not loaded. Put it in Skua/plugins and restart your clients.");
            _leaderPortLookupFailedLogged = true;
        }

        return -1;
    }

    private void PollTcpData()
    {
        if (_tcp == null || !_tcp.Connected)
        {
            ConnectToLeader();
            return;
        }

        if (_snapshotReader == null || _snapshotReader.IsStale)
        {
            Core.Logger("[Butler] No fresh leader snapshot or closed stream; reconnecting.");
            Disconnect();
            return;
        }
        string line = _snapshotReader.TakeLatest();
        if (string.IsNullOrEmpty(line)) return;
        var parts = line.Split('|');
        if (parts.Length < 9) return;
        if (_tcpMap != parts[0] || _tcpRoom != parts[1])
        {
            _leaderMapLocked = false;
            _missingFullMapLogged = false;
        }
        _tcpMap = parts[0];
        _tcpRoom = parts[1];
        _tcpFullMap = parts.Length >= 10 ? parts[9] : "";
        _tcpCell = parts[2];
        _tcpPad = parts[3];
        _tcpInCombat = parts[6] == "1";
        _tcpHasTarget = parts[7] == "1";
    }

    private void Disconnect()
    {
        _snapshotReader?.Dispose();
        _snapshotReader = null;
        _tcpMap = _tcpRoom = _tcpFullMap = _tcpCell = _tcpPad = "";
        _tcpInCombat = _tcpHasTarget = false;
        _streamReader?.Close();
        _stream?.Close();
        _tcp?.Close();
        _streamReader = null;
        _stream = null;
        _tcp = null;
    }

    // ================================================================
    //  COMBAT
    // ================================================================

    private void DontAttack()
    {
        Bot.Combat.CancelTarget();
        Bot.Options.AttackWithoutTarget = false;
        Bot.Options.AggroAllMonsters = false;
        Bot.Options.AggroMonsters = false;
    }

    private bool IsButlerAlive()
    {
        return Bot.Player?.Alive == true;
    }

    private bool IsLeaderInSameCell()
    {
        return !string.IsNullOrEmpty(_tcpCell) &&
               string.Equals(_tcpMap, Bot.Map?.Name, StringComparison.OrdinalIgnoreCase) &&
               string.Equals(_tcpCell, Bot.Player?.Cell, StringComparison.OrdinalIgnoreCase);
    }

    private void QuickDeaggro()
    {
        if (!IsButlerAlive())
            return;

        if (Bot.Player.InCombat || (Bot.Player.HasTarget && (Bot.Player.Target?.HP ?? 0) > 0))
        {
            DontAttack();
            Bot.Map.Jump(Bot.Player.Cell ?? "Enter", Bot.Player.Pad ?? "Left");
        }
    }

    void EnterSafeState(string reason)
    {
        if (_isParked)
            return;

        Core.Logger(reason);

        if (!_houseJoined)
        {
            _houseJoined = true;
            if (Bot.House.Items.Any(h => h.Equipped))
            {
                Bot.Send.Packet($"%xt%zm%house%1%{Bot.Player.Username}%");
                Bot.Wait.ForMapLoad("house");
            }
            else Core.Join("yulgar-100000");
        }

        _isParked = true;
    }

    void ChatListener(dynamic packet)
    {
        try
        {
            if (packet == null) return;

            var paramsObj = packet["params"];
            if (paramsObj == null || paramsObj!.type != "str") return;

            dynamic? dataObj = paramsObj!.dataObj;
            if (dataObj == null) return;

            string? cmd = dataObj[0];
            if (string.IsNullOrEmpty(cmd)) return;

            if (cmd == "server")
            {
                string? text = dataObj[2]?.ToString();
                if (!string.IsNullOrEmpty(text) && text.Contains("ignoring goto"))
                    _gotoIgnored = true;
            }
            else if (cmd == "warning")
            {
                string? chat = Convert.ToString(packet);
                if (!string.IsNullOrEmpty(chat))
                {
                    if (chat.Contains("Locked zone") || chat.Contains("not available"))
                        _lockedZone = true;
                    if (chat.Contains("full"))
                        _roomFull = true;
                    if (chat.Contains("PvP zone"))
                        _pvpZone = true;
                    if (chat.Contains("ignoring goto"))
                        _gotoIgnored = true;
                    if (chat.Contains("could not be found"))
                        _differentServer = true;
                }
            }
        }
        catch { }
    }
}
