using System;
using System.Collections.Generic;

namespace Zurbax.Core
{
    /// <summary>
    /// What happens when the referee catches somebody. A run with a foul in it is thrown out: no scrap, no records, no
    /// quests. Three in a day and you sit in the penalty box until tomorrow.
    /// </summary>
    public sealed partial class Game
    {
        public const int StrikesOut = 3;
        private const string BoxName = "PENALTY BOX";

        /// <summary>The one watching the player. Tests read it to make sure honest play never even looks odd.</summary>
        public readonly Referee Ref = new Referee();
        /// <summary>What the player was thrown out for since the game started, newest first.</summary>
        public readonly List<string> FairLog = new List<string>();
        private readonly ClockWatch _clock = new ClockWatch();
        private float _audit;
        private Foul _thrown;

        public bool Boxed => Me.Strikes >= StrikesOut && Me.StrikeDay >= Today;

        /// <summary>Call once a frame with the frame time and a clock the game does not control, in seconds.</summary>
        public void CheckClock(float dt, double wall) { if (_clock.Tick(dt, wall)) { Ref.Suspect(Foul.Clock, 1f); _clock.Forgive(); } }

        /// <summary>Runs after every step of the room, while its events are still there to read.</summary>
        private void Judge(float dt)
        {
            if (_voided) return;
            if (!Helped) Ref.Watch(Sim, Sim.Me, dt); else Ref.Clear();
            _audit -= dt;
            if (_audit <= 0)
            {
                _audit = 1f;
                if (!Me.Honest || !Sim.Honest) { Me.Balance(); Sim.Scrap = 0; Ref.Suspect(Foul.Edited, 1f); }
            }
            if (Ref.Out != Foul.None) ThrowOut(Ref.Out);
        }

        /// <summary>Rank points that being caught costs.</summary>
        public const int CaughtRank = 100;

        private void ThrowOut(Foul f)
        {
            Ref.Clear();
            if (Me.StrikeDay < Today) { Me.StrikeDay = Today; Me.Strikes = 0; }
            Me.Strikes++; Me.ThrownOut++; Me.AddRank(-CaughtRank); _skulls = 0;
            FairLog.Insert(0, Referee.Names[(int)f]);
            Tell(EvKind.Foul, Sim.Me.Head, 0, (int)f);
            string left = Boxed ? "PENALTY BOX UNTIL TOMORROW" : "STRIKE " + Me.Strikes + " OF " + StrikesOut;
            Say("THE REF SAW THAT. " + Referee.Names[(int)f] + ".  " + left, 6f);
            if (Phase == Phase.Lobby)
            {
                StopGongs(); Sim.Place(Sim.Me, Sim.Map.Spawn, Sim.Map.SpawnYaw);
                if (Boxed && Server.Name != BoxName) _thrown = f;
                return;
            }
            _lastRun = "Run thrown out: " + Referee.Names[(int)f].ToLowerInvariant() + ".\nNo scrap, no records.\n" + left + ".";
            if (Phase == Phase.Shop) { _thrown = f; return; }
            // Ends the stage without ever working out what it was worth.
            _voided = true; _over = 0; Sim.Won = false; Sim.Over = true; Sim.OverCause = Cause.Cheat;
        }

        private bool _voided;

        /// <summary>Goes back to the lobby once nothing is half way through a step.</summary>
        private bool SentOff()
        {
            if (_thrown == Foul.None) return false;
            _thrown = Foul.None; GoLobby(); return true;
        }

        private static ServerInfo Box => new ServerInfo { Name = BoxName, Mode = Mode.DiveRun, Players = 3, Max = Servers.Max, Ping = 999 };
    }
}
