using System;
using System.Numerics;
using System.Text;

namespace RipDive.Core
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

        private void VoteWall(float z, float gap, float w, float h, float y)
        {
            for (int i = 0; i < 3; i++)
                Add("vote" + i, PadKind.Poster, (i - 1) * gap, y, z, 180, w, h, Themes.All[i].Name, Themes.All[i].Tagline, "map_" + Themes.All[i].Id, Themes.All[i].Accent);
            Add("sign", PadKind.Board, 0, y + h * 0.5f + 0.42f, z, 180, gap * 3f, 0.52f, "", "", "", 0xFFFFFF, false);
        }

        private void LobbyPads()
        {
            VoteWall(10.84f, 2.75f, 2.4f, 2.15f, 1.4f);

            // Left wall: what to play, then levels.
            string[] text =
            {
                "Beat the clock to the shop. Buy upgrades, take a curse, go again.",
                "3 laps, 6 apes. The slowest get cut and the track falls apart.",
                "One ape is the beast. Grab a limb and pull.",
                "Same 3 stages and curses for everyone today. One clock."
            };
            for (int i = 0; i < 4; i++) Add("mode" + i, PadKind.Card, -8.93f, 1.35f, 6.6f - i * 1.72f, 90, 1.6f, 1.5f, Servers.ModeNames[i], text[i], "mode_" + i, new[] { 0x3FA9F5, 0xFF8A2B, 0xE23B3B, 0xFFC21A }[i]);

            Add("levels", PadKind.Board, -8.93f, 1.95f, -2.5f, 90, 3.0f, 1.3f, "BUY LEVELS", "", "", 0xFFC21A, false);
            Add("buy100", PadKind.Button, -8.93f, 0.95f, -1.5f, 90, 0.92f, 0.5f, "+100 XP", "", "", 0x3FA9F5);
            Add("buynext", PadKind.Button, -8.93f, 0.95f, -2.5f, 90, 0.92f, 0.5f, "NEXT LEVEL", "", "", 0x5DBB3F);
            Add("buyall", PadKind.Button, -8.93f, 0.95f, -3.5f, 90, 0.92f, 0.5f, "SPEND ALL", "", "", 0xE23B3B);

            // Right wall: public servers, quests, records.
            Add("servers", PadKind.Board, 8.93f, 2.5f, 1.6f, -90, 3.4f, 0.5f, "PUBLIC SERVERS", "", "", 0x3FA9F5, false);
            for (int i = 0; i < 5; i++) Add("server" + i, PadKind.Button, 8.93f, 2.08f - i * 0.33f, 1.6f, -90, 3.4f, 0.29f, "", "", "", 0x23272F);
            Add("more", PadKind.Button, 8.93f, 0.42f, 0.7f, -90, 1.5f, 0.3f, "MORE", "", "", 0x3FA9F5);
            Add("testnote", PadKind.Board, 8.93f, 0.42f, 2.4f, -90, 1.8f, 0.3f, "", "TEST SERVERS: THE OTHER APES ARE BOTS", "", 0x8C929C, false);
            Add("quests", PadKind.Board, 8.93f, 2.35f, -2.4f, -90, 3.4f, 0.6f, "DAILY QUESTS", "", "", 0xFFC21A, false);
            for (int i = 0; i < Quests.PerDay; i++) Add("quest" + i, PadKind.Button, 8.93f, 1.78f - i * 0.5f, -2.4f, -90, 3.4f, 0.44f, "", "", "", 0x23272F);

            // Back wall: wardrobe on the left, classes in the middle, settings on the right.
            for (int i = 0; i < Looks.Furs.Length; i++) Add("fur" + i, PadKind.Swatch, -5.9f + (i % 5) * 0.4f, 1.0f - (i / 5) * 0.4f, -8.93f, 0, 0.36f, 0.36f, "", "", "", Looks.Furs[i]);
            Add("furs", PadKind.Board, -5.1f, 1.42f, -8.93f, 0, 2.0f, 0.3f, "FUR (FREE)", "", "", 0xFFFFFF, false);
            for (int i = 0; i < Looks.Hats.Length; i++) Add("hat" + i, PadKind.Card, -1.75f + (i % 3) * 0.84f, 1.95f - (i / 3) * 0.66f, -8.93f, 0, 0.8f, 0.62f, Looks.Hats[i].Name, "", "hat_" + Looks.Hats[i].Id, 0xFF7AB8);
            for (int i = 0; i < 3; i++) Add("class" + i, PadKind.Card, 1.55f + i * 1.12f, 1.35f, -8.93f, 0, 1.06f, 1.5f, Looks.ClassNames[i], Looks.ClassText[i], "class_" + i, new[] { 0x3FA9F5, 0xE23B3B, 0x8E5BE0 }[i]);
            Add("turn", PadKind.Button, 5.55f, 1.75f, -8.93f, 0, 1.3f, 0.36f, "", "", "", 0x4A505C); Add("gore", PadKind.Button, 5.55f, 1.33f, -8.93f, 0, 1.3f, 0.36f, "", "", "", 0x4A505C);
            Add("vig", PadKind.Button, 5.55f, 0.91f, -8.93f, 0, 1.3f, 0.36f, "", "", "", 0x4A505C); Add("vol", PadKind.Button, 5.55f, 0.49f, -8.93f, 0, 1.3f, 0.36f, "", "", "", 0x4A505C);

            Add("records", PadKind.Board, 8.93f, 1.5f, 5.4f, -90, 2.6f, 2.2f, "THIS LOBBY", "", "", 0xFFFFFF, false);
            Add("run", PadKind.Board, 0, 1.0f, -4.45f, 0, 2.5f, 0.42f, "", "", "", 0xFFFFFF, false);
        }

        private void ShopPads()
        {
            VoteWall(6.84f, 2.6f, 2.25f, 2.0f, 1.35f);
            for (int i = 0; i < _offer.Count; i++) Add("up" + i, PadKind.Card, -6.84f, 1.35f, 3.2f - i * 1.95f, 90, 1.75f, 1.7f, _offer[i].Name, _offer[i].Text, "up_" + _offer[i].Id, 0x5DBB3F);
            Add("upsign", PadKind.Board, -6.84f, 2.55f, 0.25f, 90, 5.0f, 0.45f, "BUY SOMETHING NICE", "", "", 0x5DBB3F, false);
            for (int i = 0; i < _curses.Count; i++) Add("curse" + i, PadKind.Card, 6.84f, 1.35f, -1.75f + i * 1.95f, -90, 1.75f, 1.7f, _curses[i].Name, _curses[i].Text, _curses[i].Foe != Foe.Count ? "foe_" + (int)_curses[i].Foe : "curse_" + _curses[i].Id, 0xE23B3B);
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
                p.On = Me.Hat == i; p.Off = !Me.Owns(i) && (Me.Level < h.Level || Me.Scrap < h.Cost);
                p.Foot = p.On ? "ON" : Me.Owns(i) ? "WEAR" : Me.Level < h.Level ? "LEVEL " + h.Level : h.Cost + " SCRAP";
            }
            for (int i = 0; i < 3; i++) { Pad p = Find("class" + i); p.On = (int)Me.Class == i; p.Off = Me.Level < Looks.ClassLevel[i]; p.Foot = p.On ? "YOU" : p.Off ? "LEVEL " + Looks.ClassLevel[i] : "PICK"; }

            Find("turn").Title = Me.SnapTurn == 0 ? "TURN: SMOOTH" : "TURN: SNAP " + Me.SnapTurn;
            Find("gore").Title = Me.Gore == 0 ? "GORE: RED" : Me.Gore == 1 ? "GORE: CONFETTI" : "GORE: OFF";
            Find("vig").Title = Me.Vignette ? "TUNNEL VISION: ON" : "TUNNEL VISION: OFF";
            Find("vol").Title = "VOLUME: " + (int)Math.Round(Me.Volume * 100);

            var b = new StringBuilder();
            for (int i = 0; i < Sim.Apes.Count; i++) if (!Sim.Apes[i].IsDummy) b.Append("LV ").Append(Sim.Apes[i].Level).Append("   ").Append(Sim.Apes[i].Name).Append(i == 0 ? "  (YOU)\n" : "\n");
            Find("records").Body = b.ToString();
            Find("run").Title = ""; Find("run").Body = _lastRun;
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
            else if ((n = Num(id, "class")) >= 0) { ok = Me.Level >= Looks.ClassLevel[n]; if (ok) { Me.Class = (ApeClass)n; Sim.Me.Class = Me.Class; } }
            else if (id == "turn") Me.SnapTurn = Me.SnapTurn == 0 ? 30 : Me.SnapTurn == 30 ? 45 : Me.SnapTurn == 45 ? 60 : 0;
            else if (id == "gore") Me.Gore = (Me.Gore + 1) % 3;
            else if (id == "vig") Me.Vignette = !Me.Vignette;
            else if (id == "vol") Me.Volume = Me.Volume >= 0.99f ? 0f : Math.Min(1f, (float)Math.Round(Me.Volume * 5 + 1) / 5f);
            else if ((n = Num(id, "up")) >= 0) ok = BuyUpgrade(n);
            else if ((n = Num(id, "curse")) >= 0) { ok = _cursePicked == ""; if (ok) PickCurse(n); }
            else if (id == "ready") { ok = _cursePicked != ""; if (ok) { _ready = true; if (VoteClock > 4f) VoteClock = 4f; } }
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
                if (Me.Level < h.Level || Me.Scrap < h.Cost) return false;
                Me.Scrap -= h.Cost; Me.Hats |= 1L << hat;
                Tell(EvKind.Unlock, Sim.Me.Head, 0, hat);
            }
            Me.Hat = hat; Sim.Me.Hat = hat;
            return true;
        }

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
            Server = s; Mode = s.Mode;
            Say("JOINED " + s.Name, 3f);
            GoLobby();
        }
    }
}
