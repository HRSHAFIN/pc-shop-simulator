using System.IO.Compression;
using System.Text;
using Godot;
using PCShop.Sim;

namespace PCShop;

/// <summary>Where another player is and what they look at.</summary>
public sealed class Friend { public int Actor; public string Name = ""; public Vector3 At; public float Yaw, Pitch, Age; public bool Moving; }

/// <summary>
/// Playing together. Every computer runs the same shop: the host decides the order of all actions and sends them with each step,
/// everybody carries out the same steps. A checksum notices if two shops ever differ; the host then sends its shop again.
/// </summary>
public sealed class Net
{
    public const int Port = 27350, SearchPort = 27351, Version = 2;
    private const byte Hello = 1, Command = 2, Pose = 3, Chat = 4, Again = 5, Welcome = 10, Step = 11, Bye = 13, Refused = 14;
    private const int Reliable = 1, Loose = 2; // ENet packet flags
    public readonly bool IsHost;
    public float Alpha { get; private set; } = 1;
    public readonly Dictionary<int, Friend> Friends = [];
    public event Action<int, string>? Said;
    /// <summary>Joining: the shop has arrived. The number is the player this computer controls.</summary>
    public event Action<World, int>? Ready;
    /// <summary>The connection ended, with the reason in plain words.</summary>
    public event Action<string>? Ended;
    /// <summary>The host refused an action that looked fine here a moment ago.</summary>
    public event Action<string>? NotDone;
    public string Status { get; private set; } = "";

    private readonly ENetConnection _enet = new();
    private readonly GameData _data;
    private readonly string _name;
    private readonly uint _dataHash;
    private ENetPacketPeer? _host;
    private sealed class Guest { public ENetPacketPeer Peer = null!; public int Actor; public bool Playing; }
    private readonly List<Guest> _guests = [];
    private readonly List<(int Actor, Cmd C)> _now = [];
    private readonly Queue<(List<(int Actor, Cmd C)> Do, uint Check)> _steps = [];
    private double _due, _poseDue, _waited;
    private bool _over;
    private int _me;
    private PacketPeerUdp? _shout;
    private double _shoutDue;

    private Net(GameData data, string name, bool host)
    {
        _data = data; _name = name; IsHost = host;
        // The same tables and the same version of the game: with either different, the two shops would drift apart.
        uint h = data.Fingerprint;
        foreach (char c in App.Version) h = (h ^ c) * 16777619;
        _dataHash = h;
    }

    // ---- starting

    public static (Net? Net, string? Error) Host(GameData data, string name)
    {
        var n = new Net(data, name, true);
        var e = n._enet.CreateHostBound(App.Unattended ? "127.0.0.1" : "*", Port, World.MaxPlayers + 2, 3);
        if (e != Error.Ok) return (null, T("net.the-shop-could-not-be", Port));
        n._enet.Compress(ENetConnection.CompressionMode.RangeCoder);
        if (!App.Unattended)
        {
            n._shout = new PacketPeerUdp();
            n._shout.SetBroadcastEnabled(true);
            n._shout.SetDestAddress("255.255.255.255", SearchPort);
        }
        n.Status = T("net.waiting-for-friends");
        return (n, null);
    }

    public static (Net? Net, string? Error) Join(GameData data, string name, string address)
    {
        var n = new Net(data, name, false);
        address = address.Trim();
        int port = Port;
        if (address.LastIndexOf(':') is > 0 and var i && address.IndexOf(':') == i && int.TryParse(address[(i + 1)..], out int p)) { port = p; address = address[..i]; }
        if (address == "") return (null, T("net.enter-the-address-of-your"));
        string ip = System.Net.IPAddress.TryParse(address, out _) ? address : IP.ResolveHostname(address, IP.Type.Ipv4);
        if (ip == "") return (null, T("net.that-address-could-not-be"));
        if (n._enet.CreateHost(1, 3) != Error.Ok) return (null, T("net.the-network-is-not-available"));
        n._enet.Compress(ENetConnection.CompressionMode.RangeCoder);
        n._host = n._enet.ConnectToHost(ip, port, 3);
        n.Status = T("net.connecting");
        return n._host == null ? (null, T("net.the-network-is-not-available")) : (n, null);
    }

    /// <summary>Addresses under which friends in the same network can reach this computer.</summary>
    public static IEnumerable<string> MyAddresses() => IP.GetLocalAddresses().Where(a => a.Contains('.') && !a.StartsWith("127.") && !a.StartsWith("169.254."));

    // ---- writing and reading

    private sealed class Pack
    {
        private readonly MemoryStream _m = new();
        public readonly BinaryWriter W;
        public Pack(byte kind) { W = new BinaryWriter(_m, Encoding.UTF8); W.Write(kind); }
        public byte[] Done() { W.Flush(); return _m.ToArray(); }
    }

