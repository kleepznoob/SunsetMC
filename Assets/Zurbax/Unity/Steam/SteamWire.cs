#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using Zurbax.Core;
using static Zurbax.View.SteamNative;

namespace Zurbax.View
{
    /// <summary>
    /// Real rooms with real people, through Steam. It finds, opens and joins rooms and carries the bytes; what is in
    /// them is the game's business. Without the Steam file, or without Steam running, it is never ready and says why.
    /// </summary>
    public sealed class SteamWire : IWire, ISpeech, IDisposable
    {
        /// <summary>
        /// The number Steam knows the game by. 480 is Valve's own test game, which every developer may use, so players
        /// show up as playing "Spacewar". Put the game's own number here once Steam has given it one.
        /// </summary>
        public const uint App = 480;

        // Others test on the same number. This keeps their rooms, and older versions of this game, out of the list.
        private static readonly string Tag = "zurbax-" + Core.Game.Protocol;
        private const int IdentitySize = 136, LobbyEnter = 504, LobbyList = 510, LobbyKicked = 512, LobbyCreated = 513, JoinRequested = 333, CallDone = 703, SteamClosed = 704, SessionRequest = 1251;
        private const int Public = 2, Worldwide = 3, Equal = 0;
        /// <summary>Late is worthless, so it is dropped rather than kept waiting. Or: it has to get there. Both start over when the line broke.</summary>
        private const int Quick = 1 | 4 | 32, Sure = 8 | 32;
        private const float Answer = 15f;

        private enum Want { Nothing, Rooms, Code, Twins, Open, Enter }

        private IntPtr _user, _friends, _utils, _lobbies, _net, _relay, _message, _result;
        private int _pipe;
        private bool _up, _on;
        private string _note = "";
        private Want _want;
        private ulong _call;
        private float _since, _second, _empty, _placed;
        private ServerInfo _new, _here;
        private int _twins;
        private readonly List<ServerInfo> _rooms = new List<ServerInfo>();
        private readonly Dictionary<ulong, byte[]> _names = new Dictionary<ulong, byte[]>();
        private readonly Dictionary<string, string> _told = new Dictionary<string, string>();
        private readonly HashSet<ulong> _lines = new HashSet<ulong>();
        private readonly List<ulong> _in = new List<ulong>(), _gone = new List<ulong>();
        private readonly IntPtr[] _post = new IntPtr[32];
        private int _postAt, _postEnd;
        private readonly byte[] _data = new byte[Pack.Most], _status = new byte[256], _place = new byte[512];

        public bool Ready => _up && _on;
        public string Note => _up && !_on ? "STEAM IS OFFLINE." : _note;
        public bool Busy => _want > Want.Rooms && _want != Want.Twins;
        public bool Browsing => _want == Want.Rooms;
        public ulong Me { get; private set; }
        public string Nick { get; private set; } = "";
        public ulong Room { get; private set; }
        public ServerInfo Here => _here;
        public ulong Owner => Room == 0 ? 0 : SteamAPI_ISteamMatchmaking_GetLobbyOwner(_lobbies, Room);
        public IReadOnlyList<ServerInfo> Rooms => _rooms;

