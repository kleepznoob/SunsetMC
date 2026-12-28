using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>Somebody else in the room.</summary>
    public sealed class Peer
    {
        public ulong Id;
        public Card Card;
        /// <summary>They have said who they are, and their game speaks the same language as ours.</summary>
        public bool Known;
        /// <summary>You do not want to hear them.</summary>
        public bool Muted;
        /// <summary>Caught cheating. As far as we are concerned they are not here any more.</summary>
        public bool Caught;
        internal uint Where = uint.MaxValue;
        internal bool Ready;
        internal int Vote = -1, Seq = -1, Got, Bytes;
        internal float Quiet, Gap = 0.05f, Since;
        internal readonly LineJudge Judge = new LineJudge();
    }

    /// <summary>
    /// Playing with other real people. A room is a lobby on Steam or a room on our own server; what goes on inside it is
    /// sent from player to player, twelve to twenty times a second. Everybody goes from the lobby to a stage to the shop together, or stays behind and
    /// waits in the lobby: who sees whom only depends on being in the same place.
    /// </summary>
    public sealed partial class Game
    {
        /// <summary>Goes up whenever the messages change, so that old and new versions never end up in one room.</summary>
        public const int Protocol = 1;
        private const float Lost = 5f, Patience = 9f;
        private const int LobbyCrowd = 6, MostMessages = 220, MostBytes = 220000;
        private enum Says : byte { State = 1, Hello, Turn, Notes, Curse, Voice }

        public IWire Net { get; private set; }
        /// <summary>In a room with room for others.</summary>
        public bool Online => Net != null && _room != 0;
        public readonly List<Peer> Peers = new List<Peer>();
        /// <summary>Somebody's voice came in: who, and what only the client can turn into sound.</summary>
        public Action<ulong, byte[], int> OnVoice;

        private readonly Pack _out = new Pack(), _in = new Pack();
        private readonly List<ulong> _members = new List<ulong>();
        private readonly List<(Turn turn, ulong from, double at)> _heard = new List<(Turn, ulong, double)>();
        private readonly Dictionary<ulong, (bool muted, bool caught)> _marks = new Dictionary<ulong, (bool, bool)>();
        private ulong _room, _keeper, _nextFrom;
        private Turn _turn, _next, _was;
        private int _lastN, _seq;
        private float _here, _beat, _slow, _hello, _browse, _crowd, _later;
        private Card _shown;
        private bool _looking, _asked, _join, _easy;
        private int _tries;

        /// <summary>
        /// Hands the game something that can reach other people. Without one it stays a game against bots. With "join" it
        /// goes into a public room by itself as soon as it can.
        /// </summary>
        public void Connect(IWire wire, bool join = false) { Net = wire; _join = join; Server = Alone; if (wire.Ready) wire.Browse(); GoLobby(); }

        private static ServerInfo Alone => new ServerInfo { Name = "PRACTICE ROOM", Mode = Mode.DiveRun, Players = LobbyCrowd, Max = Servers.Max };
        private uint Where => _turn == null ? 0 : _turn.Key;
        private bool IsHere(Peer p) => p.Known && !p.Caught && p.Where == Where && p.Quiet < 3f;
        private bool Real => Net != null && Net.Ready;

        private Card MyCard => new Card { Name = Me.Name == Profile.NoName && Net.Nick != "" ? Fit(Net.Nick) : Me.Name.TrimEnd(), Fur = Me.Fur, Hat = Me.Hat, Outfit = Me.Outfit, Level = Me.Level, Rank = Me.Rank, Stars = Me.Stars, Monster = Me.Monster, Class = Me.Class, Gold = Sim.Me.Gold };

        /// <summary>A name from somewhere else, cut down to what the pixel font has.</summary>
        private static string Fit(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s) if (c >= 32 && c < 127 && b.Length < Profile.NameMax) b.Append(c); string t = b.ToString().Trim(); return t == "" ? Profile.NoName : t; }

        // ---------------------------------------------------------------- rooms

        private void OpenRoom()
        {
            if (Net.Busy) return;
            Say("OPENING A ROOM...", 6f); Net.Open(new ServerInfo { Name = MyCard.Name.ToUpperInvariant() + (MyCard.Name.EndsWith("s", StringComparison.OrdinalIgnoreCase) ? "' ROOM" : "'S ROOM"), Mode = Mode == Mode.Daily ? Mode.DiveRun : Mode, Max = Servers.Max });
        }

        /// <summary>The fullest room that still has a place, or one of your own when there is none.</summary>
        private void AnyRoom() { if (Net.Busy) return; _easy = true; Say("LOOKING FOR A ROOM...", 6f); _looking = true; Net.Browse(); }

        private void PickAny()
        {
            _looking = false; ServerInfo best = default;
            // The line went while it was looking. It looks again as soon as there is one.
            if (!Net.Ready) { _join = _easy; return; }
            foreach (ServerInfo s in Net.Rooms) if (s.Room != _room && s.Players < s.Max && (best.Room == 0 || best.Playing && !s.Playing || s.Playing == best.Playing && (s.Players > best.Players || s.Players == best.Players && s.Ping < best.Ping))) best = s;
            if (best.Room != 0) { Say("JOINING " + best.Name, 6f); Net.Enter(best.Room); } else if (_room == 0) { OpenRoom(); _browse = 3f; } else Say("NO OTHER ROOM IS OPEN RIGHT NOW", 3f);
        }

        /// <summary>
        /// Two people who start at the same moment both find nothing and both open a room. Whoever has the newer one goes
        /// to the other. Not when you opened yours on purpose, and not while something is starting.
        /// </summary>
        private void MeetUp()
        {
            if (!_easy || _members.Count > 0 || Server.Private || Phase != Phase.Lobby || _hatchOpen >= 0 || VoteClock >= 0 || Net.Busy) return;
            foreach (ServerInfo s in Net.Rooms) if (s.Room != _room && !s.Playing && s.Players > 0 && s.Players < s.Max && (s.Players > 1 || s.Room < _room)) { Net.Enter(s.Room); return; }
        }

        /// <summary>Out of the room, back to the bots.</summary>
        private void LeaveRoom(string why)
        {
            _easy = _join = false; Net.Leave(); Forget(); Server = Alone; GoLobby(); if (why != "") Say(why, 5f);
        }

        private void Forget() { _room = _keeper = 0; Peers.Clear(); _heard.Clear(); _marks.Clear(); _turn = _next = _was = null; _lastN = 0; _looking = false; }

        /// <summary>We are in. From here on everybody else in it is real.</summary>
        private void Arrive()
        {
            Forget(); _room = Net.Room; Server = Net.Here; Mode = Server.Mode == Mode.Daily ? Mode.DiveRun : Server.Mode; Can.Clear(); _helped = false; _shown = default;
            GoLobby(); _tries = 0; Say((Server.Private ? "PRIVATE ROOM.  TELL YOUR FRIENDS THE CODE: " + Server.Code : "JOINED " + Server.Name + "    CODE " + Server.Code) + (Me.Voice && Me.Mic ? "\nVOICE CHAT IS ON" : ""), 5f);
        }

        // ---------------------------------------------------------------- going places together

        /// <summary>Everything that has to be the same for everybody in the next stage.</summary>
        private Turn MakeTurn()
        {
            var t = new Turn { N = Math.Max(_lastN, NewestTurn()) + 1, From = Where, Phase = Phase.Stage, Mode = Mode, Stage = Winner(), Round = Phase == Phase.Shop ? Round + 1 : 1, Seed = _rng.Next(), Level = Me.Level };
            if (Phase == Phase.Shop) t.Curses.AddRange(Curses);
            t.Who.Add(Sim.Self); foreach (Peer p in Peers) if (IsHere(p)) t.Who.Add(p.Id);
            int real = t.Who.Count; t.Bots = Math.Max(0, (Mode == Mode.DiveRun ? 4 : Mode == Mode.Monster ? Sim.Prey + 1 : 6) - real);
            // Somebody real, unless there is hardly anybody.
            if (Mode == Mode.Monster || Mode == Mode.Hunt && (t.Bots == 0 || _rng.Chance(real > 1 ? 0.75f : 0.5f))) t.Beast = t.Who[_rng.Int(real)]; else if (Mode == Mode.Hunt) t.Beast = (ulong)(1 + _rng.Int(t.Bots));
            return t;
        }

        private int NewestTurn() { int n = 0; foreach (var h in _heard) n = Math.Max(n, h.turn.N); return n; }

        /// <summary>The shop after a stage. Whoever gets there works out the same one, so nobody has to wait for anybody.</summary>
        private static Turn ShopAfter(Turn s)
        {
            var t = new Turn { N = s.N + 1, From = s.Key, Phase = Phase.Shop, Mode = s.Mode, Stage = s.Stage, Round = s.Round, Seed = s.Seed * 1664525u + 1013904223u, Level = s.Level, Bots = Math.Max(0, 4 - s.Who.Count) };
            t.Curses.AddRange(s.Curses); t.Who.AddRange(s.Who); return t;
        }

        private void Announce(Turn t) { Begin(Says.Turn); t.Write(_out); ToAll(true); }

        private void GoTurn(Turn t)
        {
            if (Phase == Phase.Shop) _carry = Sim.Scrap;
            _was = null; _next = null; _turn = t; _lastN = Math.Max(_lastN, t.N); Mode = t.Mode; Round = t.Round; Curses.Clear(); Curses.AddRange(t.Curses);
            if (t.Phase == Phase.Shop) GoShop(); else GoStage(t.Stage);
        }

        /// <summary>Has somebody moved on from where we are, or from the stage we fell out of?</summary>
        private bool Follow()
        {
            for (int i = _heard.Count - 1; i >= 0; i--)
            {
                (Turn t, ulong from, double at) = _heard[i]; double age = _time - at; if (age > 180) { _heard.RemoveAt(i); continue; }
                if (t.N <= _lastN) continue;
                bool lobby = _turn == null;
                if (lobby && _was != null && t.Phase == Phase.Shop && t.From == _was.Key && _hatchOpen < 0) { if (!AnyoneAt(t.Key)) continue; GoTurn(t); Say("BACK IN WITH THE OTHERS", 4f); return true; }
                if (t.Phase != Phase.Stage || Phase == Phase.Stage || t.From != Where) continue;
                // The lobby is always the same place, so there only fresh news counts.
                if (lobby ? age > 3 : age > 3 && !AnyoneAt(t.Key)) continue;
                if (_next != null && (_next == t || t.N < _next.N || t.N == _next.N && !Better(from, _nextFrom))) continue;
                Accept(t, from);
            }
            return false;
        }

        private bool AnyoneAt(uint key) { foreach (Peer p in Peers) if (p.Known && !p.Caught && p.Where == key && p.Quiet < 3f) return true; return false; }
        private bool Better(ulong a, ulong b) => a != b && (a == Net.Owner || b != Net.Owner && a < b);

        private void Accept(Turn t, ulong from) { _next = t; _nextFrom = from; Mode = t.Mode; Open(t.Stage); }

        /// <summary>Whoever opened the room, or the next one if they are somewhere else. 0 while we have not heard from anybody yet.</summary>
        private ulong FindKeeper()
        {
            ulong me = Net.Me, best = me; bool heard = false;
            foreach (Peer p in Peers) { if (!IsHere(p)) continue; heard = true; if (p.Id == Net.Owner) return p.Id; if (p.Id < best) best = p.Id; }
            if (Net.Owner == me) return me;
            return !heard && _here < 1.5f && _members.Count > 0 ? 0 : best;
        }

        // ---------------------------------------------------------------- every step

        /// <summary>Before the room moves: what came in. False when it took us somewhere else.</summary>
        private bool StepNet(float dt)
        {
            if (Net == null) return true;
            Net.Step(dt);
            if (Net.Room != _room)
            {
                if (Net.Room != 0) { Arrive(); return false; }
                Forget(); Server = Alone; GoLobby(); if (!Net.Busy) _join = _easy; if (!Net.Busy) Say(Net.Note != "" ? Net.Note : "THE ROOM IS GONE", 5f); return false;
            }
            if (_join && Phase == Phase.Lobby && Net.Ready && !Net.Busy && !Boxed) { _join = false; _tries = 0; AnyRoom(); }
            if (_looking && !Net.Busy && !Net.Browsing) PickAny();
            // The room it picked can be full or gone by the time it gets there. Then it takes another one.
            if (_asked && !Net.Busy && Net.Note != "") if (_easy && _room == 0 && _tries++ < 3) AnyRoom(); else { Say(Net.Note, 4f); _later = 12f; } _asked = Net.Busy;
            // Still nothing, because the line is gone for example. It does not give up, it only waits a little.
            if (_later > 0 && (_later -= dt) <= 0 && _easy && _room == 0 && !Net.Busy) _join = true;
            if (Phase == Phase.Lobby && Net.Ready && (_browse -= dt) <= 0) { _browse = 8f; if (!Net.Busy) Net.Browse(); }
            if (!Online) { while (Net.Take(out _, out _, out _)) { } return true; }

            _here += dt; Net.Members(_members);
            for (int i = Peers.Count - 1; i >= 0; i--) if (!_members.Contains(Peers[i].Id)) { Peer p = Peers[i]; _marks[p.Id] = (p.Muted, p.Caught); Away(p); if (p.Known && !p.Caught) Say(p.Card.Name + " LEFT", 2.5f); Peers.RemoveAt(i); }
            foreach (ulong id in _members) if (id != Net.Me && Of(id) == null && Peers.Count < Turn.MostApes - 1) { var p = new Peer { Id = id }; if (_marks.TryGetValue(id, out var m)) { p.Muted = m.muted; p.Caught = m.caught; } Peers.Add(p); Hello(id); }
            foreach (Peer p in Peers) { p.Quiet += dt; p.Since += dt; if (p.Quiet > Lost && p.Quiet - dt <= Lost) Away(p); }

            while (Net.Take(out ulong from, out byte[] data, out int count)) Read(from, data, count);
            if (Follow()) return false;
            MeetUp();

            _keeper = FindKeeper(); Sim.Lead(_keeper == Net.Me);
            Sim.Waiting = false; if (Phase == Phase.Stage && Sim.Countdown > 0 && _here < Patience) foreach (ulong w in _turn.Who) { Peer p = Of(w); if (p != null && !p.Caught && (Sim.ByNet(w) == null || !Sim.ByNet(w).Shown)) Sim.Waiting = true; }
            if (Phase == Phase.Lobby && Sim.Keeper && !Server.Private && _hatchOpen < 0 && (_crowd -= dt) <= 0) { _crowd = 0.7f; int real = 1; foreach (Peer p in Peers) if (IsHere(p)) real++; Sim.Crowd(LobbyCrowd - real); }
            return true;
        }

        /// <summary>After the room moved: what goes out.</summary>
        private void SendNet(float dt)
        {
            if (!Online) { if (Net != null) Sim.Notes.Clear(); return; }
            SendNotes();
            if ((_hello -= dt) <= 0) { _hello = 1f; Card c = MyCard; Sim.Me.Name = c.Name; if (!c.Same(_shown)) { _shown = c; Hello(0); } if (Net.Owner == Net.Me) Net.Tell(Mode, Phase != Phase.Lobby); }
            _slow -= dt; if ((_beat += dt) < Net.Beat) return;
            _beat = Math.Min(Net.Beat, _beat - Net.Beat); bool far = _slow <= 0; if (far) _slow = 0.25f;
            _seq = _seq + 1 & 0xFFFF; int end = 0;
            foreach (Peer p in Peers)
            {
                if (p.Caught || !(p.Where == Where) && !far) continue;
                if (end == 0) { Begin(Says.State); _out.Int(Where); _out.Short(_seq); _out.Byte(_ready ? 1 : 0); end = _out.At; Body(); }
                // Somebody who is somewhere else only has to know where we are.
                Net.Send(p.Id, _out.Data, p.Where == Where ? _out.End : end, false);
            }
            Net.Flush();
        }

        private void Body()
        {
            _out.Float((float)(_time % 1e5)); _out.Byte(Sim.Lap); Sim.PoseOf(Sim.Me, Votes.Length > 0 ? Votes[0] : -1).Write(_out); Sim.WriteFoes(_out);
            _out.Byte(Sim.Keeper ? 1 : 0); if (!Sim.Keeper) return;
            _out.Byte((int)Mode); _out.Float(VoteClock); Sim.WriteWorld(_out); int n = 0; foreach (Ape a in Sim.Apes) if (Bot(a)) n++; _out.Byte(n);
            for (int i = 0; i < Sim.Apes.Count; i++) if (Bot(Sim.Apes[i])) { _out.Byte((int)Sim.Apes[i].Net); Sim.PoseOf(Sim.Apes[i], i < Votes.Length ? Votes[i] : -1).Write(_out); }
        }

        private static bool Bot(Ape a) => a.IsBot && !a.IsDummy && !a.Far;

        private void SendNotes()
        {
            var notes = Sim.Notes; if (notes.Count == 0) return;
            for (int sure = 0; sure < 2; sure++)
            {
                int n = 0; void Flush() { if (n == 0) return; int end = _out.At; _out.Data[5] = (byte)n; _out.End = end; foreach (Peer p in Peers) if (p.Where == Where && !p.Caught) Net.Send(p.Id, _out.Data, end, sure == 1); n = 0; }
                foreach (Note x in notes)
                {
                    if (x.Sure != (sure == 1)) continue;
                    if (n == 0) { Begin(Says.Notes); _out.Int(Where); _out.Byte(0); }
                    x.Write(_out); if (++n >= 24) Flush();
                }
                Flush();
            }
            notes.Clear();
        }

        /// <summary>What the microphone heard, packed up by the client.</summary>
        public void Talk(byte[] data, int count)
        {
            if (!Online || !Me.Voice || count <= 0 || count > 1100) return;
            Begin(Says.Voice); _out.Short(count); if (_out.At + count > Pack.Most) return;
            Buffer.BlockCopy(data, 0, _out.Data, _out.At, count); _out.At = _out.End = _out.At + count;
            foreach (Peer p in Peers) if (IsHere(p)) Net.Send(p.Id, _out.Data, _out.End, false);
        }

        private void Begin(Says what) { _out.Clear(); _out.Byte((int)what); }
        private void ToAll(bool sure) { foreach (Peer p in Peers) if (!p.Caught) Net.Send(p.Id, _out.Data, _out.End, sure); }
        private void Hello(ulong to) { Begin(Says.Hello); _out.Byte(Protocol); MyCard.Write(_out); if (to == 0) ToAll(true); else Net.Send(to, _out.Data, _out.End, true); }
        public Peer Of(ulong id) { foreach (Peer p in Peers) if (p.Id == id) return p; return null; }
        private void Away(Peer p) { Ape a = Sim.ByNet(p.Id); if (a != null) { Sim.Gone(a); Forfeit(a.Id); } }
        private void Forfeit(int ape) { if (ape < Votes.Length) Votes[ape] = -1; }

        // ---------------------------------------------------------------- what came in

        private void Read(ulong from, byte[] data, int count)
        {
            Peer p = Of(from); if (p == null || p.Caught) return;
            // Nobody has that much to say. This also keeps one broken game from stopping everybody else's.
            if (p.Since >= 1f) { p.Since = 0; p.Got = p.Bytes = 0; }
            p.Got++; p.Bytes += count; if (p.Got > MostMessages || p.Bytes > MostBytes) return;
            _in.Load(data, count); var what = (Says)_in.Byte(); if (_in.Bad) return;
            if (what == Says.Hello)
            {
                if (_in.Byte() != Protocol) return; Card c = Card.Read(_in); if (_in.Bad) return;
                c.Name = Fit(Net.Clean(from, c.Name)); bool first = !p.Known; p.Card = c; p.Known = true; if (first) Say(c.Name + " IS HERE", 2.5f);
                Ape a = Sim.ByNet(from); if (a != null && !(a.IsBeast && Mode == Mode.Monster)) c.Wear(a); return;
            }
            if (!p.Known) return;
            switch (what)
            {
                case Says.State: ReadState(p); break;
                case Says.Turn: Turn t = Turn.Read(_in); if (t != null && t.Mode != Mode.Daily && _heard.Count < 40) _heard.Add((t, from, _time)); break;
                case Says.Notes:
                    if (_in.Int() != Where || p.Where != Where) return; int n = _in.Byte(); Ape by = Sim.ByNet(from);
                    for (int i = 0; i < n && Note.Read(_in, out Note x); i++) if (by != null && by.Shown) Sim.Hear(x, by, from == _keeper);
                    break;
                case Says.Curse: if (_in.Int() == Where && Phase == Phase.Shop && _cursePicked == "") { int i = _in.Byte(); if (!_in.Bad && i < _curses.Count) PickCurse(i, false); } break;
                case Says.Voice: int size = _in.UShort(); if (!_in.Bad && Me.Voice && !p.Muted && IsHere(p) && size <= _in.End - _in.At) { var v = new byte[size]; Buffer.BlockCopy(_in.Data, _in.At, v, 0, size); OnVoice?.Invoke(from, v, size); } break;
            }
        }

        private void ReadState(Peer p)
        {
            uint where = _in.Int(); int seq = _in.UShort(); bool ready = _in.Byte() == 1; if (_in.Bad) return;
            // Messages can overtake each other. An old one says nothing new.
            if (p.Seq >= 0 && (seq - p.Seq & 0xFFFF) >= 0x8000 && p.Quiet < 1f) return;
            if (p.Where != where) { if (p.Where == Where) Away(p); p.Where = where; p.Judge.Fresh(); }
            p.Seq = seq; p.Ready = ready; float quiet = p.Quiet; p.Quiet = 0; if (where != Where || _in.At >= _in.End) return;
            p.Gap = M.Clamp(M.Lerp(p.Gap, quiet, 0.1f), 0.03f, 0.25f);
            float clock = _in.Float(); int lap = _in.Byte(); if (!Pose.Read(_in, out Pose q) || lap != (Sim.Lap & 255)) return;
            Ape a = Sim.ByNet(p.Id); if (a == null) { a = Sim.AddFar(p.Id, p.Card); Array.Resize(ref Votes, Sim.Apes.Count); Array.Resize(ref _botVoteAt, Sim.Apes.Count); Votes[a.Id] = -1; _botVoteAt[a.Id] = 1e9f; }
            if (!a.Far) return;
            if (p.Judge.Watch(q, clock, _time, Sim, a)) { Catch(p); return; }
            Sim.Show(a, q, p.Gap); Voted(a.Id, q.Vote); Sim.ReadFoes(_in, p.Id);
            if (_in.Byte() != 1 || _in.Bad || p.Id != _keeper) return;
            int mode = _in.Byte(); float vote = _in.Float(); if (_in.Bad || mode > (int)Mode.Monster || mode == (int)Mode.Daily || !Sim.ReadWorld(_in)) return;
            if (Phase != Phase.Stage && _hatchOpen < 0) { if (Phase == Phase.Lobby) Mode = (Mode)mode; VoteClock = vote; }
            for (int n = _in.Byte(); n > 0; n--) { int bot = _in.Byte(); if (!Pose.Read(_in, out Pose b)) return; Ape x = Sim.ByNet((ulong)bot); if (x == null || !x.IsBot || !x.Far) continue; Sim.Show(x, b, p.Gap); Voted(x.Id, b.Vote); }
        }

        private void Voted(int ape, int v)
        {
            if (Phase == Phase.Stage || ape >= Votes.Length || _hatchOpen >= 0) return;
            if (v < 0) Votes[ape] = -1; else Vote(ape, v);
        }

        /// <summary>Only for this player: everybody makes up their own mind about who plays fair.</summary>
        private void Catch(Peer p) { p.Caught = true; Away(p); Say(p.Card.Name + " IS CHEATING. THE REF TOOK THEM OUT OF YOUR GAME.", 6f); FairLog.Insert(0, p.Card.Name + ": " + Referee.Names[(int)p.Judge.Out]); }

        private bool AllReady() { if (!_ready) return false; if (Online) foreach (Peer p in Peers) if (IsHere(p) && !p.Ready) return false; return true; }
        /// <summary>Somebody is still out on the stage that this shop belongs to.</summary>
        private bool StillRunning() => Online && _turn != null && _here < 75f && AnyoneAt(_turn.From);
        private int Elsewhere() { int n = 0; foreach (Peer p in Peers) if (p.Known && !p.Caught && p.Quiet < 3f && p.Where != Where) n++; return n; }
    }
}
