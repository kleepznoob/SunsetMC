using System;

namespace Zurbax.Core
{
    /// <summary>
    /// The things worth grinding for: gold skulls, furs you can only get by ripping, a rank, stars and golden monster arms.
    /// Nothing here can be bought, and nothing counts with owner powers on, in the penalty box or in a run the referee threw out.
    /// </summary>
    public sealed partial class Game
    {
        /// <summary>Skulls picked up in this run. They are yours when it ends, however it ends, unless the referee ends it.</summary>
        private int _skulls, _extra;
        private float _starSure;
        private Ladder.Tab _top; private int _topMap;

        private bool Counts => !Helped && !Boxed && !_voided;

        private void ShowOff(Ape a) { a.Rank = Me.Rank; a.Stars = Me.Stars; a.Gold = Me.GoldArms(Me.Monster); }

        /// <summary>Skulls you already have are not there any more.</summary>
        private void HideFound()
        {
            _skulls = 0; if (Mode == Mode.Monster) return;
            for (int i = 0; i < Sim.Taken.Length; i++) { Spot s = Sim.Map.Spots[i]; if (s.Kind == SpotKind.Skull && Me.HasSkull(Stage, s.Variant)) Sim.Taken[i] = true; }
        }

        private void FoundSkull(int i)
        {
            if (!Counts) { Say("GOLD SKULL. IT DOES NOT COUNT", 3f); return; }
            _skulls |= Profile.SkullBit(Stage, i);
            Say("GOLD SKULL   " + Bits((Me.Skulls | _skulls) >> (Stage * Profile.MapSkulls) & (1 << Profile.MapSkulls) - 1) + " OF " + Profile.MapSkulls + "\nYOURS WHEN THE RUN ENDS", 4f);
        }

        private static int Bits(int v) { int n = 0; for (; v != 0; v &= v - 1) n++; return n; }

        private void KeepSkulls()
        {
            int fresh = _skulls & ~Me.Skulls; _skulls = 0; if (fresh == 0 || !Counts) return;
            Me.AddSkulls(fresh); int pay = Bits(fresh) * SkullPay; if (Me.SkullsOn(Stage) == Profile.MapSkulls) pay += MapPay; Me.AddScrap(pay);
            if (Me.Owns(Looks.SkullHat)) { Me.Hat = Sim.Me.Hat = Looks.SkullHat; Tell(EvKind.Unlock, Sim.Me.Head, 0, Looks.SkullHat); Say("ALL 15 SKULLS. NOW WEAR ONE.", 7f); }
        }

        public const int SkullPay = 100, MapPay = 500;

        /// <summary>Every rip can turn your fur into something nobody can buy. Stars make it a bit more likely.</summary>
        internal void RollFur()
        {
            if (!Counts) return;
            for (int k = Looks.RareOdds.Length - 1; k >= 0; k--)
            {
                if (!_rng.Chance((1 + Me.Stars * 0.1f) / Looks.RareOdds[k])) continue;
                GiveRare(k); return;
            }
        }

        internal void GiveRare(int k)
        {
            string name = Looks.FurNames[Looks.Common + k];
            if (Me.HasRare(k)) { Me.AddScrap(Looks.RareOdds[k]); Say(name + " FUR AGAIN.  +" + Looks.RareOdds[k] + " SCRAP", 5f); return; }
            Me.AddRare(k); Me.Fur = Sim.Me.Fur = Looks.Common + k;
            Say(name + " FUR.  1 IN " + Looks.RareOdds[k] + "\nEVERYBODY CAN SEE IT.", 8f); Tell(EvKind.Rare, Sim.Me.Head, 0, k);
        }

        /// <summary>Banks scrap from a finished game, with a little on top for every star.</summary>
        private void Bank(int n) { _extra = n * Me.Stars / 10; Me.AddScrap(n + _extra); }

        /// <summary>The last thing a finished game does: ranks, kills, and what the board in the lobby says about it.</summary>
        private void Glorify(Ape me)
        {
            if (_extra > 0) { _lastRun += "\n+" + _extra + " more for your stars."; _extra = 0; }
            if (!Counts) return;
            if (Mode == Mode.Monster && me.IsBeast)
            {
                bool had = Me.GoldArms(Me.Monster); Me.MonsterKills[Me.Monster] += Sim.Kills;
                if (!had && Me.GoldArms(Me.Monster)) { Say(Sim.FoeNames[Me.Monster] + " HAS GOLD ARMS NOW.", 7f); Tell(EvKind.Unlock, Sim.Me.Head, 0, 0); }
            }
            int c = Ladder.Change(Mode == Mode.Monster && !me.IsBeast ? Mode.Hunt : Mode, Sim.Won, Sim.Won ? 1 : me.Place, Sim.Kills, Me.Rank); if (c == 0) return;
            int was = Ladder.TierOf(Me.Rank); c = Me.AddRank(c); int now = Ladder.TierOf(Me.Rank); string what = "RANK " + (c >= 0 ? "+" : "") + c + "   " + Me.Rank + " " + Ladder.Tiers[now];
            _lastRun += "\n" + what; Banner += "\n" + what; BannerTime = Math.Max(BannerTime, 5f); if (now > was) Tell(EvKind.RankUp, Sim.Me.Head, 0, now);
        }

        /// <summary>Hands in thirty levels for a star. It asks twice, because the levels are really gone.</summary>
        private bool TurnIn()
        {
            if (!Me.CanStar) return false;
            if (_time >= _starSure) { _starSure = (float)_time + 5f; Say("BACK TO LEVEL 1. TOUCH IT AGAIN IF YOU MEAN IT.", 4f); return true; }
            _starSure = 0; Me.AddStar(); Sim.Me.Level = Me.Level; Sim.Me.Class = Me.Class; ShowOff(Sim.Me);
            Say("STAR " + Me.Stars + ".  +" + Me.Stars * 10 + "% SCRAP AND LUCK, FOR GOOD.", 6f); Tell(EvKind.Star, Sim.Me.Head, 0, Me.Stars); return true;
        }

        private void RefreshGlory()
        {
            ShowOff(Sim.Me);
            Pad star = Find("star"); star.Off = !Me.CanStar; star.On = _time < _starSure;
            star.Title = Me.Stars >= Profile.MaxStars ? "TEN STARS. THERE ARE NO MORE." : star.On ? "TOUCH AGAIN TO GO BACK TO LEVEL 1" : Me.CanStar ? "TURN 30 LEVELS INTO STAR " + (Me.Stars + 1) : "LEVEL " + Profile.StarLevel + " BUYS STAR " + (Me.Stars + 1);
            Pad top = Find("records"); top.Title = _top == Ladder.Tab.Rank ? "TOP 10 RANK" : _top == Ladder.Tab.Kills ? "TOP 10 KILLS" : Themes.All[_topMap].Name;
            top.Body = Ladder.Board(_top, _topMap, Me, Today); top.Foot = "THE OTHERS ARE BOTS";
            for (int i = 0; i < 3; i++) Find("top" + i).On = (int)_top == i;
        }

        private void PickTop(int i) { if (_top == Ladder.Tab.Time && i == 1) _topMap = (_topMap + 1) % 3; _top = (Ladder.Tab)i; }
    }
}