        public SteamWire()
        {
            try
            {
                // Tells Steam which game this is when it was not Steam that started it.
                string app = App.ToString(CultureInfo.InvariantCulture); Environment.SetEnvironmentVariable("SteamAppId", app); Environment.SetEnvironmentVariable("SteamGameId", app);
                var why = new byte[1024]; int got = SteamAPI_InitFlat(why);
                if (got != 0) { _note = got == 2 ? "STEAM IS NOT RUNNING." : got == 3 ? "STEAM NEEDS AN UPDATE." : "STEAM DID NOT START."; Why = In(why); return; }
                SteamAPI_ManualDispatch_Init(); _pipe = SteamAPI_GetHSteamPipe();
                _user = SteamAPI_SteamUser_v023(); _friends = SteamAPI_SteamFriends_v018(); _utils = SteamAPI_SteamUtils_v011(); _lobbies = SteamAPI_SteamMatchmaking_v009();
                _net = SteamAPI_SteamNetworkingMessages_SteamAPI_v002(); _relay = SteamAPI_SteamNetworkingUtils_SteamAPI_v004();
                if (_user == IntPtr.Zero || _friends == IntPtr.Zero || _utils == IntPtr.Zero || _lobbies == IntPtr.Zero || _net == IntPtr.Zero || _relay == IntPtr.Zero) { SteamAPI_Shutdown(); _note = "STEAM NEEDS AN UPDATE."; return; }
                SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess(_relay); SteamAPI_ISteamUtils_InitFilterText(_utils, 0);
                Me = SteamAPI_ISteamUser_GetSteamID(_user); Nick = In(SteamAPI_ISteamFriends_GetPersonaName(_friends)); _on = SteamAPI_ISteamUser_BLoggedOn(_user);
                _message = Marshal.AllocHGlobal(32); _result = Marshal.AllocHGlobal(64); _up = true;
            }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException) { _note = "STEAM IS NOT IN THIS BUILD."; Why = e.Message; }
        }

        /// <summary>What Steam itself said about it, for the log.</summary>
        public string Why { get; private set; } = "";

        public void Dispose()
        {
            if (!_up) return;
            Leave(); Drop(); _up = false; SteamAPI_Shutdown(); Marshal.FreeHGlobal(_message); Marshal.FreeHGlobal(_result);
        }

        // ---------------------------------------------------------------- rooms

        public void Members(List<ulong> into)
        {
            into.Clear(); if (Room == 0) return;
            for (int i = 0, n = SteamAPI_ISteamMatchmaking_GetNumLobbyMembers(_lobbies, Room); i < n; i++) { ulong id = SteamAPI_ISteamMatchmaking_GetLobbyMemberByIndex(_lobbies, Room, i); if (id != 0 && id != Me) into.Add(id); }
        }

        public void Browse() { if (Ready && _want == Want.Nothing) Search(Want.Rooms, "private", "0"); }

        public void Find(string code, Mode mode)
        {
            if (!Ready || Busy) return;
            _new = new ServerInfo { Name = "ROOM " + code, Code = code, Private = true, Mode = mode, Max = Servers.Max }; Search(Want.Code, "code", code);
        }

        private void Search(Want want, string key, string value)
        {
            SteamAPI_ISteamMatchmaking_AddRequestLobbyListStringFilter(_lobbies, Out("game"), Out(Tag), Equal); SteamAPI_ISteamMatchmaking_AddRequestLobbyListStringFilter(_lobbies, Out(key), Out(value), Equal);
            SteamAPI_ISteamMatchmaking_AddRequestLobbyListDistanceFilter(_lobbies, Worldwide); Ask(want, SteamAPI_ISteamMatchmaking_RequestLobbyList(_lobbies));
        }

        private void Ask(Want want, ulong call) { _want = want; _call = call; _since = 0; if (want != Want.Rooms && want != Want.Twins) _note = ""; if (call == 0) Fail("STEAM SAYS NO."); }
        private void Fail(string why) { bool quiet = _want == Want.Rooms || _want == Want.Twins; _want = Want.Nothing; _call = 0; if (!quiet) _note = why; }

        public void Open(ServerInfo room)
        {
            if (!Ready || Busy) return;
            Leave(); _new = room; Ask(Want.Open, SteamAPI_ISteamMatchmaking_CreateLobby(_lobbies, Public, Math.Max(2, Math.Min(Servers.Max, room.Max))));
        }

        public void Enter(ulong room)
        {
            if (!Ready || Busy || room == 0 || room == Room) return;
            Leave(); Ask(Want.Enter, SteamAPI_ISteamMatchmaking_JoinLobby(_lobbies, room));
        }

        public void Leave()
        {
            if (Room == 0) return;
            foreach (ulong id in _lines) SteamAPI_ISteamNetworkingMessages_CloseSessionWithUser(_net, Who(id));
            SteamAPI_ISteamMatchmaking_LeaveLobby(_lobbies, Room); Settle(0);
        }

        private void Settle(ulong room) { Room = room; _lines.Clear(); _told.Clear(); _empty = _placed = 0; _twins = 0; Drop(); if (room == 0) _here = default; }

