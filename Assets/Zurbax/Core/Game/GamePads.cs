using System;
using System.Numerics;
using System.Text;

namespace Zurbax.Core
{
    public sealed partial class Game
    {
        private Pad Add(string id, PadKind kind, float x, float y, float z, float yaw, float w, float h, string title = "", string body = "", string image = "", int tint = 0xFFC21A, bool touch = true)
        {
            var p = new Pad { Id = id, Kind = kind, Pos = new Vector3(x, y, z), Yaw = yaw, W = w, H = h, Title = title, Body = body, Image = image, Tint = tint, Touchable = touch };
            Pads.Add(p);
            return p;
        }

        public Pad Find(string id) { foreach (Pad p in Pads) if (p.Id == id) return p; return null; }

        /// <summary>Puts a pad on a wall: how far right and up of the middle of it, as you look at it.</summary>
        private Pad On(Wall w, string id, PadKind kind, float right, float up, float width, float height, string title = "", string body = "", string image = "", int tint = 0xFFC21A, bool touch = true, float off = 0.06f)
        {
            Vector3 p = w.On(right, up, off);
            return Add(id, kind, p.X, p.Y, p.Z, w.Yaw, width, height, title, body, image, tint, touch);
        }

        private void VoteWall(Wall wall, float gap, float w, float h, float y)
        {
            for (int i = 0; i < 3; i++)
                On(wall, "vote" + i, PadKind.Poster, (i - 1) * gap, y, w, h, Themes.All[i].Name, Themes.All[i].Tagline, "map_" + Themes.All[i].Id, Themes.All[i].Accent, true, 0);
            On(wall, "sign", PadKind.Board, 0, y + h * 0.5f + 0.42f, gap * 3f, 0.52f, "", "", "", 0xFFFFFF, false, 0);
        }

