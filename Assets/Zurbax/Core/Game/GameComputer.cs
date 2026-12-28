using System;
using System.Numerics;

namespace Zurbax.Core
{
    /// <summary>
    /// The computer in the lobby. Buttons down its left side pick a page, the screen is touched to choose things and the
    /// keyboard on the desk types: a server's code, your name, or the password behind the button nobody mentions.
    /// </summary>
    public sealed partial class Game
    {
        public enum Page : byte { Server, Color, Name, Settings, Players, Owner }
        private static readonly string[] PageNames = { "SERVER", "COLOR", "NAME", "SETTINGS", "PLAYERS" };
        private static readonly string[] Knobs = { "turn", "gore", "vig", "vol", "music", "mic", "voice" };
        private const int PeerRows = 7;
        /// <summary>The last page and the last knob are only there when there can be other people.</summary>
        private int Tabs => Net != null ? 5 : 4;
        private int KnobCount => Net != null ? 7 : 6;

        /// <summary>What the screen shows.</summary>
        public Page Screen { get; private set; }
        private string _code = "", _pass = "";
        private bool _typed;

        /// <summary>Why the mouth is not listening, if it is not. The client fills this in.</summary>
        public string MicNote = "";
        /// <summary>How smoothly it runs, for the settings page. Also from the client.</summary>
        public string Speed = "";

        private void ComputerPads()
        {
            Wall s = Rooms.Screen;
            On(s, "pc", PadKind.Screen, 0.2f, 1.24f, 1.62f, 1.06f, "", "", "", 0xFFC21A, false, 0.03f);
            float high = Net != null ? 0.17f : 0.21f, gap = Net != null ? 0.212f : 0.263f;
            for (int i = 0; i < Tabs; i++) On(s, "tab" + i, PadKind.Row, -0.885f, 1.635f + (0.21f - high) / 2 - i * gap, 0.43f, high, PageNames[i], "", "", new[] { 0x3FA9F5, 0xFF7AB8, 0x5DBB3F, 0xFFC21A, 0x8E6BFF }[i], true, 0.03f).Letter = 0.008f;
            On(s, "join", PadKind.Row, -0.17f, 0.82f, 0.72f, 0.15f, "JOIN CODE", "", "", 0x5DBB3F, true, 0.045f).Letter = 0.0086f; On(s, "random", PadKind.Row, 0.57f, 0.82f, 0.72f, 0.15f, "RANDOM SERVER", "", "", 0x3FA9F5, true, 0.045f).Letter = 0.0086f;
            for (int i = 0; i < Looks.Furs.Length; i++) On(s, "fur" + i, PadKind.Swatch, 0.2f + (i % 7 - (i < Looks.Common ? 3 : 1.5f)) * (i < Looks.Common ? 0.212f : 0.36f), 1.33f - i / 7 * 0.18f, i < Looks.Common ? 0.19f : 0.34f, 0.155f, "", "", "", Looks.Furs[i], true, 0.045f);
            float row = Net != null ? 0.118f : 0.138f; for (int i = 0; i < KnobCount; i++) On(s, Knobs[i], PadKind.Row, 0.2f, 1.505f - i * row, 1.46f, row - 0.018f, "", "", "", 0x2C313D, true, 0.045f);
            if (Net != null) for (int i = 0; i < PeerRows; i++) On(s, "peer" + i, PadKind.Row, 0.2f, 1.505f - i * row, 1.46f, row - 0.018f, "", "", "", 0x2C313D, true, 0.045f);
            On(s, "enter", PadKind.Row, -0.17f, 0.82f, 0.72f, 0.15f, "OPEN", "", "", 0x5DBB3F, true, 0.045f); On(s, "lock", PadKind.Row, 0.57f, 0.82f, 0.72f, 0.15f, "LOCK", "", "", 0xE23B3B, true, 0.045f);
            Pad k = Add("keys", PadKind.Keys, Rooms.KeysAt.X, Rooms.KeysAt.Y, Rooms.KeysAt.Z, s.Yaw, Rooms.KeysWide, Rooms.KeysHigh, "", "", "", 0xFFC21A); k.Tilt = Rooms.KeysTilt;
            On(Rooms.Button, "button", PadKind.Swatch, 0, 1.0f, 0.13f, 0.13f, "", "", "", 0xB9B4A6, true, 0);
        }