        public void Tell(Mode mode, bool playing)
        {
            if (Room == 0 || Owner != Me) return;
            _here.Mode = mode; Put("mode", ((int)mode).ToString(CultureInfo.InvariantCulture)); Put("playing", playing ? "1" : "0"); Put("host", Me.ToString(CultureInfo.InvariantCulture));
            // Where in the world this is, so others can tell how far away that is from them.
            if (_placed > 0 || SteamAPI_ISteamNetworkingUtils_GetLocalPingLocation(_relay, _place) < 0) return;
            var text = new byte[1024]; SteamAPI_ISteamNetworkingUtils_ConvertPingLocationToString(_relay, _place, text, text.Length); Put("place", In(text)); _placed = 120f;
        }

        private void Put(string key, string value) { if (_told.TryGetValue(key, out string old) && old == value) return; _told[key] = value; SteamAPI_ISteamMatchmaking_SetLobbyData(_lobbies, Room, Out(key), Out(value)); }
        private string Get(ulong room, string key) => In(SteamAPI_ISteamMatchmaking_GetLobbyData(_lobbies, room, Out(key)));

        /// <summary>Anybody can write anything on their room, so all of it is cut down to what the board can show.</summary>
        private ServerInfo Read(ulong room)
        {
            ulong.TryParse(Get(room, "host"), out ulong host); int.TryParse(Get(room, "mode"), out int mode); string place = Get(room, "place"); int far = 0;
            if (place != "" && SteamAPI_ISteamNetworkingUtils_ParsePingLocationString(_relay, Out(place), _place)) far = Math.Max(0, SteamAPI_ISteamNetworkingUtils_EstimatePingTimeFromLocalHost(_relay, _place));
            string name = Plain(Clean(host, Get(room, "name")), 22), code = Plain(Get(room, "code"), Servers.CodeMax);
            return new ServerInfo
            {
                Room = room, Name = name == "" ? "ROOM" : name, Code = code, Private = Get(room, "private") == "1", Mode = mode < 0 || mode > (int)Mode.Monster ? Mode.DiveRun : (Mode)mode, Ping = far, Playing = Get(room, "playing") == "1",
                Players = SteamAPI_ISteamMatchmaking_GetNumLobbyMembers(_lobbies, room), Max = Math.Max(1, Math.Min(Servers.Max, SteamAPI_ISteamMatchmaking_GetLobbyMemberLimit(_lobbies, room)))
            };
        }

        private static string Plain(string s, int most) { var b = new System.Text.StringBuilder(); foreach (char c in s.ToUpperInvariant()) if (c >= 32 && c < 127 && b.Length < most) b.Append(c); return b.ToString().Trim(); }

        // ---------------------------------------------------------------- what Steam has to say