    private static void Write(BinaryWriter w, in Cmd c) { w.Write((byte)c.Op); w.Write7BitEncodedInt(c.A); w.Write7BitEncodedInt(c.B); w.Write7BitEncodedInt(c.C); w.Write(c.X); w.Write(c.Z); w.Write(c.S ?? ""); w.Write7BitEncodedInt64(c.N); }
    private static Cmd Read(BinaryReader r)
    {
        var c = new Cmd((Op)r.ReadByte(), r.Read7BitEncodedInt(), r.Read7BitEncodedInt(), r.Read7BitEncodedInt(), r.ReadSingle(), r.ReadSingle(), r.ReadString(), r.Read7BitEncodedInt64());
        return float.IsFinite(c.X) && float.IsFinite(c.Z) && c.S.Length <= 4000 && Enum.IsDefined(c.Op) ? c : throw new InvalidDataException("Not a valid action");
    }

    private static byte[] Squeeze(string s) { using var m = new MemoryStream(); using (var g = new GZipStream(m, CompressionLevel.Fastest)) g.Write(Encoding.UTF8.GetBytes(s)); return m.ToArray(); }
    private static string Expand(byte[] b) { using var r = new StreamReader(new GZipStream(new MemoryStream(b), CompressionMode.Decompress), Encoding.UTF8); return r.ReadToEnd(); }

    // ---- this player acts

    public void Send(in Cmd c) { var p = new Pack(Command); Write(p.W, c); _host?.Send(0, p.Done(), Reliable); }

    public void Talk(string text)
    {
        text = text.Trim(); if (text == "") return;
        if (text.Length > 160) text = text[..160];
        var p = new Pack(Chat); p.W.Write((byte)_me); p.W.Write(text);
        if (IsHost) { Said?.Invoke(1, text); Tell(p.Done(), 0, Reliable); } else _host?.Send(0, p.Done(), Reliable);
    }

    /// <summary>Tells the others where this player is, twenty times a second.</summary>
    public void ShowMe(double delta, int me, Vector3 at, float yaw, float pitch, bool moving)
    {
        _me = me;
        if ((_poseDue -= delta) > 0) return;
        _poseDue = 0.05;
        var p = new Pack(Pose); p.W.Write((byte)me); p.W.Write(at.X); p.W.Write(at.Z); p.W.Write(yaw); p.W.Write(pitch); p.W.Write(moving);
        if (IsHost) Tell(p.Done(), 1, Loose); else _host?.Send(1, p.Done(), Loose);
    }

    private void Tell(byte[] data, int channel, int flags, Guest? except = null) { foreach (var g in _guests) if (g.Playing && g != except) g.Peer.Send(channel, data, flags); }

    // ---- host

    /// <summary>Remembers an action that was carried out since the last step.</summary>
    public void Record(int actor, in Cmd c) => _now.Add((actor, c));

    /// <summary>Host: sends everything that happened up to and including this step.</summary>
    public void EndTick(World w)
    {
        if (_guests.Count > 0)
        {
            var p = new Pack(Step);
            p.W.Write7BitEncodedInt(_now.Count);
            foreach (var (a, c) in _now) { p.W.Write((byte)a); Write(p.W, c); }
            p.W.Write(w.S.Tick % 50 == 0 ? w.Checksum() : 0);
            Tell(p.Done(), 0, Reliable);
        }
        _now.Clear();
        byte[]? shop = null;
        foreach (var g in _guests)
        {
            if (g.Playing) continue;
            shop ??= Squeeze(w.Save());
            var p = new Pack(Welcome); p.W.Write((byte)g.Actor); p.W.Write(shop.Length); p.W.Write(shop);
            g.Peer.Send(0, p.Done(), Reliable);
            g.Playing = true;
        }
    }

