using System;
using System.Collections.Generic;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// The owner menu: a board that hangs in the air in front of you, in the lobby or in the middle of a stage. For now
    /// everybody else in the room is a bot, so it can do what it likes with them. With real servers the server has to
    /// check who is asking.
    /// </summary>
    public sealed partial class Game
    {
        private static readonly string[] OwnerPages = { "ME", "APES", "WORLD", "ENEMIES" };
        private static readonly float[] OwnerWide = { 0.19f, 0.24f, 0.28f, 0.37f };
        private const int OwnerRows = 14;
        private const float OwnerFar = 3.5f;

        public OwnerLock Owner = new OwnerLock();
        /// <summary>True in the Unity editor: with no password set, the hidden button simply opens.</summary>
        public bool OwnerFree;
        public readonly Powers Can = new Powers();
        public bool OwnerOpen { get; private set; }
        private int _ownerPage, _picked = -1;
        private bool _helped;

        /// <summary>Powers are on, or were used in this run. Nothing in it counts: no scrap, no records, no quests.</summary>
        public bool Helped => _helped || Can.Any;

        private bool EnterPassword()
        {
            if (Owner.Open) { ShowOwner(true); return true; }
            if (!Owner.Set || Owner.Busy || Owner.Waiting > 0 || _pass == "") return false;
            Owner.Try(_pass); _pass = ""; return true;
        }

        private void LockOwner() { ShowOwner(false); Can.Clear(); foreach (Ape a in Sim.Apes) a.Frozen = false; Owner.Shut(); }

        /// <summary>The button on the left hand. Does nothing at all for anybody else.</summary>
        public void ToggleOwner() { if (Owner.Open) { ShowOwner(!OwnerOpen); Tell(EvKind.Press, Sim.Me.Head, 0); } }

        private void ShowOwner(bool on)
        {
            if (on && Online) { Say("NOT WITH OTHERS IN THE ROOM", 2.5f); return; }
            OwnerOpen = on; if (on && Find("own") == null) OwnerPads();
            if (on) HangOwner(); RefreshOwner();
        }

        private void OwnerPads()
        {
            Add("own", PadKind.Screen, 0, 0, 0, 0, 1.4f, 1.24f, "", "", "", 0xE23B3B, false);
            for (int i = 0; i < OwnerPages.Length; i++) Add("ownp" + i, PadKind.Row, 0, 0, 0, 0, OwnerWide[i], 0.12f, OwnerPages[i], "", "", 0x3FA9F5).Letter = 0.0075f;
            Add("ownx", PadKind.Row, 0, 0, 0, 0, 0.13f, 0.12f, "X", "", "", 0xE23B3B).Letter = 0.0075f;
            for (int i = 0; i < OwnerRows; i++) Add("own" + i, PadKind.Row, 0, 0, 0, 0, 0.635f, 0.112f, "", "", "", 0x2C313D).Letter = 0.007f;
        }

        /// <summary>Hangs it up where you are looking, within reach.</summary>
        private void HangOwner()
        {
            Vector3 f = M.Norm(M.Flat(Sim.Me.Look), M.Forward), at = Sim.Me.Head + f * 0.85f; var w = new Wall(at.X, at.Z, M.YawOf(-f)); float y = at.Y - 0.08f;
            void Put(string id, float right, float up, float off) { Pad p = Find(id); p.Pos = w.On(right, y + up, off); p.Yaw = w.Yaw; }
            Put("own", 0, 0, 0); Put("ownx", 0.59f, 0.335f, 0.02f); float x = -0.655f;
            for (int i = 0; i < OwnerPages.Length; i++) { Put("ownp" + i, x + OwnerWide[i] * 0.5f, 0.335f, 0.02f); x += OwnerWide[i] + 0.0125f; }
            for (int i = 0; i < OwnerRows; i++) Put("own" + i, i % 2 == 0 ? -0.3375f : 0.3375f, 0.19f - i / 2 * 0.123f, 0.02f);
        }

        private void RefreshOwner()
        {
            Pad own = Find("own"); if (own == null) return;
            own.Hidden = Find("ownx").Hidden = !OwnerOpen; own.Title = "OWNER"; own.Body = "";
            for (int i = 0; i < OwnerPages.Length; i++) { Pad p = Find("ownp" + i); p.Hidden = !OwnerOpen; p.On = i == _ownerPage; }
            for (int i = 0; i < OwnerRows; i++) { Pad p = Find("own" + i); p.Title = Row(i, out bool on, out bool off); p.On = on; p.Off = off; p.Hidden = !OwnerOpen || p.Title == ""; }
        }

        private Ape Picked => _picked > 0 && _picked < Sim.Apes.Count && !Sim.Apes[_picked].Out && !Sim.Apes[_picked].IsDummy ? Sim.Apes[_picked] : null;

        /// <summary>The ape on row k of the list, skipping you, the practice ones and whoever is gone.</summary>
        private Ape Listed(int k) { for (int i = 1; i < Sim.Apes.Count; i++) if (!Sim.Apes[i].IsDummy && !Sim.Apes[i].Out && k-- == 0) return Sim.Apes[i]; return null; }

        private static readonly string[] MeRows = { "FLY", "FAST", "NEVER HURT", "HEAL ME", "+500 SCRAP" }, WorldRows = { "LOW GRAVITY", "STOP THE CLOCK", "LIGHTS OUT", "NO ENEMIES", "WIN THE STAGE", "BACK TO LOBBY" }, ApeRows = { "KICK", "FREEZE", "BRING HERE", "GO TO" };

        /// <summary>What a row says, or nothing when there is no such row.</summary>
        private string Row(int i, out bool on, out bool off)
        {
            on = off = false; bool stage = Phase == Phase.Stage && !Sim.Over;
            switch (_ownerPage)
            {
                case 0: if (i >= MeRows.Length) return ""; on = i == 0 ? Can.Fly : i == 1 ? Can.Fast : i == 2 && Can.NoHurt; off = i == 4 && Phase == Phase.Lobby; return MeRows[i];
                case 1:
                    if (i % 2 == 0) { Ape a = Listed(i / 2); on = a != null && a.Id == _picked; return a == null ? "" : a.Name; }
                    if (i / 2 >= ApeRows.Length) return ""; off = Picked == null; on = i == 3 && !off && Picked.Frozen; return ApeRows[i / 2];
                case 2: if (i >= WorldRows.Length) return ""; on = i == 0 ? Can.LowGravity : i == 1 ? Can.StopClock : i == 2 && Sim.Dark > 0; off = i == 5 ? Phase == Phase.Lobby : i > 2 && !stage; return WorldRows[i];
                default: if (i >= (int)Foe.Count) return ""; off = !stage; return Sim.FoeNames[i];
            }
        }

        /// <summary>A touch on the menu. "left" says the room is not the same one any more.</summary>
        private bool PressOwner(string id, out bool left)
        {
            left = false; int n;
            if (!OwnerOpen) return false;
            if (id == "ownx") { ShowOwner(false); return true; }
            if ((n = Num(id, "ownp")) >= 0) { _ownerPage = n; return true; }
            if ((n = Num(id, "own")) < 0 || Row(n, out _, out bool off) == "" || off) return false;
            if (_ownerPage == 1 && n % 2 == 0) { _picked = Listed(n / 2).Id; return true; }
            // In the lobby it is only the games that start again. A run is spoiled for good.
            if (Phase == Phase.Lobby) { StopGongs(); DunkRun = 0; } else { if (!Helped) Say("OWNER POWERS. THIS RUN DOES NOT COUNT ANY MORE.", 4f); _helped = true; }
            Ape a = Picked;
            switch (_ownerPage * 100 + n)
            {
                case 0: Can.Fly = !Can.Fly; Slow(); break;
                case 1: Can.Fast = !Can.Fast; Slow(); break;
                case 2: Can.NoHurt = !Can.NoHurt; break;
                case 3: Sim.Mend(Sim.Me); break;
                case 4: Sim.Scrap += 500; break;
                case 101: Sim.Kick(a); if (a.Id < Votes.Length) Votes[a.Id] = -1; if (a.Id < _botVoteAt.Length) _botVoteAt[a.Id] = 1e9f; _picked = -1; break;
                case 103: a.Frozen = !a.Frozen; break;
                case 105: Sim.Bring(a); break;
                case 107: Sim.GoTo(a); HangOwner(); break;
                case 200: Can.LowGravity = !Can.LowGravity; break;
                case 201: Can.StopClock = !Can.StopClock; break;
                case 202: Sim.LightsOut(); break;
                case 203: Sim.ClearFoes(); break;
                case 204: Sim.Win(); break;
                case 205: GoLobby(); left = true; break;
                default: Sim.Spawn((Foe)n); break;
            }
            return true;
        }

        /// <summary>Nobody keeps the speed of a power they switched off.</summary>
        private void Slow() { ApeMotor m = Sim.Me.Motor; m.Kick(M.ClampMag(m.Velocity, 5f)); }

        /// <summary>Walk off and it goes away.</summary>
        private void StepOwner(float dt)
        {
            Owner.Step(dt);
            if (OwnerOpen && (Find("own").Pos - Sim.Me.Head).Length() > OwnerFar) ShowOwner(false);
        }

        /// <summary>The end of a stage that was played with powers on: it carries on, but it is worth nothing.</summary>
        private void SettleHelped()
        {
            if (Sim.Won && Mode == Mode.DiveRun) { _spares = Sim.Spares; _carry = Sim.Scrap + 40; }
            else if (Sim.Won && Mode == Mode.Daily) { _spares = Sim.Spares; _carry = Sim.Scrap; }
            _lastRun = "Owner powers were on.\nThis run did not count."; Say(Sim.Won ? "STAGE CLEAR. IT DOES NOT COUNT" : "RUN OVER. IT DOES NOT COUNT", 3f);
        }
    }
}