        public void Step(float dt)
        {
            if (!_up) return;
            bool closed = false; SteamAPI_ManualDispatch_RunFrame(_pipe);
            while (SteamAPI_ManualDispatch_GetNextCallback(_pipe, _message))
            {
                int kind = Marshal.ReadInt32(_message, 4); IntPtr p = Marshal.ReadIntPtr(_message, 8);
                if (kind == CallDone) Answered((ulong)Marshal.ReadInt64(p), Marshal.ReadInt32(p, 8), Marshal.ReadInt32(p, 12));
                else if (kind == SessionRequest) { ulong who = Marshal.ReadInt32(p) == 16 ? (ulong)Marshal.ReadInt64(p, 8) : 0; Members(_in); if (_in.Contains(who)) { _lines.Add(who); SteamAPI_ISteamNetworkingMessages_AcceptSessionWithUser(_net, Who(who)); } }
                else if (kind == JoinRequested) { if (!Busy) Enter((ulong)Marshal.ReadInt64(p)); }
                else if (kind == LobbyKicked) { if ((ulong)Marshal.ReadInt64(p) == Room) { Leave(); _note = "THE LINE TO STEAM BROKE"; } }
                else if (kind == SteamClosed) closed = true;
                SteamAPI_ManualDispatch_FreeLastCallback(_pipe);
            }
            if (closed) { Dispose(); _want = Want.Nothing; _rooms.Clear(); _note = "STEAM WAS CLOSED."; return; }
            if (_want != Want.Nothing && (_since += dt) > Answer) Fail("STEAM DID NOT ANSWER");
            _placed -= dt; if ((_second += dt) < 1) return; _second = 0;

            _on = SteamAPI_ISteamUser_BLoggedOn(_user); if (Room == 0) return;
            // Steam forgets the room when it was gone for too long itself. Then nobody is in it, not even you.
            bool inside = false; for (int i = 0, n = SteamAPI_ISteamMatchmaking_GetNumLobbyMembers(_lobbies, Room); i < n; i++) inside |= SteamAPI_ISteamMatchmaking_GetLobbyMemberByIndex(_lobbies, Room, i) == Me;
            _empty = inside ? 0 : _empty + 1; if (_empty > 8) { Leave(); _note = "THE LINE TO STEAM BROKE"; return; }
            Members(_in); _gone.Clear(); foreach (ulong id in _lines) if (!_in.Contains(id)) _gone.Add(id);
            foreach (ulong id in _gone) { _lines.Remove(id); SteamAPI_ISteamNetworkingMessages_CloseSessionWithUser(_net, Who(id)); }
            // Two friends who type the same code at the same time each get a room of their own. Then one of them moves.
            if (_twins > 0 && _in.Count == 0 && _want == Want.Nothing && --_twins % 4 == 0) Search(Want.Twins, "code", _here.Code);
        }

        private void Answered(ulong call, int kind, int size)
        {
            if (kind != LobbyList && kind != LobbyCreated && kind != LobbyEnter || size > 64) return;
            bool mine = call == _call && _call != 0, ok = SteamAPI_ManualDispatch_GetAPICallResult(_pipe, call, _result, size, kind, out bool failed) && !failed; Want want = _want; if (mine) { _want = Want.Nothing; _call = 0; }
            if (kind == LobbyList) { if (mine) Listed(want, ok ? Marshal.ReadInt32(_result) : 0, ok); return; }

            ulong room = !ok ? 0 : (ulong)Marshal.ReadInt64(_result, kind == LobbyEnter ? 0 : Wide ? 8 : 4); int said = !ok ? 0 : Marshal.ReadInt32(_result, kind == LobbyEnter ? 16 : 0);
            if (!ok || said != 1 || room == 0) { if (mine) { _want = want; Fail(kind == LobbyCreated ? "STEAM COULD NOT OPEN A ROOM" : said == 4 ? "THAT ROOM IS FULL" : said == 2 ? "THAT ROOM IS GONE" : "COULD NOT GET INTO THAT ROOM"); } return; }
            // The answer to something nobody is waiting for any more.
            if (!mine) { if (room != Room) SteamAPI_ISteamMatchmaking_LeaveLobby(_lobbies, room); return; }
            if (kind == LobbyCreated)
            {
                Settle(room); _here = _new; _here.Room = room; _here.Players = 1; if (string.IsNullOrEmpty(_here.Code)) _here.Code = Servers.CodeOf(room.ToString(CultureInfo.InvariantCulture)); _here.Name = Plain(_here.Name, 22); if (_here.Private) _twins = 12;
                Put("name", _here.Name); Put("code", _here.Code); Put("private", _here.Private ? "1" : "0"); Tell(_here.Mode, false);
                // Last, because this is what puts it on the list.
                Put("game", Tag); return;
            }
            if (Get(room, "game") != Tag) { SteamAPI_ISteamMatchmaking_LeaveLobby(_lobbies, room); _note = "THAT ROOM HAS ANOTHER VERSION"; return; }
            Settle(room); _here = Read(room);
        }

