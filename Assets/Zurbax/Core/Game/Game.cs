using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    public enum Phase : byte { Lobby, Stage, Shop }

    /// <summary>The whole game from lobby to stage to shop and back. One player and a room full of bots.</summary>
    public sealed partial class Game
    {
        public const float VoteTime = 15f, ShopTime = 45f;

        public readonly Profile Me;
        public Phase Phase;
        public Sim Sim;
        public readonly List<Pad> Pads = new List<Pad>();
        public readonly List<Ev> Events = new List<Ev>();
        public Mode Mode;
        public int Round;
        public readonly List<string> Upgrades = new List<string>();
        public readonly List<string> Curses = new List<string>();
        /// <summary>Which of the three stages is being played.</summary>
        public int Stage;
        /// <summary>One vote per ape in the room, or -1.</summary>
        public int[] Votes = new int[0];
        /// <summary>Seconds left to vote, or negative while nobody has.</summary>
        public float VoteClock = -1f;
        /// <summary>Goes up to 1 when the screen should be black.</summary>
        public float Fade = 1f;
        /// <summary>A short message for the player's wrist and the big sign.</summary>
        public string Banner = "";
        public float BannerTime;
        public ServerInfo Server;
        public int Today;
        /// <summary>Blood. Never changes what happens, only how it looks.</summary>
        public readonly Gore Gore = new Gore();
        /// <summary>Goes up every time the player is moved to a new room.</summary>
        public int RoomNumber;

        private readonly Rng _rng;
        private readonly List<Upgrade> _offer = new List<Upgrade>();
        private readonly List<Curse> _curses = new List<Curse>();
        private readonly HashSet<string> _sold = new HashSet<string>();
        private string _cursePicked = "";
        private float[] _botVoteAt = new float[0];
        private float _hatchOpen = -1f, _over = -1f, _padWait, _refresh;
        private int _serverPage, _carry, _spares = 2, _dailyLeg, _voted = -1;
        private float _dailyTime;
        private bool _fell;
        private string _lastRun = "Your last run shows up here.";
        private double _time;

        public Game(Profile me, int today, uint seed)
        {
            Me = me; Today = today; _rng = new Rng(seed);
            Quests.Roll(me, today);
            Server = Servers.List(0, 0)[0];
            GoLobby();
        }

        // ---------------------------------------------------------------- rooms

        private void Enter(Phase phase, Sim sim)
        {
            _pose = Sim?.RealPose ?? default; _rigYaw = Sim?.Me.Motor.RigYaw ?? 0;
            Phase = phase; Sim = sim; RoomNumber++; sim.Can = Can; OwnerOpen = false; _picked = -1; if (phase == Phase.Lobby) _helped = false;
            _hatchOpen = -1; _over = -1; Fade = 1f; _padWait = 0.6f;
            Pads.Clear(); Gore.Clear();
            Ref.Clear(); _voided = false; DunkRun = 0; StopGongs();
            sim.Online = Online; sim.Self = Online ? Net.Me : 0; _here = _slow = _crowd = 0; _beat = 1; _keeper = 0;
        }

        private ApeInput _pose;
        private float _rigYaw;

        private Ape Join(Sim s)
        {
            Ape a = s.AddPlayer(Me.Name, Me.Fur, Me.Hat, Me.Level, Me.Class, Me.Outfit);
            a.Net = s.Self; s.RealPose = _pose; a.Motor.RigYaw = _rigYaw;
            s.Place(a, s.Gate(a), s.Map.SpawnYaw); ShowOff(a);
            return a;
        }

        private void FillBots(Sim s, int n)
        {
            var rng = new Rng(Rng.Hash(Server.Name ?? "x") + 3);
            // With others in the room they have to look the same to everybody.
            int first = rng.Int(Sim.BotNames.Length), fur = Online ? first : Me.Fur, mine = Online ? _turn?.Level ?? 8 : Me.Level;
            for (int i = 0; i < n; i++)
                s.AddBot(Sim.BotNames[(first + i * 5) % Sim.BotNames.Length], (fur + 1 + i * 3) % Looks.Common, 0, M.Clamp(mine - 4 + rng.Int(12), 1, Profile.MaxLevel), M.Clamp01(rng.Range(0f, 0.55f) + Math.Min(0.42f, mine * 0.021f)));
            // They wear what somebody of their level could have bought.
            var pick = new Rng(Rng.Hash(Server.Name ?? "x") + 9);
            int Dress(HatInfo[] shop, int level) { int k = 1; while (k < shop.Length && shop[k].Level <= level && !shop[k].Found) k++; return k <= 1 ? 0 : 1 + pick.Int(k - 1); }
            foreach (Ape a in s.Apes) if (a.IsBot && !a.IsDummy) { if (pick.Int(5) > 0) a.Hat = Dress(Looks.Hats, a.Level); if (pick.Int(5) > 1) a.Outfit = Dress(Looks.Outfits, a.Level); a.Rank = pick.Int(500) + Math.Min(1800, a.Level * 45); a.Stars = pick.Int(5) == 0 ? 1 + pick.Int(2) : 0; }
        }

        public void GoLobby()
        {
            if (Boxed) { if (Online) { Net.Leave(); Forget(); } Server = Box; } else if (Server.Name == BoxName) Server = Net != null ? Alone : Servers.List(0, 0)[0];
            _was = Phase == Phase.Stage && Mode == Mode.DiveRun ? _turn : null; _turn = _next = null;
            var s = new Sim(Rooms.Lobby(), Mode, new Mods(), _rng.Next(), true);
            Enter(Phase.Lobby, s);
            Join(s);
            if (!Server.Private) FillBots(s, M.Clamp(Server.Players - 1, 5, Servers.Max - 1));
            for (int i = 1; i < s.Apes.Count; i++) s.Drop(s.Apes[i], s.Route.At(s.Rng.Int(s.Route.Stops.Count), 0));
            foreach (Spot d in s.Map.Spots) if (d.Kind == SpotKind.Dummy) s.AddDummy(d.Pos, M.YawOf(d.Dir));
            Round = 0; Upgrades.Clear(); Curses.Clear(); _carry = 0; _spares = 2; _dailyLeg = 0; _dailyTime = 0;
            StartVote();
            LobbyPads();
            Refresh();
        }

        private void GoShop()
        {
            var s = new Sim(Rooms.ShopRoom(), Mode, new Mods(), _rng.Next(), true) { Scrap = _carry };
            Enter(Phase.Shop, s);
            Join(s);
            FillBots(s, _turn?.Bots ?? 3);
            for (int i = 1; i < s.Apes.Count; i++) s.Drop(s.Apes[i], s.Route.At(s.Rng.Int(s.Route.Stops.Count), 0));
            _offer.Clear(); _offer.AddRange(Shop.Offer(_rng, Upgrades, Me.Level, 4));
            _curses.Clear(); _curses.AddRange(Shop.OfferCurses(_turn != null ? new Rng(_turn.Seed + 7) : _rng, Curses, _turn != null ? 4 : 3));
            // Going back to the start is nothing you can do together.
            if (_turn != null) { _curses.RemoveAll(c => c.Id == "lap"); if (_curses.Count > 3) _curses.RemoveAt(3); }
            _sold.Clear(); _cursePicked = "";
            StartVote();
            VoteClock = ShopTime;
            ShopPads();
            Refresh();
        }

        private void GoStage(int stage)
        {
            Stage = stage; if (_turn == null) Round++;
            MapDef map = Mode == Mode.Monster ? Arenas.Build(Themes.All[stage].Id) : Stages.Build(Themes.All[stage].Id);
            bool run = Mode == Mode.DiveRun;
            Mods mods = Shop.Build(Upgrades, Curses);
            uint seed = _turn?.Seed ?? _rng.Next();
            if (Mode == Mode.Daily)
            {
                seed = (uint)(Today * 31 + _dailyLeg + 1);
                var r = new Rng((uint)Today * 97u + 11u);
                var curses = new List<string>();
                foreach (Curse c in Shop.OfferCurses(r, curses, 2)) if (c.Id != "lap") curses.Add(c.Id);
                Curses.Clear(); Curses.AddRange(curses);
                mods = Shop.Build(Upgrades, Curses);
            }
            var s = new Sim(map, Mode, mods, seed, false) { Scrap = _carry, Spares = _spares };
            Enter(Phase.Stage, s);
            Join(s); if (_turn != null) { foreach (ulong w in _turn.Who) if (w != s.Self) s.AddFar(w, Of(w)?.Card ?? new Card { Name = "?", Level = 1 }); s.Place(s.Me, s.Gate(s.Me), s.Map.SpawnYaw); }
            Ape Chosen() => _turn == null ? null : s.ByNet(_turn.Beast) ?? s.AddFar(_turn.Beast, new Card { Name = "?", Level = 1 });
            float fair = map.Length / 1.95f + 8f;
            switch (Mode)
            {
                case Mode.LastLap: FillBots(s, _turn?.Bots ?? 5); s.Countdown = 3.5f; break;
                case Mode.Hunt:
                    FillBots(s, _turn?.Bots ?? 5); s.Countdown = 3.5f; s.Timer = s.TimeLimit = 130f;
                    int beast = _turn != null ? Chosen().Id : _rng.Chance(0.5f) ? 0 : 1 + _rng.Int(5);
                    // Whoever is the beast waits at the gate while everyone else gets away.
                    s.Apes[beast].IsBeast = true; s.Apes[beast].LateStart = 5f;
                    Say(beast == 0 ? "YOU ARE THE BEAST. GRAB A LIMB AND PULL." : s.Apes[beast].Name + " IS THE BEAST. RUN.", 6f);
                    break;
                case Mode.Monster:
                    FillBots(s, _turn?.Bots ?? Sim.Prey); s.Countdown = 3.5f; Ape boss = Chosen() ?? s.Me; int kind = boss == s.Me ? Me.Monster : Of(_turn.Beast)?.Card.Monster ?? 0; s.StartMonster((Foe)kind, boss);
                    if (boss != s.Me) Say(boss.Name + " IS " + Sim.FoeNames[kind] + ".\nSTAND AT A MACHINE TO FIX IT. DO NOT GET CAUGHT.", 8f);
                    else Say("YOU ARE " + Sim.FoeNames[Me.Monster] + ". GET ALL " + Sim.Prey + ".\n" + Looks.PowerText[Me.Monster], 9f);
                    break;
                default:
                    if (run) FillBots(s, _turn?.Bots ?? 3);
                    s.Countdown = 2.5f;
                    s.Timer = s.TimeLimit = Math.Max(45f, fair * Math.Max(0.62f, 1f - 0.05f * (Round - 1)) + mods.Time);
                    int foes = Mode == Mode.Daily ? 2 : Round == 1 ? 1 : 1 + Math.Min(3, Round / 3);
                    var pick = new Rng(seed + 5u);
                    // Easy ones first. The medium ones join from stage 2 and the hard ones from stage 4.
                    int deep = Mode == Mode.Daily || Round >= 4 ? 2 : Round >= 2 ? 1 : 0; var kinds = new List<Foe>(); for (Foe f = 0; f < Foe.Count; f++) if (Sim.HardnessOf(f) <= deep) kinds.Add(f);
                    for (int i = 0; i < foes; i++) { int k = pick.Int(kinds.Count); s.AddFoe(kinds[k]); kinds.RemoveAt(k); }
                    foreach (string id in Curses) { Curse c = Shop.CurseOf(id); if (c != null && c.Foe != Foe.Count) s.AddFoe(c.Foe); }
                    Say(map.Name + (run ? "  -  STAGE " + Round : "  -  LEG " + (_dailyLeg + 1) + " OF 3"), 3.5f);
                    break;
            }
            if (Mode == Mode.LastLap) Say("3 LAPS. SLOWEST TWO GET CUT.", 4f);
            _fell = false; HideFound();
        }

        // ---------------------------------------------------------------- voting

        private void StartVote()
        {
            Votes = new int[Sim.Apes.Count];
            _botVoteAt = new float[Votes.Length];
            for (int i = 0; i < Votes.Length; i++) { Votes[i] = -1; _botVoteAt[i] = 1e9f; }
            VoteClock = -1; _voted = -1;
        }

        /// <summary>Casts or moves a vote. Everybody has exactly one.</summary>
        public void Vote(int ape, int option)
        {
            if (option < 0 || option > 2 || ape < 0 || ape >= Votes.Length || _hatchOpen >= 0 || Votes[ape] == option) return;
            bool first = Votes[ape] < 0;
            Votes[ape] = option;
            Tell(EvKind.Vote, Sim.Apes[ape].Head, ape, option);
            if (ape == 0) _voted = option;
            if (!first || Sim.Apes[ape].IsBot || !Sim.Keeper || Online && VoteClock >= 0) return;
            // The room follows whoever gets to the wall first.
            if (VoteClock < 0) VoteClock = VoteTime;
            for (int i = 1; i < Votes.Length; i++) if (Bot(Sim.Apes[i])) SendToWall(i, _rng.Range(0.5f, 5.5f));
        }

        private void SendToWall(int i, float delay)
        {
            _botVoteAt[i] = (float)_time + delay + 1.5f;
            Pad p = Find("vote" + _rng.Int(3));
            if (p != null) Sim.SendBot(Sim.Apes[i], new Vector3(p.Pos.X, 0, p.Pos.Z - 1.4f), p.Pos);
        }

        public int Winner()
        {
            var n = new int[3];
            foreach (int v in Votes) if (v >= 0) n[v]++;
            int best = Math.Max(n[0], Math.Max(n[1], n[2]));
            // On a tie the player's pick wins, because nothing feels worse than losing a coin flip to a bot.
            if (_voted >= 0 && n[_voted] == best) return _voted;
            for (int i = 0; i < 3; i++) if (n[i] == best) return i;
            return 0;
        }

        private void StepVote(float dt)
        {
            for (int i = 1; i < Votes.Length; i++)
                if (Votes[i] < 0 && _time >= _botVoteAt[i] && !Sim.Apes[i].Out && Bot(Sim.Apes[i]))
                {
                    _botVoteAt[i] = 1e9f;
                    Vote(i, _voted >= 0 && _rng.Chance(0.45f) ? _voted : _rng.Int(3));
                }
            if (_hatchOpen >= 0)
            {
                _hatchOpen += dt;
                bool gone = Sim.Me.Head.Y < -5.5f;
                if (gone || _hatchOpen > 7f) Fade = Math.Min(1f, Fade + dt * 5f);
                if (Fade >= 1f) Launch();
                return;
            }
            if (VoteClock < 0) return;
            int before = (int)Math.Ceiling(VoteClock);
            VoteClock -= dt;
            if (VoteClock <= 3f && VoteClock > 0 && (int)Math.Ceiling(VoteClock) != before) Tell(EvKind.Count, Sim.Me.Head, -1, (int)Math.Ceiling(VoteClock));
            if (!Sim.Keeper) { VoteClock = Math.Max(VoteClock, 0.01f); return; }
            bool ready = AllReady(); if (Online && Phase == Phase.Shop) { if (StillRunning()) VoteClock = Math.Max(VoteClock, 20f); else if (ready && VoteClock > 4f) VoteClock = 4f; }
            bool waiting = Phase == Phase.Shop && VoteClock > 2f && (_cursePicked == "" || !ready);
            if (VoteClock > 0 && (Phase == Phase.Lobby || waiting || VoteClock > 2f && !ready)) return;
            if (Phase == Phase.Shop && _cursePicked == "" && _curses.Count > 0) PickCurse(_rng.Int(_curses.Count));
            if (Online) { Turn t = MakeTurn(); Announce(t); Accept(t, Net.Me); } else OpenHatch();
        }

        private bool _ready;

        private void OpenHatch() => Open(Mode == Mode.Daily ? DailyStage(0) : Winner());

        private void Open(int stage)
        {
            _hatchOpen = 0; _ready = false; VoteClock = 0; Stage = stage;
            Sim.World.SetGone(Sim.Map.Hatch, true);
            Tell(EvKind.Collapse, Sim.Map.HatchAt);
            Say(Themes.All[Stage].Name + ". JUMP IN.", 5f);
            for (int i = 1; i < Sim.Apes.Count; i++) if (Bot(Sim.Apes[i])) Sim.SendBot(Sim.Apes[i], Sim.Map.HatchAt, Sim.Map.HatchAt);
            Refresh();
        }

        private int DailyStage(int leg)
        {
            var r = new Rng((uint)Today + 77u);
            int a = r.Int(3), b = (a + 1 + r.Int(2)) % 3;
            return leg == 0 ? a : leg == 1 ? b : 3 - a - b;
        }

        private void Launch()
        {
            if (_next != null) { GoTurn(_next); return; }
            if (Phase == Phase.Shop) _carry = Sim.Scrap;
            GoStage(Stage);
        }

        // ---------------------------------------------------------------- main loop

        public void Step(in PlayerInput input, float dt)
        {
            Events.Clear(); _time += dt;
            StepNet(dt); StepRoom(input, dt); SendNet(dt);
        }

        private void StepRoom(in PlayerInput input, float dt)
        {
            if (BannerTime > 0) BannerTime -= dt;
            Sim.Step(input, dt);
            Judge(M.Clamp(dt, 0.0005f, 0.05f));
            for (int i = 0; i < Sim.Events.Count; i++) { Events.Add(Sim.Events[i]); Track(Sim.Events[i]); }
            Sim.Events.Clear();
            Gore.Style = Me.Gore;
            Gore.Step(Sim, Events, dt);
            if (SentOff()) return;
            StepOwner(dt);

            bool closing = _hatchOpen > 6.5f || Phase != Phase.Stage && Sim.Me.Head.Y < -5f || _over > 2.4f;
            if (!closing && Fade > 0) Fade = Math.Max(0, Fade - dt * 2.5f);

            if (Phase == Phase.Stage)
            {
                int room = RoomNumber; if (OwnerOpen) { TouchPads(dt); if (RoomNumber != room) return; _refresh -= dt; if (_refresh <= 0) { _refresh = 0.25f; RefreshOwner(); } }
                StepStage(dt); return;
            }
            StepVote(dt);
            if (Phase == Phase.Stage) return;
            if (Phase == Phase.Lobby) StepLobby(dt);
            TouchPads(dt);
            _refresh -= dt;
            if (_refresh <= 0) { _refresh = 0.25f; Refresh(); }
        }

        private void StepStage(float dt)
        {
            if (!Sim.Over) return;
            if (_over < 0)
            {
                if (!Helped && Mode != Mode.Monster && Sim.Won && Sim.Clock < Referee.Fastest(Sim.Map)) { ThrowOut(Foul.Early); return; }
                _over = 0; Settle();
            }
            _over += dt;
            if (_over > 2.4f) Fade = Math.Min(1f, Fade + dt * 2.2f);
            if (Fade < 1f || _over < 2.4f) return;
            if (Mode == Mode.DiveRun && Sim.Won) { if (_turn != null) { Turn t = ShopAfter(_turn); Announce(t); GoTurn(t); } else GoShop(); }
            else if (Mode == Mode.Daily && Sim.Won && _dailyLeg < 2) { _dailyLeg++; GoStage(DailyStage(_dailyLeg)); }
            else GoLobby();
        }

        /// <summary>Works out what a finished stage was worth.</summary>
        private void Settle()
        {
            if (Helped) { SettleHelped(); return; }
            Me.RunsPlayed++; KeepSkulls();
            int kept = Sim.Scrap;
            Ape me = Sim.Me;
            switch (Mode)
            {
                case Mode.DiveRun:
                    _spares = Sim.Spares;
                    if (Sim.Won)
                    {
                        int quick = (int)Math.Max(0, Sim.Timer / 2f);
                        _carry = kept + 40 + quick;
                        if (!Boxed && (Me.BestTimes[Stage] <= 0 || Sim.Clock < Me.BestTimes[Stage])) Me.BestTimes[Stage] = Sim.Clock;
                        if (!Boxed && Round > Me.BestRounds) Me.BestRounds = Round;
                        Bump(Stat.Stages, 1);
                        if (!_fell) Bump(Stat.CleanStage, 1);
                        Say("STAGE " + Round + " CLEAR   +" + (40 + quick), 3f);
                        return;
                    }
                    int bonus = 25 * (Round - 1);
                    Bank(kept + bonus);
                    _lastRun = "Made it to stage " + Round + ".\n" + Why(Sim.OverCause) + "\n+" + (kept + bonus) + " scrap banked.";
                    Say("RUN OVER   +" + (kept + bonus) + " SCRAP", 4f);
                    break;
                case Mode.Daily:
                    if (Sim.Won) { _dailyTime += Sim.Clock; _spares = Sim.Spares; _carry = kept; Bump(Stat.Stages, 1); if (!_fell) Bump(Stat.CleanStage, 1); }
                    if (Sim.Won && _dailyLeg < 2) { Say("LEG " + (_dailyLeg + 1) + " DONE   " + Clock(_dailyTime), 3f); return; }
                    if (Sim.Won)
                    {
                        if (!Boxed && (Me.DailyDay != Today || Me.DailyBest <= 0 || _dailyTime < Me.DailyBest)) { Me.DailyBest = _dailyTime; Me.DailyDay = Today; }
                        kept += 200;
                    }
                    Bank(kept);
                    _lastRun = Sim.Won ? "Daily finished in " + Clock(_dailyTime) + ".\n+" + kept + " scrap." : "Daily ended on leg " + (_dailyLeg + 1) + ".\n" + Why(Sim.OverCause) + "\n+" + kept + " scrap.";
                    Say(Sim.Won ? "DAILY DONE   " + Clock(_dailyTime) : "DAILY OVER", 4f);
                    break;
                case Mode.LastLap:
                    int[] pay = { 300, 180, 120, 80, 50, 30 };
                    int place = Sim.Won ? 1 : M.Clamp(me.Place, 2, 6), won = pay[place - 1] + kept;
                    if (Sim.Won) Me.LapWins++;
                    Bump(Stat.LapsRun, Sim.Won ? 3 : Sim.Lap - 1);
                    Bank(won);
                    _lastRun = (Sim.Won ? "You won LAST LAP." : "LAST LAP: finished " + place + ".") + "\n+" + won + " scrap.";
                    Say(Sim.Won ? "YOU ARE THE LAST APE STANDING" : "CUT. PLACE " + place, 4f);
                    break;
                case Mode.Monster when !me.IsBeast:
                    int fee = Sim.Won ? 160 : 40; Bank(fee + kept); Bump(Stat.Hunts, 1);
                    _lastRun = (Sim.Won ? "You got away from " : "You were caught by ") + Sim.FoeNames[Math.Max(0, Sim.Boss.Monster)] + ".\n+" + (fee + kept) + " scrap."; Say(Sim.Won ? "YOU GOT AWAY   +" + fee + " SCRAP" : "CAUGHT", 4f);
                    break;
                case Mode.Monster:
                    int got = Sim.Kills * 25 + (Sim.Won ? 100 + (int)Math.Max(0, Sim.Timer) : 0);
                    if (Sim.Won) Me.MonsterWins++;
                    Bank(got + kept);
                    _lastRun = Sim.FoeNames[me.Monster] + " got " + Sim.Kills + " of " + Sim.Prey + ".\n" + (Sim.Won ? "Nobody left." : "Time ran out.") + "\n+" + (got + kept) + " scrap.";
                    Say(Sim.Won ? "NOBODY LEFT   +" + got + " SCRAP" : (Sim.Prey - Sim.Kills) + " GOT AWAY   +" + got + " SCRAP", 4f);
                    break;
                default:
                    int earn = me.IsBeast ? me.Rips * 45 + (Sim.Won ? 80 : 0) : Sim.Won ? 180 : 40;
                    if (Sim.Won) Me.HuntWins++;
                    Bump(Stat.Hunts, 1);
                    Bank(earn + kept);
                    _lastRun = (me.IsBeast ? "You ripped " + me.Rips + " times as the beast." : Sim.Won ? "You got away from the beast." : "The beast got you.") + "\n+" + (earn + kept) + " scrap.";
                    Say(Sim.Won ? (me.IsBeast ? "THE BEAST EATS" : "YOU GOT AWAY") : "HUNT OVER", 4f);
                    break;
            }
            Glorify(me);
        }

        public static string Why(Cause c)
        {
            switch (c)
            {
                case Cause.Water: return "You are not a strong swimmer.";
                case Cause.Thorn: return "Hugged a plant.";
                case Cause.Bomb: return "Stood next to a bomb.";
                case Cause.Cubey: return "CUBEY rolled a six.";
                case Cause.Disc: return "DISC hit every note.";
                case Cause.Shreddy: return "SHREDDY was hungry.";
                case Cause.Marsh: return "MARSH got you all sticky.";
                case Cause.Bomby: return "BOMBY just wanted a hug.";
                case Cause.Corrupt: return "CORRUPT needed a hand.";
                case Cause.Toasty: return "You are TOAST.";
                case Cause.Lootie: return "That was not scrap. That was LOOTIE.";
                case Cause.Magno: return "MAGNO finds you attractive.";
                case Cause.Bulby: return "BULBY had a bright idea.";
                case Cause.Boxy: return "BOXY moved. You did not look.";
                case Cause.TimeUp: return "Time was up. CORRUPT was not late.";
                case Cause.Beast: return "Torn up by the beast.";
                case Cause.Bleed: return "Ran out of blood.";
                case Cause.Collapse: return "The ground left without you.";
                case Cause.Cheat: return "The ref saw that.";
                default: return "It just was not your day.";
            }
        }

        public static string Clock(float t) => t <= 0 ? "--:--" : (int)(t / 60) + ":" + ((int)(t % 60)).ToString("00") + "." + (int)(t * 10 % 10);

        // ---------------------------------------------------------------- quests and messages

        private void Track(in Ev e)
        {
            bool me = e.Ape == 0;
            // Nothing counts in a run that was thrown out.
            if (_voided || e.Far) return;
            switch (e.Kind)
            {
                case EvKind.Scrap: if (Phase == Phase.Stage) Bump(Stat.Scrap, 2); break;
                case EvKind.Bag: if (Phase == Phase.Stage && e.Arg >= 0) Bump(Stat.Scrap, 15); break;
                case EvKind.Parry: if (me) Bump(Stat.Parries, 1); break;
                case EvKind.FoeRip: if (me) { Bump(Stat.FoeRips, 1); if (!Helped) Me.Rips++; RollFur(); } break;
                case EvKind.Dunk: Dunked(e); break;
                case EvKind.Miss: DunkRun = 0; break;
                case EvKind.Fixed: int broken = 0; foreach (Machine m in Sim.Machines) if (!m.Fixed) broken++; Say((Sim.Me.IsBeast ? "THEY FIXED A MACHINE. " : "A MACHINE RUNS AGAIN. ") + (int)Sim.FixCut + " SECONDS LESS.\n" + (broken > 0 ? broken + " STILL BROKEN" : "THAT WAS THE LAST ONE"), 3f); break;
                case EvKind.LastApe: Say((me ? "YOU ARE" : Sim.Apes[e.Ape].Name + " IS") + " THE LAST ONE. " + (int)Sim.LastTime + " SECONDS.", 4f); break;
                case EvKind.Skull: FoundSkull(e.Arg); break;
                case EvKind.Clap: Bump(Stat.HighFives, 1); break;
                case EvKind.Ring: Bump(Stat.Rings, 1); break;
                case EvKind.Hurt: if (me && e.Arg == (int)Cause.Bomb && Sim.Me.Alive) Bump(Stat.Bombs, 1); break;
                case EvKind.Recycle: if (Phase == Phase.Stage) Bump(Stat.PartsSold, 1); break;
                case EvKind.Dive: if (me && Phase == Phase.Stage) Bump(Stat.Dives, 1); break;
                case EvKind.Splash: if (me) _fell = true; break;
                case EvKind.RipArm:
                case EvKind.RipHead:
                case EvKind.RipHalf:
                    if (Phase == Phase.Stage && Sim.Me.IsBeast && !me) { Bump(Stat.BeastRips, 1); if (!Helped) Me.Rips++; RollFur(); }
                    break;
                case EvKind.FoeJoin: if (Phase == Phase.Stage && Sim.Timer > 0 && Sim.Clock > 1f) Say(Sim.FoeNames[e.Arg] + " " + Sim.FoeSkills[e.Arg], 3.5f); break;
                case EvKind.Rewind: if (e.Ape == 0) Fade = 1; break;
                case EvKind.TimeUp: Say("TIME IS UP. CORRUPT IS COMING.", 5f); break;
                case EvKind.Cut: if (Mode == Mode.LastLap && !me) Say(Sim.Apes[e.Ape].Name + " IS OUT", 2.5f); break;
                case EvKind.Go: if (Mode == Mode.LastLap) Say("LAP " + Sim.Lap + " OF " + Sim.LapsToWin, 2f); break;
            }
        }

        private void Bump(Stat s, int n)
        {
            if (Helped) return;
            int slot = Quests.Count(Me, s, n);
            if (slot < 0) return;
            Tell(EvKind.Quest, Sim.Me.Head, 0, slot);
            Say("QUEST DONE: " + Quests.Of(Me.QuestDay, slot).Text.ToUpperInvariant(), 4f);
        }

        public void Say(string text, float time) { Banner = text; BannerTime = time; }

        private void Tell(EvKind k, Vector3 at, int ape = -1, int arg = 0) => Events.Add(new Ev { Kind = k, Pos = at, Ape = ape, Arg = arg, Power = 1 });

        /// <summary>Call when the date changes while the game is running.</summary>
        public void NewDay(int day) { Today = day; Quests.Roll(Me, day); }
    }
}