    private void HostGot(Session s, ENetPacketPeer peer, BinaryReader r)
    {
        var g = _guests.Find(x => x.Peer == peer);
        byte kind = r.ReadByte();
        if (g == null)
        {
            if (kind != Hello) return;
            Msg? no = r.ReadInt32() != Version || r.ReadUInt32() != _dataHash ? Msg.T("net.you-and-your-friend-have") : null;
            string name = r.ReadString();
            int actor = Enumerable.Range(2, World.MaxPlayers - 1).FirstOrDefault(a => !_guests.Exists(x => x.Actor == a));
            if (actor == 0) no ??= Msg.T("net.the-shop-is-full-four");
            if (no is { } reason) { var p = new Pack(Bye); p.W.Write(reason.Raw); peer.Send(0, p.Done(), Reliable); peer.PeerDisconnectLater(); return; }
            s.Apply(actor, new Cmd(Op.Join, S: name));
            _guests.Add(new Guest { Peer = peer, Actor = actor });
            Friends[actor] = new Friend { Actor = actor, Name = s.W.HandOf(actor).Name, At = new Vector3(1.6f, 0, 1.4f) };
            Said?.Invoke(0, T("net.joined", s.W.HandOf(actor).Name));
            return;
        }
        switch (kind)
        {
            case Command:
                var c = Read(r);
                if (c.Op is Op.Join or Op.Part) return;
                if (s.Apply(g.Actor, c) is { } refused) { var p = new Pack(Refused); p.W.Write(refused.Raw); peer.Send(0, p.Done(), Reliable); }
                break;
            case Pose:
                r.ReadByte();
                var (x, z, yaw, pitch, moving) = (r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadBoolean());
                Moved(g.Actor, x, z, yaw, pitch, moving);
                var q = new Pack(Pose); q.W.Write((byte)g.Actor); q.W.Write(x); q.W.Write(z); q.W.Write(yaw); q.W.Write(pitch); q.W.Write(moving);
                Tell(q.Done(), 1, Loose, g);
                break;
            case Chat:
                r.ReadByte();
                string text = r.ReadString(); if (text.Length > 160) text = text[..160];
                var t = new Pack(Chat); t.W.Write((byte)g.Actor); t.W.Write(text);
                Tell(t.Done(), 0, Reliable);
                Said?.Invoke(g.Actor, text);
                break;
            case Again: g.Playing = false; break;
        }
    }

    private void HostLost(Session s, ENetPacketPeer peer)
    {
        if (_guests.Find(x => x.Peer == peer) is not { } g) return;
        string name = Friends.TryGetValue(g.Actor, out var f) ? f.Name : T("net.a-friend");
        _guests.Remove(g);
        Friends.Remove(g.Actor);
        s.Apply(g.Actor, new Cmd(Op.Part));
        Said?.Invoke(0, T("net.left", name));
    }

    // ---- guest

