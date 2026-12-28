using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Zurbax.Core
{
    /// <summary>
    /// Real rooms with real people through our own little server (the folder "server"), so that a headset on its own can
    /// play with others too. All messages of a moment go up in one bundle, because the free server counts bundles.
    /// Everything that waits for the network happens on other threads; the game only ever looks at what has arrived.
    /// </summary>
    public sealed class CloudWire : IWire, IDisposable
    {
        private const float Answer = 15f, PingEvery = 10f, Silent = 35f;
        /// <summary>This many bundles that are not gone yet means the line is too slow. Then only what has to arrive goes up.</summary>
        private const int Jam = 5;

        private enum What { Text, Bytes, Broken, List, NoList }
        private sealed class Line { public ClientWebSocket Socket = new ClientWebSocket(); public readonly CancellationTokenSource Stop = new CancellationTokenSource(); public readonly ConcurrentQueue<(byte[] data, bool text)> Out = new ConcurrentQueue<(byte[], bool)>(); public readonly SemaphoreSlim More = new SemaphoreSlim(0); }
        private struct Letter { public List<ulong> To; public byte[] Data; public int Count; public bool Sure; }

        private readonly string _rest, _live, _key;
        private readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        private readonly ConcurrentQueue<(Line line, What what, string text, byte[] data)> _in = new ConcurrentQueue<(Line, What, string, byte[])>();
        private readonly Queue<byte[]> _bundles = new Queue<byte[]>();
        private readonly List<Letter> _letters = new List<Letter>();
        private readonly List<ulong> _who = new List<ulong>();
        private readonly List<ServerInfo> _rooms = new List<ServerInfo>();
        private readonly byte[] _data = new byte[Pack.Most];
        private byte[] _open;
        private int _at, _misses, _ping;
        private Line _line;
        private bool _up, _closed;
        private string _note = "", _down = "CONNECTING...", _told = "";
        private float _since, _again, _tell, _pingIn, _heard, _pinged;
        private ServerInfo _here;

        public bool Ready => _up && !_closed;
        public string Note => Ready ? _note : _down;
        public bool Busy => _line != null && Room == 0;
        public bool Browsing { get; private set; }
        public ulong Me { get; }
        public string Nick => "";
        public ulong Room { get; private set; }
        public ServerInfo Here => _here;
        public ulong Owner { get; private set; }
        public IReadOnlyList<ServerInfo> Rooms => _rooms;
        /// <summary>Fewer than through Steam, so that a free day lasts longer. Others are drawn a little further back to make up for it.</summary>
        public float Beat => 0.08f;

        /// <summary>What went wrong, for the log.</summary>
        public string Why { get; private set; } = "";
        /// <summary>How many bundles went up so far.</summary>
        public int Sent { get; private set; }

        /// <param name="address">Like https://zurbax-server.somebody.workers.dev</param>
        public CloudWire(string address)
        {
            _rest = address.Trim().TrimEnd('/'); if (_rest.IndexOf("://", StringComparison.Ordinal) < 0) _rest = "https://" + _rest; _live = "ws" + _rest.Substring(4);
            // Nobody else knows the key, and the server works out our number from it. So nobody else can be us.
            var key = new byte[16]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(key); var hex = new StringBuilder(); foreach (byte b in key) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture)); _key = hex.ToString();
            using (var sha = SHA256.Create()) { byte[] h = sha.ComputeHash(key); ulong me = 0; for (int i = 7; i >= 0; i--) me = me << 8 | h[i]; Me = me; }
        }

        public void Dispose() { if (_closed) return; Leave(); _closed = true; _http.Dispose(); }

        // ---------------------------------------------------------------- rooms

        public void Members(List<ulong> into) { into.Clear(); if (Room != 0) foreach (ulong id in _who) if (id != Me) into.Add(id); }
        public void Browse() { if (!_closed && !Browsing) { Browsing = true; _ = Fetch(); } }
        public void Open(ServerInfo room) { if (Ready && !Busy) Join("name=" + Uri.EscapeDataString(room.Name ?? "") + "&mode=" + (int)room.Mode); }
        public void Find(string code, Mode mode) { if (Ready && !Busy) Join("code=" + Uri.EscapeDataString(code) + "&mode=" + (int)mode); }
        public void Enter(ulong room) { if (Ready && !Busy && room != 0 && room != Room) Join("room=" + room.ToString(CultureInfo.InvariantCulture)); }

        private void Join(string ask) { Leave(); _note = ""; _since = 0; _line = new Line(); _ = Run(_line, new Uri(_live + "/join?v=" + Game.Protocol + "&key=" + _key + "&" + ask)); }

        public void Leave() { if (_line == null) return; Line l = _line; _line = null; Settle(); l.Out.Enqueue((null, false)); l.More.Release(); l.Stop.CancelAfter(2000); }

        private void Settle() { Room = Owner = 0; _here = default; _who.Clear(); _letters.Clear(); _bundles.Clear(); _open = null; _told = ""; _tell = _pingIn = _heard = 0; }

        public void Tell(Mode mode, bool playing)
        {
            if (Room == 0 || Owner != Me) return;
            // Now and then even when nothing changed, or the list would think that the room is gone.
            _here.Mode = mode; string say = "tell\t" + (int)mode + "\t" + (playing ? 1 : 0); if (say == _told && _tell > 0) return; _told = say; _tell = 60f; Post(say);
        }

        // ---------------------------------------------------------------- on other threads

        private async Task Fetch()
        {
            try
            {
                using (HttpResponseMessage r = await _http.GetAsync(_rest + "/rooms?v=" + Game.Protocol).ConfigureAwait(false))
                {
                    string s = await r.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (r.IsSuccessStatusCode) _in.Enqueue((null, What.List, s, null)); else _in.Enqueue((null, What.NoList, "HTTP " + (int)r.StatusCode, null));
                }
            }
            catch (Exception e) { _in.Enqueue((null, What.NoList, e.Message, null)); }
        }

        private async Task Run(Line l, Uri to)
        {
            string why = "closed"; Task post = null;
            try
            {
                await l.Socket.ConnectAsync(to, l.Stop.Token).ConfigureAwait(false); post = Mail(l);
                var got = new byte[8192]; int n = 0;
                while (true)
                {
                    WebSocketReceiveResult r = await l.Socket.ReceiveAsync(new ArraySegment<byte>(got, n, got.Length - n), l.Stop.Token).ConfigureAwait(false);
                    if (r.MessageType == WebSocketMessageType.Close) { why = "closed " + r.CloseStatus + " " + r.CloseStatusDescription; break; }
                    n += r.Count; if (!r.EndOfMessage) { if (n == got.Length) { if (n > 1 << 20) { why = "too much"; break; } Array.Resize(ref got, n * 2); } continue; }
                    if (r.MessageType == WebSocketMessageType.Text) _in.Enqueue((l, What.Text, Encoding.UTF8.GetString(got, 0, n), null)); else { var b = new byte[n]; Buffer.BlockCopy(got, 0, b, 0, n); _in.Enqueue((l, What.Bytes, null, b)); }
                    n = 0;
                }
            }
            catch (Exception e) { why = e.Message; }
            _in.Enqueue((l, What.Broken, why, null)); l.Stop.Cancel();
            if (post != null) await post.ConfigureAwait(false);
            l.Socket.Dispose();
        }

        private static async Task Mail(Line l)
        {
            try
            {
                while (true)
                {
                    await l.More.WaitAsync(l.Stop.Token).ConfigureAwait(false); if (!l.Out.TryPeek(out var m)) continue;
                    // A goodbye, so the others notice at once.
                    if (m.data == null) { await l.Socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", l.Stop.Token).ConfigureAwait(false); return; }
                    await l.Socket.SendAsync(new ArraySegment<byte>(m.data), m.text ? WebSocketMessageType.Text : WebSocketMessageType.Binary, true, l.Stop.Token).ConfigureAwait(false); l.Out.TryDequeue(out _);
                }
            }
            catch (Exception) { }
        }

        private void Post(string s) => Post(Encoding.ASCII.GetBytes(s), true);
        private void Post(byte[] b, bool text = false) { if (_line == null) return; _line.Out.Enqueue((b, text)); _line.More.Release(); }

        // ---------------------------------------------------------------- what the server has to say

        public void Step(float dt)
        {
            if (_closed) return;
            while (_in.TryDequeue(out var m))
            {
                if (m.what == What.List) Listed(m.text);
                else if (m.what == What.NoList) Missed(m.text);
                else if (m.line != _line) continue;
                else if (m.what == What.Text) Said(m.text);
                else if (m.what == What.Bytes) { if (Room != 0 && _bundles.Count < 256) _bundles.Enqueue(m.data); }
                else { bool was = Room != 0; Why = m.text; Leave(); if (was) { _note = "THE LINE TO THE SERVER BROKE"; _misses = 2; } else if (_note == "") _note = "COULD NOT GET INTO THAT ROOM"; }
            }
            if (!_up && !Browsing && (_again -= dt) <= 0) Browse();
            if (Busy && (_since += dt) > Answer) { Leave(); _note = "THE SERVER DID NOT ANSWER"; }
            if (Room == 0) return;
            _tell -= dt; _heard += dt; _pinged += dt; if ((_pingIn -= dt) <= 0) { _pingIn = PingEvery; _pinged = 0; Post("ping"); }
            if (_heard > Silent) { Leave(); _note = "THE LINE TO THE SERVER BROKE"; }
        }

        private void Listed(string s)
        {
            Browsing = false; _up = true; _misses = 0; _rooms.Clear();
            foreach (string row in s.Split('\n'))
            {
                string[] w = row.Split('\t'); if (w.Length < 7 || !ulong.TryParse(w[0], out ulong id)) continue;
                _rooms.Add(new ServerInfo { Room = id, Name = Words.Clean(w[1], "A ROOM"), Code = w[2], Mode = ModeOf(w[3]), Playing = w[4] == "1", Players = Int(w[5]), Max = Math.Max(1, Math.Min(Servers.Max, Int(w[6]))), Ping = _ping });
            }
        }

        private void Missed(string why)
        {
            Browsing = false; Why = why; if (_up && ++_misses < 3) return;
            // Never faster than this, so a server that has had enough for today is left alone.
            if (_up) _misses = 0; _up = false; _again = Math.Min(60f, 4f * (1 << Math.Min(4, _misses++))); _rooms.Clear(); _down = why == "HTTP 503" || why == "HTTP 429" ? "THE SERVER IS FULL FOR TODAY" : "NO LINE TO THE SERVER";
        }

        private void Said(string s)
        {
            string[] w = s.Split('\t');
            if (w[0] == "pong") { _heard = 0; _ping = (int)(_pinged * 1000); }
            else if (w[0] == "no") _note = w.Length < 2 ? "" : w[1] == "full" ? "THAT ROOM IS FULL" : w[1] == "gone" ? "THAT ROOM IS GONE" : w[1] == "rest" ? "THE SERVER IS FULL FOR TODAY" : "COULD NOT GET INTO THAT ROOM";
            else if (w[0] == "in" && w.Length >= 8 && ulong.TryParse(w[2], out ulong id)) { Room = id; _heard = 0; _here = new ServerInfo { Room = id, Name = Words.Clean(w[3], "A ROOM"), Code = w[4], Private = w[5] == "1", Mode = ModeOf(w[6]), Players = 1, Max = Math.Max(1, Math.Min(Servers.Max, Int(w[7]))) }; if (Owner == 0) Owner = Me; }
            else if (w[0] == "who" && w.Length >= 3) { ulong.TryParse(w[1], out ulong first); Owner = first; _who.Clear(); foreach (string x in w[2].Split(',')) if (ulong.TryParse(x, out ulong one)) _who.Add(one); _here.Players = _who.Count; }
        }

        private static int Int(string s) => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n : 0;
        private static Mode ModeOf(string s) { int m = Int(s); return m > (int)Mode.Monster ? Mode.DiveRun : (Mode)m; }

        // ---------------------------------------------------------------- bytes

        public void Send(ulong to, byte[] data, int count, bool sure)
        {
            if (Room == 0 || count < 0 || count > Pack.Most) return;
            // The same thing for several people goes up only once.
            for (int i = _letters.Count - 1, back = 0; i >= 0 && back < 3; i--, back++) { Letter l = _letters[i]; if (l.Sure == sure && l.Count == count && l.To.Count < 200 && !l.To.Contains(to) && new ReadOnlySpan<byte>(l.Data, 0, count).SequenceEqual(new ReadOnlySpan<byte>(data, 0, count))) { l.To.Add(to); return; } }
            var copy = new byte[count]; Buffer.BlockCopy(data, 0, copy, 0, count); _letters.Add(new Letter { To = new List<ulong> { to }, Data = copy, Count = count, Sure = sure });
        }

        public void Flush()
        {
            if (Room == 0 || _letters.Count == 0) return;
            if (_line.Out.Count > Jam) _letters.RemoveAll(l => !l.Sure);
            for (int at = 0; at < _letters.Count;)
            {
                int size = 0, end = at; while (end < _letters.Count && (end == at || size + 3 + _letters[end].To.Count * 8 + _letters[end].Count < 30000)) { size += 3 + _letters[end].To.Count * 8 + _letters[end].Count; end++; }
                var b = new byte[size]; int k = 0;
                for (; at < end; at++) { Letter l = _letters[at]; b[k++] = (byte)l.To.Count; foreach (ulong id in l.To) for (int i = 0; i < 8; i++) b[k++] = (byte)(id >> i * 8); b[k++] = (byte)l.Count; b[k++] = (byte)(l.Count >> 8); Buffer.BlockCopy(l.Data, 0, b, k, l.Count); k += l.Count; }
                Post(b); Sent++;
            }
            _letters.Clear();
        }

        /// <summary>One message. The bytes are only good until the next one is taken.</summary>
        public bool Take(out ulong from, out byte[] data, out int count)
        {
            from = 0; data = _data; count = 0;
            while (true)
            {
                if (_open == null || _at + 10 > _open.Length) { if (_bundles.Count == 0) { _open = null; return false; } _open = _bundles.Dequeue(); _at = 0; continue; }
                from = 0; for (int i = 7; i >= 0; i--) from = from << 8 | _open[_at + i]; count = _open[_at + 8] | _open[_at + 9] << 8; _at += 10;
                if (_at + count > _open.Length) { _open = null; continue; }
                int start = _at; _at += count; if (count == 0 || count > _data.Length) continue; Buffer.BlockCopy(_open, start, _data, 0, count); return true;
            }
        }

        public int Ping(ulong who) => _ping;
        public string Clean(ulong who, string name) => Words.Clean(name, "APE");
    }
}
