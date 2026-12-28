using System;
using System.Collections.Generic;
using System.Linq;
using Zurbax.Core;

/// <summary>A little internet in memory: everything arrives late, some of it twice as late, and some of it never.</summary>
public sealed class FakeNet
{
    public double Time; public float Late = 0.05f, Wobble = 0.05f, Loss = 0.08f, Beat = 0.05f; public long Bytes; public int Biggest;
    public readonly Random Rnd = new Random(7); public readonly List<FakeWire> All = new List<FakeWire>();
    public sealed class Room { public ulong Id; public ServerInfo Info; public List<ulong> In = new List<ulong>(); public ulong Owner; }
    public readonly List<Room> Rooms = new List<Room>(); ulong _next = 5000;
    public FakeWire Add(string nick) { var w = new FakeWire(this, 100 + (ulong)All.Count, nick); All.Add(w); return w; }
    public Room Make(FakeWire w, ServerInfo s) { var r = new Room { Id = ++_next, Info = s, Owner = w.Me }; r.Info.Room = r.Id; r.Info.Code = s.Code ?? Servers.CodeOf(r.Id.ToString()); r.In.Add(w.Me); Rooms.Add(r); return r; }
}

public sealed class FakeWire : IWire
{
    readonly FakeNet _net; readonly List<(double at, ulong from, byte[] data)> _in = new List<(double, ulong, byte[])>(); FakeNet.Room _room; readonly List<ServerInfo> _rows = new List<ServerInfo>(); double _sureAt;
    public FakeWire(FakeNet n, ulong me, string nick) { _net = n; Me = me; Nick = nick; }
    public bool Ready => true; public string Note { get; set; } = ""; public bool Busy => _then != null; public bool Browsing { get; private set; } Action _then; float _in2; public ulong Me { get; } public string Nick { get; }
    public ulong Room => _room?.Id ?? 0; public ServerInfo Here => _room.Info; public ulong Owner => _room?.Owner ?? 0;
    public void Members(List<ulong> into) { into.Clear(); if (_room != null) into.AddRange(_room.In.Where(x => x != Me)); }
    public IReadOnlyList<ServerInfo> Rooms => _rows;
    public void Browse() { Browsing = true; _list = 0.1f; }
    float _list; void Listed() { Browsing = false; _rows.Clear(); foreach (var r in _net.Rooms) if (!r.Info.Private) { var s = r.Info; s.Players = r.In.Count; s.Max = 8; s.Ping = 40; _rows.Add(s); } }
    public void Open(ServerInfo s) { Leave(); Later(() => _room = _net.Make(this, s)); }
    void Later(Action a) { _then = a; _in2 = 0.12f; Note = ""; }
    public void Enter(ulong id) { if (_room?.Id == id) return; Leave(); Later(() => { var r = _net.Rooms.FirstOrDefault(x => x.Id == id); if (r == null) { Note = "THAT ROOM IS GONE"; return; } _room = r; r.In.Add(Me); }); }
    public void Find(string code, Mode mode) { var r = _net.Rooms.FirstOrDefault(x => x.Info.Code == code); if (r != null) Enter(r.Id); else Open(new ServerInfo { Name = "ROOM " + code, Code = code, Private = true, Mode = mode, Max = 8 }); }
    public void Leave() { if (_room == null) return; _room.In.Remove(Me); if (_room.In.Count == 0) _net.Rooms.Remove(_room); else if (_room.Owner == Me) _room.Owner = _room.In[0]; _room = null; _in.Clear(); }
    public void Tell(Mode mode, bool playing) { if (_room != null) _room.Info.Mode = mode; }
    public void Send(ulong to, byte[] data, int count, bool sure)
    {
        _net.Bytes += count; if (!sure) _net.Biggest = Math.Max(_net.Biggest, count); if (_room == null || !sure && _net.Rnd.NextDouble() < _net.Loss) return;
        FakeWire w = _net.All.FirstOrDefault(x => x.Me == to); if (w?._room != _room) return; var copy = new byte[count]; Array.Copy(data, copy, count);
        double at = _net.Time + _net.Late + _net.Rnd.NextDouble() * _net.Wobble; if (sure) { if (_net.Rnd.NextDouble() < _net.Loss) at += 0.15; at = _sureAt = Math.Max(at, _sureAt); }
        w._in.Add((at, Me, copy));
    }
    public void Push(ulong from, byte[] data) => _in.Add((0, from, data));
    public bool Take(out ulong from, out byte[] data, out int count)
    {
        from = 0; data = null; count = 0; int best = -1; for (int i = 0; i < _in.Count; i++) if (_in[i].at <= _net.Time && (best < 0 || _in[i].at < _in[best].at)) best = i;
        if (best < 0) return false; (_, from, data) = _in[best]; count = data.Length; _in.RemoveAt(best); return true;
    }
    public void Flush() { } public float Beat => _net.Beat; public int Ping(ulong who) => 50; public string Clean(ulong who, string name) => name; public void Step(float dt)
    {
        if (Browsing && (_list -= dt) <= 0) Listed();
        if (_then != null && (_in2 -= dt) <= 0) { Action a = _then; _then = null; a(); }
    }
}