    private void GuestGot(BinaryReader r)
    {
        switch (r.ReadByte())
        {
            case Welcome:
                _me = r.ReadByte();
                var w = World.Load(_data, Expand(r.ReadBytes(r.ReadInt32())));
                _steps.Clear(); _due = 0;
                Status = T("net.playing");
                Ready?.Invoke(w, _me);
                break;
            case Step:
                var list = new List<(int, Cmd)>();
                for (int n = r.Read7BitEncodedInt(); n > 0; n--) { int a = r.ReadByte(); list.Add((a, Read(r))); }
                _steps.Enqueue((list, r.ReadUInt32()));
                break;
            case Pose: Moved(r.ReadByte(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadBoolean()); break;
            case Chat: Said?.Invoke(r.ReadByte(), r.ReadString()); break;
            case Refused: NotDone?.Invoke(new Msg(r.ReadString()).ToString()); break;
            case Bye: End(new Msg(r.ReadString()).ToString()); break;
        }
    }

    private void Moved(int actor, float x, float z, float yaw, float pitch, bool moving)
    {
        if (!float.IsFinite(x + z + yaw + pitch)) return;
        if (!Friends.TryGetValue(actor, out var f)) Friends[actor] = f = new Friend { Actor = actor, At = new Vector3(x, 0, z) };
        f.At = new Vector3(x, 0, z); f.Yaw = yaw; f.Pitch = pitch; f.Moving = moving; f.Age = 0;
    }

    /// <summary>Guest: carries out the steps the host has sent, at an even pace.</summary>
    public void Follow(Session s, double delta)
    {
        const double step = 1.0 / World.TicksPerSecond;
        // Two steps in reserve hide small hiccups of the network; a longer backlog is worked off quickly.
        double pace = _steps.Count > 12 ? 4 : _steps.Count > 4 ? 1.35 : _steps.Count > 2 ? 1.05 : _steps.Count == 0 ? 0.8 : 1;
        _due += delta * pace;
        while (_due >= step)
        {
            if (_steps.Count == 0) { _due = step; break; }
            _due -= step;
            var (what, check) = _steps.Dequeue();
            foreach (var (a, c) in what) s.W.Do(a, c);
            s.W.Step();
            s.Drain();
            s.Moved();
            foreach (int a in what.Select(x => x.Item1).Distinct()) s.Echo(a);
            if (check != 0 && check != s.W.Checksum() && _host != null)
            {
                GD.PushWarning("The two shops differ; asking the host for a fresh copy.");
                _host.Send(0, new Pack(Again).Done(), Reliable);
                _steps.Clear();
                break;
            }
        }
        foreach (var h in s.W.S.Hands) if (h.Actor <= World.MaxPlayers && h.Actor != s.Me) { if (!Friends.TryGetValue(h.Actor, out var f)) Friends[h.Actor] = f = new Friend { Actor = h.Actor, At = new Vector3(1.6f, 0, 1.4f) }; f.Name = h.Name; }
        foreach (int gone in Friends.Keys.Where(a => !s.W.S.Hands.Exists(h => h.Actor == a)).ToList()) Friends.Remove(gone);
        Alpha = (float)Math.Clamp(_due / step, 0, 1);
    }

    // ---- every frame

    /// <summary>Handles everything that arrived. The session is null while still joining.</summary>
    public void Poll(Session? s, double delta)
    {
        if (_over) return;
        for (int i = 0; i < 200; i++)
        {
            var e = _enet.Service(0);
            var kind = (ENetConnection.EventType)(int)e[0];
            if (kind is ENetConnection.EventType.None or ENetConnection.EventType.Error) break;
            var peer = e[1].As<ENetPacketPeer>();
            if (kind == ENetConnection.EventType.Connect && !IsHost)
            {
                var p = new Pack(Hello); p.W.Write(Version); p.W.Write(_dataHash); p.W.Write(_name);
                peer.Send(0, p.Done(), Reliable);
                Status = T("net.loading-the-shop");
            }
            else if (kind == ENetConnection.EventType.Disconnect)
            {
                if (IsHost) { if (s != null) HostLost(s, peer); } else { End(_me == 0 ? T("net.no-answer-check-the-address") : T("net.your-friend-has-closed-the")); return; }
            }
            else if (kind == ENetConnection.EventType.Receive)
            {
                try
                {
                    using var r = new BinaryReader(new MemoryStream(peer.GetPacket()), Encoding.UTF8);
                    if (!IsHost) GuestGot(r); else if (s != null) HostGot(s, peer, r);
                }
                catch (Exception x) when (x is EndOfStreamException or InvalidDataException or FormatException or IOException) { GD.PushWarning("Ignored a damaged message: " + x.Message); }
                if (_over) return;
            }
        }
        if (!IsHost && _me == 0 && (_waited += delta) > 12) { End(T("net.no-answer-check-the-address")); return; }
        foreach (var f in Friends.Values) f.Age += (float)delta;
        if (IsHost && s != null && (_shoutDue -= delta) < 0) { _shoutDue = 1; _shout?.PutPacket(Encoding.UTF8.GetBytes($"PCSHOP{Version}|{s.W.S.ShopName.Replace('|', '/')}|{s.W.S.Day}|{1 + _guests.Count}")); }
    }

    private void End(string why) { if (_over) return; Close(); Ended?.Invoke(why); }

    public void Close()
    {
        if (_over) return;
        _over = true;
        if (IsHost) { var p = new Pack(Bye); p.W.Write(Msg.T("net.your-friend-has-closed-the").Raw); foreach (var g in _guests) { g.Peer.Send(0, p.Done(), Reliable); g.Peer.PeerDisconnectLater(); } }
        else _host?.PeerDisconnectLater();
        for (int i = 0; i < 5; i++) _enet.Service(10);
        _enet.Flush();
        _enet.Destroy();
        _shout?.Close();
    }

    public int Guests => _guests.Count;
}

/// <summary>Listens for shops that friends have opened in the same network.</summary>
public sealed class Finder
{
    public sealed class Found { public string Address = "", Shop = ""; public int Day, Players; public double Age; }
    public readonly List<Found> List = [];
    private readonly PacketPeerUdp _udp = new();
    public Finder() => _udp.Bind(Net.SearchPort, App.Unattended ? "127.0.0.1" : "*");

    /// <summary>Returns true when the list changed.</summary>
    public bool Poll(double delta)
    {
        bool changed = false;
        foreach (var f in List) f.Age += delta;
        changed |= List.RemoveAll(f => f.Age > 4) > 0;
        while (_udp.GetAvailablePacketCount() > 0)
        {
            string[] t = Encoding.UTF8.GetString(_udp.GetPacket()).Split('|');
            if (t.Length != 4 || t[0] != "PCSHOP" + Net.Version || !int.TryParse(t[2], out int day) || !int.TryParse(t[3], out int players)) continue;
            string ip = _udp.GetPacketIP();
            var f = List.Find(x => x.Address == ip);
            if (f == null) { List.Add(f = new Found { Address = ip }); changed = true; }
            changed |= f.Players != players || f.Day != day;
            f.Shop = t[1].Length > 24 ? t[1][..24] : t[1]; f.Day = day; f.Players = players; f.Age = 0;
        }
        return changed;
    }

    public void Close() => _udp.Close();
}