        private void LobbyPads()
        {
            VoteWall(Rooms.VoteWall, 3.2f, 2.8f, 2.5f, 1.6f);

            string[] text =
            {
                "Beat the clock to the shop. Buy upgrades, take a curse, go again.",
                "3 laps, 6 apes. The slowest get cut and the track falls apart.",
                "One ape is the beast. Grab a limb and pull.",
                "Same 3 stages and curses for everyone today. One clock."
            };
            Wall g = Rooms.Games, s = Rooms.ServersWall, q = Rooms.QuestWall, l = Rooms.LevelWall, w = Rooms.Wardrobe;
            On(g, "games", PadKind.Board, 0, 2.83f, 7.0f, 0.42f, "WHAT ARE WE PLAYING", "", "", 0xFFFFFF, false, 0);
            for (int i = 0; i < 4; i++) On(g, "mode" + i, PadKind.Card, -2.64f + i * 1.76f, 1.55f, 1.68f, 1.95f, Servers.ModeNames[i], text[i], "mode_" + i, new[] { 0x3FA9F5, 0xFF8A2B, 0xE23B3B, 0xFFC21A }[i], true, 0);

            On(s, "servers", PadKind.Board, -1.15f, 2.75f, 4.1f, 0.5f, "PUBLIC SERVERS", "", "", 0x3FA9F5, false, 0);
            for (int i = 0; i < 5; i++) On(s, "server" + i, PadKind.Button, -1.15f, 2.27f - i * 0.36f, 4.1f, 0.32f, "", "", "", 0x23272F, true, 0);
            On(s, "more", PadKind.Button, -2.35f, 0.42f, 1.7f, 0.34f, "MORE", "", "", 0x3FA9F5, true, 0);
            On(s, "testnote", PadKind.Board, -0.2f, 0.42f, 2.2f, 0.34f, "", "TEST SERVERS: THE OTHER APES ARE BOTS", "", 0x8C929C, false, 0);
            On(s, "records", PadKind.Board, 2.1f, 1.62f, 2.15f, 2.76f, "THIS LOBBY", "", "", 0xFFFFFF, false, 0);

            On(q, "quests", PadKind.Board, 0, 2.45f, 3.5f, 0.66f, "DAILY QUESTS", "", "", 0xFFC21A, false);
            for (int i = 0; i < Quests.PerDay; i++) On(q, "quest" + i, PadKind.Button, 0, 1.78f - i * 0.58f, 3.5f, 0.5f, "", "", "", 0x23272F);

            On(l, "levels", PadKind.Board, 0, 2.02f, 3.2f, 1.5f, "BUY LEVELS", "", "", 0xFFC21A, false);
            On(l, "buy100", PadKind.Button, -1.09f, 0.86f, 1.02f, 0.56f, "+100 XP", "", "", 0x3FA9F5);
            On(l, "buynext", PadKind.Button, 0, 0.86f, 1.02f, 0.56f, "NEXT LEVEL", "", "", 0x5DBB3F);
            On(l, "buyall", PadKind.Button, 1.09f, 0.86f, 1.02f, 0.56f, "SPEND ALL", "", "", 0xE23B3B);

            // Looks on the right of the mirror, how you move and settings on the left.
            for (int k = 0; k < Looks.HatOrder.Length; k++) { int i = Looks.HatOrder[k]; On(w, "hat" + i, PadKind.Card, 3.98f + (k % 4 - 1.5f) * 0.92f, 2.05f - (k / 4) * 0.72f, 0.88f, 0.68f, Looks.Hats[i].Name, "", "hat_" + Looks.Hats[i].Id, 0xFF7AB8); }
            for (int i = 0; i < Looks.Outfits.Length; i++) On(w, "outfit" + i, PadKind.Card, 7.42f + (i % 3 - 1) * 0.92f, 2.05f - (i / 3) * 0.72f, 0.88f, 0.68f, Looks.Outfits[i].Name, "", "outfit_" + Looks.Outfits[i].Id, 0x3FA9F5);
            for (int i = 0; i < Looks.Furs.Length; i++) On(w, "fur" + i, PadKind.Swatch, 9.85f + (i == 9 ? 0 : i % 3 - 1) * 0.44f, 1.62f - (i / 3) * 0.44f, 0.4f, 0.4f, "", "", "", Looks.Furs[i]);
            On(w, "furs", PadKind.Board, 9.85f, 2.08f, 1.5f, 0.34f, "FUR (FREE)", "", "", 0xFFFFFF, false);
            On(w, "keys", PadKind.Keys, -2.92f, 1.31f, 1.8f, 1.77f, "", "", "", 0xFFC21A);
            for (int i = 0; i < 3; i++) On(w, "class" + i, PadKind.Card, -5.95f + (i - 1) * 1.18f, 1.35f, 1.12f, 1.7f, Looks.ClassNames[i], Looks.ClassText[i], "class_" + i, new[] { 0x3FA9F5, 0xE23B3B, 0x8E5BE0 }[i]);
            string[] knobs = { "turn", "gore", "vig", "vol", "mic" };
            for (int i = 0; i < knobs.Length; i++) On(w, knobs[i], PadKind.Button, -8.85f, 2.0f - i * 0.42f, 1.6f, 0.37f, "", "", "", 0x4A505C);

            On(new Wall(-7.0f, 3.4f, 122), "run", PadKind.Board, 0, 2.95f, 2.1f, 1.05f, "LAST RUN", "", "", 0xFFFFFF, false, 0.52f);
            On(Rooms.Gongs[0], "gongs", PadKind.Board, 0, 2.4f, 2.0f, 1.0f, "GONG RUN", "", "", 0xE23B3B, false, 0);
            for (int i = 0; i < Rooms.Gongs.Length; i++) On(Rooms.Gongs[i], "gong" + i, PadKind.Gong, 0, Rooms.GongY[i], 0.96f, 0.96f, (i + 1).ToString(), i == 0 ? "HIT TO START" : "", "", 0xFFC21A);
            On(Rooms.CourtWall, "court", PadKind.Board, 0, 2.35f, 3.3f, 1.4f, "HEAD HOOP", "", "", 0xFF8A2B, false, 0.06f);
        }

