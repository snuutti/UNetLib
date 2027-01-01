using System.Diagnostics;
using System.Net;
using UNetLib.LLAPI.Channel;
using UNetLib.LLAPI.Packet;
using UNetLib.LLAPI.Utils;

namespace UNetLib.LLAPI;

public class UNetClient
{
    private readonly UNetServer _server;

    private readonly IPEndPoint _remoteEndPoint;

    private readonly ushort _connectionId;

    private readonly ushort _remoteConnectionId;

    private readonly ushort _sessionId;

    private readonly ushort _pingSessionId;

    private readonly BaseChannel[] _channels;

    private readonly PacketAcks _packetAcks;

    private readonly LLNetworkWriter _writer = new();

    private readonly LLNetworkWriter _payloadWriter = new();

    private readonly PingPacket _pingPacket = new();

    private readonly Dictionary<ushort, (byte channelId, byte[] data)> _pendingReliableMessages = new();

    private readonly Dictionary<uint, long> _pendingPingTimes = new();

    private readonly List<uint> _expiredPingIds = [];

    private ushort _nextPacketId;

    private ushort _nextMessageId = 1;

    private DateTime _lastPingTime;

    private DateTime _lastPingSentTime;

    private uint _currentRtt;

    public ConnectionState State { get; internal set; }

    public IPEndPoint RemoteEndPoint => _remoteEndPoint;

    public ushort ConnectionId => _connectionId;

    internal PacketAcks PacketAcks => _packetAcks;

    internal ConnectionConfig Config => _server.Config;

    internal IUNetEventListener EventListener => _server.EventListener;

    public UNetClient(UNetServer server, IPEndPoint remoteEndPoint, ushort connectionId, ushort remoteConnectionId,
        ushort sessionId, ushort remoteSessionId)
    {
        _server = server;
        _remoteEndPoint = remoteEndPoint;
        _connectionId = connectionId;
        _remoteConnectionId = remoteConnectionId;
        _sessionId = sessionId;
        _pingSessionId = ConnectionUtils.CalculateRemoteSessionId(remoteSessionId);
        _channels = new BaseChannel[Config.Channels.Count];

        for (byte i = 0; i < _channels.Length; i++)
        {
            var qosType = Config.GetChannel(i);
            _channels[i] = qosType switch
            {
                QosType.Unreliable => new UnreliableChannel(this, i),
                QosType.UnreliableSequenced => new UnreliableSequencedChannel(this, i),
                QosType.Reliable => new ReliableChannel(this, i),
                QosType.ReliableFragmented => new ReliableFragmentedChannel(this, i),
                QosType.ReliableSequenced => new ReliableSequencedChannel(this, i),
                // AllCostDelivery is more or less the same as a reliable channel
                QosType.AllCostDelivery => new ReliableChannel(this, i),
                _ => throw new NotSupportedException($"QosType {qosType} is not supported!")
            };
        }

        _packetAcks = new PacketAcks(Config.IsAcksLong);

        _lastPingTime = DateTime.UtcNow;
        _lastPingSentTime = _lastPingTime;
    }

    internal void Update()
    {
        var now = DateTime.UtcNow;
        var elapsed = (now - _lastPingTime).TotalMilliseconds;

        if (elapsed >= Config.DisconnectTimeout)
        {
            Disconnect(DisconnectPacket.DisconnectReason.Timeout);
            return;
        }

        if ((now - _lastPingSentTime).TotalMilliseconds >= Config.PingTimeout)
        {
            SendPing();
        }
    }

    internal void ProcessPing(PingPacket incomingPing)
    {
        if (State == ConnectionState.Handshake)
        {
            State = ConnectionState.Connected;
            EventListener.OnClientConnected(this);
        }

        _lastPingTime = DateTime.UtcNow;

        if (_pendingPingTimes.Remove(incomingPing.AckPingTime, out var sentTimestamp))
        {
            _currentRtt = (uint) Stopwatch.GetElapsedTime(sentTimestamp).TotalMilliseconds;
        }

        SendPing(incomingPing.SentPingTime);
    }

    public uint GetCurrentRtt()
    {
        return _currentRtt;
    }

    internal void ProcessDataPacket(LLNetworkReader reader)
    {
        while (reader.Position < reader.Length)
        {
            var channelId = reader.ReadByte();
            if (channelId >= _channels.Length)
            {
                Console.WriteLine($"Invalid channel ID {channelId} from {_remoteEndPoint}!");
                return;
            }

            _channels[channelId].Process(reader);
        }
    }

    internal void StoreReliableMessage(ushort messageId, byte channelId, byte[] data)
    {
        _pendingReliableMessages[messageId] = (channelId, data);
    }