        private void RefreshComputer()
        {
            Pad pc = Find("pc"); if (pc == null) return;
            for (int i = 0; i < Tabs; i++) Find("tab" + i).On = (int)Screen == i;
            void Show(string id, Page on) => Find(id).Hidden = Screen != on;
            Show("join", Page.Server); Show("random", Page.Server); Show("enter", Page.Owner); Show("lock", Page.Owner);
            for (int i = 0; i < Looks.Furs.Length; i++) { Show("fur" + i, Page.Color); Pad f = Find("fur" + i); f.On = Me.Fur == i; f.Off = !Me.OwnsFur(i); f.Foot = f.Off ? "1 IN " + Looks.RareOdds[i - Looks.Common] : ""; }
            for (int i = 0; i < KnobCount; i++) Show(Knobs[i], Page.Settings);
            if (Net != null) for (int i = 0; i < PeerRows; i++) { Pad p = Find("peer" + i); p.Hidden = Screen != Page.Players || i >= Peers.Count || !Peers[i].Known; if (p.Hidden) continue; Peer o = Peers[i]; p.Title = o.Card.Name; p.Body = o.Caught ? "CHEATED" : (o.Muted ? "MUTED" : Net.Ping(o.Id) + " MS   MUTE"); p.On = o.Muted; p.Off = o.Caught; }

            pc.Title = Screen == Page.Owner ? "OWNER" : PageNames[(int)Screen]; pc.Body = pc.Foot = "";
            switch (Screen)
            {
                case Page.Server when Real && !Online: pc.Body = "YOU ARE IN THE PRACTICE ROOM\nWITH BOTS.\nTYPE A CODE ON THE KEYS:"; pc.Foot = _code + "_"; Find("join").Off = _code.Length < Servers.CodeMin || Boxed || Net.Busy; Find("random").Off = Boxed || Net.Busy; break;
                case Page.Server:
                    int here = 0; foreach (Ape a in Sim.Apes) if (!a.IsDummy && !a.Out) here++;
                    pc.Body = "YOU ARE IN " + (Server.Private ? "A PRIVATE ROOM" : Server.Name) + "\n" + (Server.Code == null ? "" : "CODE " + Server.Code + "    ") + here + "/" + Server.Max + "\nTYPE A CODE ON THE KEYS:";
                    pc.Foot = _code + "_"; Find("join").Off = _code.Length < Servers.CodeMin || Boxed; Find("random").Off = Boxed; break;
                case Page.Color: pc.Body = Looks.FurNames[Me.Fur] + (Me.Fur < Looks.Common ? "      THE BIG FOUR COME FROM RIPPING" : "      1 RIP IN " + Looks.RareOdds[Me.Fur - Looks.Common]); break;
                case Page.Name: pc.Body = "TYPE IT ON THE KEYS:"; pc.Foot = Me.Name + (Me.Name.Length < Profile.NameMax ? "_" : ""); break;
                case Page.Settings:
                    if (Speed != "") pc.Title += "   " + Speed;
                    Knob("turn", "TURN", Me.SnapTurn == 0 ? "SMOOTH" : "SNAP " + Me.SnapTurn); Knob("gore", "GORE", Me.Gore == 0 ? "RED" : Me.Gore == 1 ? "CONFETTI" : "OFF");
                    Knob("vig", "TUNNEL VISION", Me.Vignette ? "ON" : "OFF"); Knob("vol", "VOLUME", ((int)Math.Round(Me.Volume * 100)).ToString()); Knob("music", "MUSIC", ((int)Math.Round(Me.Music * 100)).ToString());
                    Knob("mic", "TALKING MOUTH", !Me.Mic ? "OFF" : MicNote == "" ? "ON" : MicNote); Find("mic").Off = Me.Mic && MicNote != ""; if (Net != null) Knob("voice", "VOICE CHAT", Me.Voice ? "ON" : "OFF"); break;
                case Page.Players: if (Peers.Count == 0) pc.Body = Online ? "NOBODY ELSE IS HERE YET.\nTELL THEM THE CODE:\n\n" + Server.Code : "JOIN A ROOM FIRST."; break;
                default:
                    Pad enter = Find("enter"); enter.Title = Owner.Open ? "OPEN MENU" : "ENTER"; Find("lock").Hidden = !Owner.Open; enter.Off = !Owner.Open && (!Owner.Set || Owner.Busy || Owner.Waiting > 0);
                    pc.Body = Owner.Open ? "HELLO.\nTHE MENU OPENS ANYWHERE\nWITH X ON YOUR LEFT HAND\nOR M ON A KEYBOARD." : !Owner.Set ? "THIS GAME WAS BUILT\nWITHOUT A PASSWORD." : Owner.Waiting > 0 ? "TOO MANY TRIES.\nWAIT " + (int)Math.Ceiling(Owner.Waiting) + " SECONDS." : Owner.Busy ? "CHECKING..." : (Owner.Wrong ? "WRONG. " + Owner.Left + " TRIES LEFT.\n" : "") + "PASSWORD:";
                    if (!Owner.Open && Owner.Set && Owner.Waiting <= 0 && !Owner.Busy) pc.Foot = new string('*', _pass.Length) + "_"; break;
            }
            void Knob(string id, string what, string now) { Pad p = Find(id); p.Title = what; p.Body = now; }
        }