        private void ShopPads()
        {
            VoteWall(new Wall(0, 6.84f, 180), 2.6f, 2.25f, 2.0f, 1.35f);
            for (int i = 0; i < _offer.Count; i++) Add("up" + i, PadKind.Card, -6.84f, 1.35f, 3.2f - i * 1.95f, 90, 1.75f, 1.7f, _offer[i].Name, _offer[i].Text, "up_" + _offer[i].Id, 0x5DBB3F);
            Add("upsign", PadKind.Board, -6.84f, 2.55f, 0.25f, 90, 5.0f, 0.45f, "BUY SOMETHING NICE", "", "", 0x5DBB3F, false);
            for (int i = 0; i < _curses.Count; i++) Add("curse" + i, PadKind.Card, 6.84f, 1.35f, -1.75f + i * 1.95f, -90, 1.75f, 1.7f, _curses[i].Name, _curses[i].Text, _curses[i].Foe != Foe.Count ? "foe_" + Sim.FoeNames[(int)_curses[i].Foe].ToLowerInvariant() : "curse_" + _curses[i].Id, 0xE23B3B);
            Add("cursesign", PadKind.Board, 6.84f, 2.55f, 0.2f, -90, 5.0f, 0.45f, "TAKE ONE. YOU HAVE TO.", "", "", 0xE23B3B, false);
            Add("ready", PadKind.Button, 0, 1.55f, -4.33f, 0, 1.8f, 0.6f, "READY", "", "", 0xFFC21A);
            Add("wallet", PadKind.Board, 0, 0.85f, -4.33f, 0, 2.6f, 0.6f, "", "", "", 0xFFFFFF, false);
            Add("deck", PadKind.Board, 0, 2.6f, -5.92f, 0, 5.6f, 1.2f, "YOUR RUN", "", "", 0xFFFFFF, false);
        }

        /// <summary>Rewrites what every pad says. Cheap, so it simply runs a few times a second.</summary>
        private void Refresh()
        {
            for (int i = 0; i < 3; i++)
            {
                Pad p = Find("vote" + i);
                if (p == null) continue;
                p.Dots.Clear();
                for (int a = 0; a < Votes.Length; a++) if (Votes[a] == i) p.Dots.Add(Looks.Furs[Sim.Apes[a].Fur]);
                p.On = Votes.Length > 0 && Votes[0] == i;
                p.Off = Mode == Mode.Daily;
                p.Foot = Me.BestTimes[i] > 0 ? "BEST " + Clock(Me.BestTimes[i]) : "";
            }
            Pad sign = Find("sign");
            if (sign != null)
                sign.Title = _hatchOpen >= 0 ? "GO GO GO. INTO THE HOLE." : Mode == Mode.Daily && Phase == Phase.Lobby ? (VoteClock < 0 ? "DAILY: TOUCH ANY MAP TO START" : "DROPPING IN " + (int)Math.Ceiling(VoteClock)) :
                    VoteClock < 0 ? "TOUCH A MAP TO VOTE" : Phase == Phase.Shop && _cursePicked == "" ? "VOTE, THEN TAKE A CURSE   " + (int)Math.Ceiling(VoteClock) : "DROPPING IN " + (int)Math.Ceiling(VoteClock);

            if (Phase == Phase.Shop) RefreshShop(); else RefreshLobby();
        }