        private void Listed(Want want, int n, bool ok)
        {
            if (want == Want.Rooms) { if (!ok) return; _rooms.Clear(); for (int i = 0; i < n; i++) { ulong id = SteamAPI_ISteamMatchmaking_GetLobbyByIndex(_lobbies, i); if (id != 0) _rooms.Add(Read(id)); } _rooms.Sort((a, b) => a.Players != b.Players ? b.Players - a.Players : a.Ping - b.Ping); return; }
            if (!ok) { _want = want; Fail("STEAM DID NOT ANSWER"); return; }
            ulong best = 0; for (int i = 0; i < n; i++) { ulong id = SteamAPI_ISteamMatchmaking_GetLobbyByIndex(_lobbies, i); if (id != 0 && (best == 0 || id < best)) best = id; }
            if (want == Want.Twins) { if (best != 0 && best < Room) Enter(best); }
            else if (best == 0) Open(_new); else if (best != Room) Enter(best);
        }

        // ---------------------------------------------------------------- bytes

        private byte[] Who(ulong id)
        {
            if (_names.TryGetValue(id, out byte[] b)) return b;
            b = new byte[IdentitySize]; b[0] = 16; b[4] = 8; BitConverter.GetBytes(id).CopyTo(b, 8); return _names[id] = b;
        }

        public void Send(ulong to, byte[] data, int count, bool sure)
        {
            if (!_up || Room == 0) return;
            _lines.Add(to); SteamAPI_ISteamNetworkingMessages_SendMessageToUser(_net, Who(to), data, (uint)count, sure ? Sure : Quick, 0);
        }

        /// <summary>One message. The bytes are only good until the next one is taken.</summary>
        public bool Take(out ulong from, out byte[] data, out int count)
        {
            from = 0; data = _data; count = 0; if (!_up) return false;
            while (true)
            {
                if (_postAt >= _postEnd) { _postAt = 0; _postEnd = Math.Max(0, SteamAPI_ISteamNetworkingMessages_ReceiveMessagesOnChannel(_net, 0, _post, _post.Length)); if (_postEnd == 0) return false; }
                IntPtr m = _post[_postAt++]; count = Marshal.ReadInt32(m, 8); bool good = count > 0 && count <= _data.Length && Marshal.ReadInt32(m, 16) == 16;
                if (good) { from = (ulong)Marshal.ReadInt64(m, 24); Marshal.Copy(Marshal.ReadIntPtr(m), _data, 0, count); }
                SteamAPI_SteamNetworkingMessage_t_Release(m); if (good) return true;
            }
        }

        private void Drop() { while (_postAt < _postEnd) SteamAPI_SteamNetworkingMessage_t_Release(_post[_postAt++]); _postAt = _postEnd = 0; }

        /// <summary>Steam sends everything at once.</summary>
        public void Flush() { }
        public float Beat => 0.05f;

        public int Ping(ulong who) => _up && SteamAPI_ISteamNetworkingMessages_GetSessionConnectionInfo(_net, Who(who), IntPtr.Zero, _status) == 3 ? Math.Max(0, BitConverter.ToInt32(_status, 4)) : 0;

        /// <summary>Goes by what this player chose in Steam about rude words.</summary>
        public string Clean(ulong who, string name)
        {
            if (!_up || name == "") return name;
            var b = new byte[256]; SteamAPI_ISteamUtils_FilterText(_utils, 3, who, Out(name), b, (uint)b.Length); string s = In(b); return s == "" ? name : s;
        }

        // ---------------------------------------------------------------- voice

        public void Record(bool on) { if (!_up) return; if (on) SteamAPI_ISteamUser_StartVoiceRecording(_user); else SteamAPI_ISteamUser_StopVoiceRecording(_user); }

        /// <summary>What was said since last time, packed small. 0 when nobody said anything.</summary>
        public int Listen(byte[] into) => _up && SteamAPI_ISteamUser_GetVoice(_user, true, into, (uint)into.Length, out uint got, false, IntPtr.Zero, 0, IntPtr.Zero, 0) == 0 ? (int)got : 0;

        /// <summary>Unpacks it to sound: two bytes for every sample.</summary>
        public int Unpack(byte[] packed, int count, byte[] into) => _up && SteamAPI_ISteamUser_DecompressVoice(_user, packed, (uint)count, into, (uint)into.Length, out uint got, (uint)Rate) == 0 ? (int)got : 0;
        public int Rate => 24000;
    }
}
#endif