        /// <summary>What the computer does with a touch. False when the touch was for something else.</summary>
        private bool PressComputer(string id, out bool ok, out bool left)
        {
            ok = true; left = false; int n;
            if ((n = Num(id, "tab")) >= 0) { Screen = (Page)n; _pass = ""; }
            else if ((n = Num(id, "fur")) >= 0) { ok = Me.OwnsFur(n); if (ok) Me.Fur = Sim.Me.Fur = n; }
            else if (id == "join") { ok = JoinCode(); left = ok; }
            else if (id == "random") if (Real) { ok = !Boxed && !Net.Busy; if (ok) AnyRoom(); } else { ok = !Boxed; left = true; JoinServer(Servers.Random(_rng, Server.Name, _time)); }
            else if (id == "turn") Me.SnapTurn = Me.SnapTurn == 0 ? 30 : Me.SnapTurn == 30 ? 45 : Me.SnapTurn == 45 ? 60 : 0;
            else if (id == "gore") Me.Gore = (Me.Gore + 1) % 3;
            else if (id == "vig") Me.Vignette = !Me.Vignette;
            else if (id == "vol") Me.Volume = Louder(Me.Volume);
            else if (id == "music") Me.Music = Louder(Me.Music);
            else if (id == "voice") Me.Voice = !Me.Voice;
            else if ((n = Num(id, "peer")) >= 0) { if (n < Peers.Count) Peers[n].Muted = !Peers[n].Muted; }
            else if (id == "mic") { Me.Mic = !Me.Mic; MicNote = ""; }
            else if (id == "button") { Screen = Screen == Page.Owner ? Page.Server : Page.Owner; _pass = ""; if (OwnerFree) Owner.Unlock(); }
            else if (id == "enter") ok = EnterPassword();
            else if (id == "lock") LockOwner();
            else return false;
            return true;
        }

        private static float Louder(float v) => v >= 0.99f ? 0f : Math.Min(1f, (float)Math.Floor(v * 5 + 1.01f) / 5f);

        private bool JoinCode()
        {
            if (_code.Length < Servers.CodeMin || Boxed) return false;
            if (Real) { if (Net.Busy) return false; if (Online && _code == Server.Code) { Say("YOU ARE ALREADY THERE", 2f); return false; } _easy = false; Say("LOOKING FOR " + _code + "...", 6f); Net.Find(_code, Mode == Mode.Daily ? Mode.DiveRun : Mode); _code = ""; return true; }
            ServerInfo s = Servers.Find(_code, Mode, _time);
            if (s.Name == Server.Name) { Say("YOU ARE ALREADY THERE", 2f); return false; }
            if (s.Players >= s.Max) { Say(s.Name + " IS FULL", 2f); return false; }
            _code = ""; JoinServer(s); return true;
        }

        /// <summary>One key. On the name page the name over your head changes with every letter.</summary>
        public void Type(char key)
        {
            Pad p = Find("keys"); if (p == null || key == '\0') return;
            p.Body = key.ToString(); p.Flash = 0.25f; Vector3 at = p.KeySpot(key); bool ok;
            switch (Screen)
            {
                case Page.Server: ok = key == '>' ? JoinCode() : Write(ref _code, key, Servers.CodeMax, char.IsLetterOrDigit(key)); break;
                case Page.Name: ok = key != '>' && WriteName(key); break;
                case Page.Owner: ok = key == '>' ? EnterPassword() : !Owner.Open && Write(ref _pass, key, OwnerLock.Longest, true); break;
                default: ok = false; break;
            }
            Tell(ok ? EvKind.Press : EvKind.Deny, at, 0); Refresh();
        }

        private static bool Write(ref string s, char key, int most, bool fits)
        {
            if (key == '<') { if (s.Length == 0) return false; s = s.Substring(0, s.Length - 1); return true; }
            if (!fits || s.Length >= most) return false;
            s += key; return true;
        }

        private bool WriteName(char key)
        {
            string s = Me.Name; bool ok = true;
            // Nobody wants to rub out the name they never chose.
            bool fresh = s == Profile.NoName && !_typed;
            if (key == '<') { ok = !fresh; if (ok) s = s.Substring(0, s.Length - 1); }
            else if (fresh) { ok = key != ' '; if (ok) s = key.ToString(); }
            else if (s.Length >= Profile.NameMax || key == ' ' && s.EndsWith(" ")) ok = false;
            else s += key;
            _typed = s.Length > 0 && (ok || !fresh); if (s.Trim() == "") s = Profile.NoName;
            Me.Name = s; Sim.Me.Name = s.TrimEnd(); return ok;
        }
    }
}