        private void RefreshShop()
        {
            string left = VoteClock > 0 ? "   " + (int)Math.Ceiling(VoteClock) : "";
            Find("upsign").Title = "BUY SOMETHING NICE" + left; Find("cursesign").Title = (_cursePicked == "" ? "TAKE ONE. YOU HAVE TO." : "NO TAKING IT BACK.") + left;
            for (int i = 0; i < _offer.Count; i++)
            {
                Pad p = Find("up" + i); bool sold = _sold.Contains(_offer[i].Id);
                p.On = sold; p.Off = !sold && Sim.Scrap < _offer[i].Cost;
                int have = Shop.Count(Upgrades, _offer[i].Id);
                p.Foot = sold ? "SOLD" : _offer[i].Cost + " SCRAP" + (have > 0 ? "   (HAVE " + have + ")" : "");
            }
            for (int i = 0; i < _curses.Count; i++)
            {
                Pad p = Find("curse" + i);
                p.On = _cursePicked == _curses[i].Id; p.Off = _cursePicked != "" && !p.On; p.Foot = p.On ? "YOURS NOW" : "TOUCH TO TAKE";
            }
            Find("wallet").Title = Sim.Scrap + " SCRAP"; Find("wallet").Body = "What you do not spend is banked when the run ends.";
            Find("ready").On = _ready; Find("ready").Off = _cursePicked == "";
            var b = new StringBuilder();
            b.Append("STAGE ").Append(Round).Append(" CLEAR.   LIVES LEFT: ").Append(_spares).Append('\n');
            Names(b, "UPGRADES: ", Upgrades, id => Shop.UpgradeOf(id)?.Name); Names(b, "CURSES: ", Curses, id => Shop.CurseOf(id)?.Name);
            Find("deck").Body = b.ToString();
        }

