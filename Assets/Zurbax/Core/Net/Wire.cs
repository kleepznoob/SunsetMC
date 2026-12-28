using System.Collections.Generic;

namespace Zurbax.Core
{
    /// <summary>
    /// What the game needs from whoever carries its messages: rooms to find, open and join, and a way to send bytes to
    /// the others in one. That is Steam on a PC, or our own server anywhere. In the tests it is a list in memory that loses things on purpose.
    /// Every player has a number of their own that nobody else can send as.
    /// </summary>
    public interface IWire
    {
        /// <summary>True when rooms can be opened and joined. When not, Note says why.</summary>
        bool Ready { get; }
        string Note { get; }
        /// <summary>Waiting for an answer about a room.</summary>
        bool Busy { get; }
        /// <summary>Waiting for a new list of rooms.</summary>
        bool Browsing { get; }
        ulong Me { get; }
        /// <summary>What the player is called outside the game.</summary>
        string Nick { get; }

        /// <summary>The room you are in, or 0.</summary>
        ulong Room { get; }
        ServerInfo Here { get; }
        ulong Owner { get; }
        /// <summary>Everybody else in the room.</summary>
        void Members(List<ulong> into);

        /// <summary>Public rooms, as of the last Browse.</summary>
        IReadOnlyList<ServerInfo> Rooms { get; }
        void Browse();
        void Open(ServerInfo room);
        void Enter(ulong room);
        /// <summary>The room with this code, or a private one of your own that then has it.</summary>
        void Find(string code, Mode mode);
        void Leave();
        /// <summary>What the list should say about the room you are the owner of.</summary>
        void Tell(Mode mode, bool playing);

        void Send(ulong to, byte[] data, int count, bool sure);
        bool Take(out ulong from, out byte[] data, out int count);
        /// <summary>Everything of this moment is in. Whoever sends things in bundles sends one now.</summary>
        void Flush();
        /// <summary>Seconds between two pictures of where everybody is.</summary>
        float Beat { get; }
        int Ping(ulong who);
        /// <summary>Somebody else's name, without the words that should not be there.</summary>
        string Clean(ulong who, string name);
        void Step(float dt);
    }
}