    internal void ProcessAcks(ushort ackMessageId, uint[] acks)
    {
        var (messageIdsToResend, receivedIds) = _packetAcks.ReadIncomingAcks(ackMessageId, acks);

        foreach (var receivedId in receivedIds)
        {
            _pendingReliableMessages.Remove(receivedId);
        }

        if (messageIdsToResend.Count == 0)
        {
            return;
        }

        foreach (var messageId in messageIdsToResend)
        {
            if (_pendingReliableMessages.TryGetValue(messageId, out var message))
            {
                ResendPacket(message.channelId, message.data);
            }
        }
    }

    private void ResendPacket(byte channelId, byte[] data)
    {
        var writer = GetWriter();
        BuildPacketWithPayload(writer, channelId, data);
        Send(writer);
    }

    internal void SendAcks()
    {
        for (var i = 0; i < 3; i++)
        {
            var writer = GetWriter();
            BuildPacket(writer, 0, null);
            Send(writer);
        }
    }

    internal ushort NextPacketId()
    {
        return _nextPacketId++;
    }

    internal ushort NextMessageId()
    {
        return _nextMessageId++;
    }

    public void Send(byte[] data)
    {
        _server.Send(_remoteEndPoint, data);
    }

    public void Send(LLNetworkWriter writer)
    {
        _server.Send(_remoteEndPoint, writer);
    }

    internal LLNetworkWriter GetWriter()
    {
        _writer.Reset();
        return _writer;
    }

    internal LLNetworkWriter GetPayloadWriter()
    {
        _payloadWriter.Reset();
        return _payloadWriter;
    }

    public void SendByChannel(byte[] data, byte channelId)
    {
        _channels[channelId].Send(data);
    }

    public void Disconnect(DisconnectPacket.DisconnectReason reason = DisconnectPacket.DisconnectReason.Ok)
    {
        _server.Disconnect(this, reason);
    }

    private void WritePacketHeader(LLNetworkWriter writer)
    {
        writer.Write((ushort) 1);
        writer.Write(NextPacketId());
        writer.Write(_sessionId);

        var (lastReceivedMessageId, acks) = _packetAcks.GetAcks();
        writer.Write(lastReceivedMessageId);
        writer.Write(acks[0]);

        if (Config.IsAcksLong)
        {
            writer.Write(acks[1]);
        }
    }

    internal void BuildPacket(LLNetworkWriter writer, byte channelId, byte[]? data)
    {
        WritePacketHeader(writer);

        if (data == null || data.Length == 0)
        {
            return;
        }

        writer.Write(channelId);

        _channels[channelId].Prepare(writer, data);
    }

    internal void BuildPacketWithPayload(LLNetworkWriter writer, byte channelId, byte[] payload)
    {
        WritePacketHeader(writer);
        writer.Write(channelId);
        writer.Write(payload);
    }

    internal void SendPing(uint ackPingTime = 0)
    {
        _pingPacket.ConnectionId = 0;
        _pingPacket.RequestType = SystemPacket.SystemRequestType.Ping;
        _pingPacket.PacketId = NextPacketId();
        _pingPacket.SessionId = _sessionId;
        _pingPacket.LocalConnectionId = _connectionId;
        _pingPacket.RemoteConnectionId = _remoteConnectionId;
        _pingPacket.SentPingTime = (uint) Environment.TickCount;
        _pingPacket.AckPingTime = ackPingTime;
        _pingPacket.LocalTimeCorrection = 0;// TODO
        _pingPacket.IntDropRate = 0;// TODO
        _pingPacket.ExtDropRate = 0;// TODO
        _pingPacket.RemoteSessionId = _pingSessionId;

        var writer = GetWriter();
        _pingPacket.Serialize(writer);

        var sentTimestamp = Stopwatch.GetTimestamp();
        _expiredPingIds.Clear();
        foreach (var (pingId, timestamp) in _pendingPingTimes)
        {
            if (Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds >= Config.DisconnectTimeout)
            {
                _expiredPingIds.Add(pingId);
            }
        }

        foreach (var expiredPing in _expiredPingIds)
        {
            _pendingPingTimes.Remove(expiredPing);
        }

        _pendingPingTimes.TryAdd(_pingPacket.SentPingTime, sentTimestamp);
        _lastPingSentTime = DateTime.UtcNow;

        Send(writer);
    }

    internal void SendDisconnect(DisconnectPacket.DisconnectReason reason = DisconnectPacket.DisconnectReason.Ok)
    {
        var packet = new DisconnectPacket
        {
            ConnectionId = 0,
            RequestType = SystemPacket.SystemRequestType.Disconnect,
            PacketId = 0,
            SessionId = _sessionId,
            LocalConnectionId = _connectionId,
            RemoteConnectionId = _remoteConnectionId,
            LibVersion = 16777472,
            Reason = reason
        };

        var writer = GetWriter();
        packet.Serialize(writer);
        Send(writer);
    }

    public enum ConnectionState
    {
        Handshake,
        Connected,
        Disconnected
    }
}