        private static void Names(StringBuilder b, string head, System.Collections.Generic.List<string> ids, Func<string, string> name)
        {
            b.Append(head);
            if (ids.Count == 0) b.Append("none");
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids.IndexOf(ids[i]) != i) continue;
                int n = Shop.Count(ids, ids[i]);
                if (i > 0) b.Append(", ");
                b.Append(name(ids[i]));
                if (n > 1) b.Append(" x").Append(n);
            }
            b.Append('\n');
        }

        private void RefreshLobby()
        {
            for (int i = 0; i < 4; i++) Find("mode" + i).On = (int)Mode == i;
            Find("mode0").Foot = Me.BestRounds > 0 ? "BEST: STAGE " + Me.BestRounds : ""; Find("mode1").Foot = "WINS: " + Me.LapWins; Find("mode2").Foot = "WINS: " + Me.HuntWins;
            Find("mode3").Foot = Me.DailyDay == Today ? "TODAY: " + Clock(Me.DailyBest) : "NOT RUN TODAY";

            Pad lv = Find("levels");
            lv.Title = "BUY LEVELS";
            lv.Body = "LEVEL " + Me.Level + (Me.Level >= Profile.MaxLevel ? " (MAX)" : "     " + Me.Xp + " / " + Profile.CostOf(Me.Level) + " XP") + "\n" + Me.Scrap + " SCRAP BANKED   (1 SCRAP = 1 XP)";
            lv.Foot = "NEXT  " + Looks.NextUnlock(Me.Level);
            Find("buy100").Off = Me.Scrap < 1 || Me.ToNext == 0; Find("buynext").Off = Me.Scrap < Me.ToNext || Me.ToNext == 0; Find("buyall").Off = Me.Scrap < 1 || Me.ToNext == 0;
            Find("buynext").Body = Me.ToNext > 0 ? Me.ToNext + " SCRAP" : "";

            var list = Servers.List(_serverPage, _time);
            for (int i = 0; i < 5; i++)
            {
                Pad p = Find("server" + i); ServerInfo s = list[i];
                p.On = s.Name == Server.Name; p.Off = s.Players >= s.Max && !p.On;
                // Count who is really here, not what the made-up list says.
                if (p.On) { s.Players = 0; foreach (Ape x in Sim.Apes) if (!x.IsDummy) s.Players++; }
                p.Title = s.Name; p.Body = Servers.ModeNames[(int)s.Mode] + "   " + s.Players + "/" + s.Max + "   " + s.Ping + " MS";
                p.Foot = p.On ? "HERE" : p.Off ? "FULL" : "JOIN";
            }

            Pad qs = Find("quests");
            qs.Body = "STREAK " + Me.Streak + (Me.Streak > 0 ? "   (+" + Math.Min(100, Me.Streak * 10) + "% PAY)" : "   DO ALL 3 TO START ONE");
            for (int i = 0; i < Quests.PerDay; i++)
            {
                Pad p = Find("quest" + i); Quest q = Quests.Of(Me.QuestDay, i);
                p.Title = q.Text; p.Body = Me.QuestCount[i] + " / " + q.Goal; p.On = Quests.Ready(Me, i); p.Off = Me.QuestPaid[i];
                p.Foot = p.Off ? "DONE" : p.On ? "TOUCH: +" + q.Pay : q.Pay + " SCRAP";
            }

            for (int i = 0; i < Looks.Furs.Length; i++) Find("fur" + i).On = Me.Fur == i;
            for (int i = 0; i < Looks.Hats.Length; i++)
            {
                Pad p = Find("hat" + i); HatInfo h = Looks.Hats[i];
                Tagged(p, h, Me.Hat == i, Me.Owns(i));
            }
            for (int i = 0; i < Looks.Outfits.Length; i++) Tagged(Find("outfit" + i), Looks.Outfits[i], Me.Outfit == i, Me.OwnsOutfit(i));
            void Tagged(Pad p, HatInfo h, bool on, bool owned)
            {
                p.On = on; p.Off = !owned && (Me.Level < h.Level || Me.Scrap < h.Cost);
                p.Foot = on ? "ON" : owned ? "WEAR" : Me.Level < h.Level ? "LEVEL " + h.Level : h.Cost + " SCRAP";
            }
            Find("keys").Title = Me.Name;
            for (int i = 0; i < 3; i++) { Pad p = Find("class" + i); p.On = (int)Me.Class == i; p.Off = Me.Level < Looks.ClassLevel[i]; p.Foot = p.On ? "YOU" : p.Off ? "LEVEL " + Looks.ClassLevel[i] : "PICK"; }

            Find("turn").Title = Me.SnapTurn == 0 ? "TURN: SMOOTH" : "TURN: SNAP " + Me.SnapTurn;
            Find("gore").Title = Me.Gore == 0 ? "GORE: RED" : Me.Gore == 1 ? "GORE: CONFETTI" : "GORE: OFF";
            Find("vig").Title = Me.Vignette ? "TUNNEL VISION: ON" : "TUNNEL VISION: OFF";
            Find("mic").Title = !Me.Mic ? "TALKING MOUTH: OFF" : MicNote == "" ? "TALKING MOUTH: ON" : "MOUTH: " + MicNote; Find("mic").Off = Me.Mic && MicNote != "";
            Find("vol").Title = "VOLUME: " + (int)Math.Round(Me.Volume * 100);

            var b = new StringBuilder();
            for (int i = 0; i < Sim.Apes.Count; i++) if (!Sim.Apes[i].IsDummy) b.Append("LV ").Append(Sim.Apes[i].Level).Append("   ").Append(Sim.Apes[i].Name).Append(i == 0 ? "  (YOU)\n" : "\n");
            Find("records").Body = b.ToString();
            Find("run").Body = _lastRun;

            Find("servers").Body = Boxed ? "PENALTY BOX UNTIL TOMORROW" : "";
            for (int i = 0; i < Rooms.Gongs.Length; i++) { Pad p = Find("gong" + i); p.On = i == GongNext; p.Off = i != GongNext && i != 0; p.Body = i != 0 ? "" : GongTime >= 0 && GongNext == 0 ? "FINISH" : "HIT TO START"; }
            b.Clear(); GongBoard(b); Find("gongs").Body = b.ToString(); Find("gongs").Title = GongTime >= 0 ? "GONG RUN   " + Clock(GongTime) : "GONG RUN";
            int paid = Me.DunkDay >= Today ? Me.DunksPaid : 0;
            Find("court").Body = "Rip a practice ape. Throw the bits in.\nIN A ROW  " + DunkRun + "     BEST  " + Me.DunkBest + "     EVER  " + Me.Dunks;
            Find("court").Foot = paid < PaidDunks ? "NEXT " + (PaidDunks - paid) + " TODAY PAY " + DunkPay + " SCRAP EACH" : "NO MORE PAY TODAY. JUST GLORY.";
        }

        // ---------------------------------------------------------------- touching

        private void TouchPads(float dt)
        {
            if (_padWait > 0) _padWait -= dt;
            Ape me = Sim.Me;
            Pad hit = null;
            foreach (Pad p in Pads)
            {
                if (p.Flash > 0) p.Flash -= dt;
                if (p.Kind == PadKind.Keys)
                {
                    // Each finger types on its own, and has to come off the keys before it can type again.
                    bool l = me.Alive && me.LeftArm && p.Hit(me.HandL), r = me.Alive && me.RightArm && p.Hit(me.HandR);
                    if (l && !p.InsideL) Type(p.KeyUnder(me.HandL)); if (r && !p.InsideR) Type(p.KeyUnder(me.HandR));
                    p.InsideL = l; p.InsideR = r; continue;
                }
                bool inside = p.Touchable && me.Alive && (me.LeftArm && p.Hit(me.HandL) || me.RightArm && p.Hit(me.HandR));
                if (inside && !p.Inside && _padWait <= 0 && hit == null) hit = p;
                p.Inside = inside;
            }
            if (hit != null) Press(hit.Id);
        }

        private static int Num(string id, string head) => id.StartsWith(head, StringComparison.Ordinal) && int.TryParse(id.Substring(head.Length), out int n) ? n : -1;

        /// <summary>Does whatever a pad does. Touching one calls this; so do the tests.</summary>
        public void Press(string id)
        {
            Pad p = Find(id);
            if (p == null || !p.Touchable) return;
            _padWait = 0.22f; p.Flash = 0.25f;
            bool ok = true; int n;
            if ((n = Num(id, "vote")) >= 0) Vote(0, n);
            else if ((n = Num(id, "mode")) >= 0) { if (_hatchOpen < 0) { Mode = (Mode)n; } }
            else if (id == "buy100") ok = Buy(100);
            else if (id == "buynext") ok = Me.Scrap >= Me.ToNext && Buy(Me.ToNext);
            else if (id == "buyall") ok = Buy(Me.Scrap);
            else if ((n = Num(id, "server")) >= 0) { ok = !p.Off; if (ok && !p.On) { JoinServer(Servers.List(_serverPage, _time)[n]); return; } }
            else if (id == "more") _serverPage = (_serverPage + 1) % 4;
            else if ((n = Num(id, "quest")) >= 0) { int pay = Quests.Claim(Me, n); ok = pay > 0; if (ok) { Say("+" + pay + " SCRAP", 2f); Tell(EvKind.Buy, p.Pos, 0); } }
            else if ((n = Num(id, "fur")) >= 0) { Me.Fur = n; Sim.Me.Fur = n; }
            else if ((n = Num(id, "hat")) >= 0) ok = Wear(n);
            else if ((n = Num(id, "outfit")) >= 0) ok = Dress(n);
            else if (id == "mic") { Me.Mic = !Me.Mic; MicNote = ""; }
            else if ((n = Num(id, "class")) >= 0) { ok = Me.Level >= Looks.ClassLevel[n]; if (ok) { Me.Class = (ApeClass)n; Sim.Me.Class = Me.Class; } }
            else if ((n = Num(id, "gong")) >= 0) ok = HitGong(n);
            else if (id == "turn") Me.SnapTurn = Me.SnapTurn == 0 ? 30 : Me.SnapTurn == 30 ? 45 : Me.SnapTurn == 45 ? 60 : 0;
            else if (id == "gore") Me.Gore = (Me.Gore + 1) % 3;
            else if (id == "vig") Me.Vignette = !Me.Vignette;
            else if (id == "vol") Me.Volume = Me.Volume >= 0.99f ? 0f : Math.Min(1f, (float)Math.Round(Me.Volume * 5 + 1) / 5f);
            else if ((n = Num(id, "up")) >= 0) ok = BuyUpgrade(n);
            else if ((n = Num(id, "curse")) >= 0) { ok = _cursePicked == ""; if (ok) PickCurse(n); }
            else if (id == "ready") { ok = _cursePicked != ""; if (ok) { _ready = true; if (VoteClock > 4f) VoteClock = 4f; } }
            if (p.Kind == PadKind.Gong && ok) { Refresh(); return; }
            Tell(ok ? EvKind.Press : EvKind.Deny, p.Pos, 0);
            Refresh();
        }

        private bool Buy(int amount)
        {
            if (Me.Scrap <= 0 || Me.ToNext == 0) return false;
            int ups = Me.BuyXp(amount);
            Tell(EvKind.Buy, Sim.Me.Head, 0);
            if (ups > 0) { Sim.Me.Level = Me.Level; Tell(EvKind.LevelUp, Sim.Me.Head, 0, Me.Level); Say("LEVEL " + Me.Level, 3f); }
            return true;
        }

        private bool Wear(int hat)
        {
            HatInfo h = Looks.Hats[hat];
            if (!Me.Owns(hat))
            {
                if (Me.Level < h.Level || !Me.Spend(h.Cost)) return false;
                Me.Hats |= 1L << hat;
                Tell(EvKind.Unlock, Sim.Me.Head, 0, hat);
            }
            Me.Hat = hat; Sim.Me.Hat = hat;
            return true;
        }

        private bool Dress(int outfit)
        {
            OutfitInfo h = Looks.Outfits[outfit];
            if (!Me.OwnsOutfit(outfit))
            {
                if (Me.Level < h.Level || !Me.Spend(h.Cost)) return false;
                Me.Outfits |= 1L << outfit;
                Tell(EvKind.Unlock, Sim.Me.Head, 0, outfit);
            }
            Me.Outfit = outfit; Sim.Me.Outfit = outfit;
            return true;
        }

        /// <summary>Why the mouth is not listening, if it is not. The client fills this in.</summary>
        public string MicNote = "";

        /// <summary>One key of the board next to the mirror. The name over your head changes with every letter.</summary>
        public void Type(char key)
        {
            Pad p = Find("keys"); if (p == null || key == '\0') return;
            string s = Me.Name; bool ok = true;
            // Nobody wants to rub out the name they never chose.
            bool fresh = s == Profile.NoName && !_typed;
            if (key == '<') { ok = !fresh; if (ok) s = s.Substring(0, s.Length - 1); }
            else if (fresh) { ok = key != ' '; if (ok) s = key.ToString(); }
            else if (s.Length >= Profile.NameMax || key == ' ' && s.EndsWith(" ")) ok = false;
            else s += key;
            _typed = s.Length > 0 && (ok || !fresh); if (s.Trim() == "") s = Profile.NoName;
            Me.Name = s; Sim.Me.Name = s.TrimEnd(); p.Body = key.ToString(); p.Flash = 0.25f;
            Tell(ok ? EvKind.Press : EvKind.Deny, p.KeySpot(key), 0); Refresh();
        }
        private bool _typed;

        private bool BuyUpgrade(int i)
        {
            Upgrade u = _offer[i];
            if (_sold.Contains(u.Id) || Sim.Scrap < u.Cost) return false;
            Sim.Scrap -= u.Cost; _sold.Add(u.Id); Upgrades.Add(u.Id);
            if (u.Id == "spare") _spares++;
            Tell(EvKind.Buy, Sim.Me.Head, 0);
            return true;
        }

        private void PickCurse(int i)
        {
            _cursePicked = _curses[i].Id;
            Curses.Add(_cursePicked);
            Say(_curses[i].Name, 3f);
        }

        /// <summary>Walks into another public server. For now that means a different set of bots.</summary>
        public void JoinServer(ServerInfo s)
        {
            if (Boxed) { Say("PENALTY BOX UNTIL TOMORROW", 3f); Tell(EvKind.Deny, Sim.Me.Head, 0); return; }
            Server = s; Mode = s.Mode;
            Say("JOINED " + s.Name, 3f);
            GoLobby();
        }
    }
}
