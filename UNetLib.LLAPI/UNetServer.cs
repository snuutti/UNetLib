using System.Net;
using System.Net.Sockets;
using UNetLib.LLAPI.Packet;

namespace UNetLib.LLAPI;

public class UNetServer
{
    private readonly ConnectionConfig _config;

    private readonly IUNetEventListener _eventListener;

    private readonly ClientRegistry _clients;

    private readonly LLNetworkReader _reader = new();

    private readonly LLNetworkWriter _writer = new();

    private readonly PingPacket _pingPacket = new();

    private UdpClient? _udpClient;

    private IPEndPoint _remoteEndPoint = new(IPAddress.Any, 0);

    public bool IsRunning { get; private set; }

    public ConnectionConfig Config => _config;

    internal IUNetEventListener EventListener => _eventListener;

    public UNetServer(ConnectionConfig config, IUNetEventListener eventListener)
    {
        _config = config;
        _eventListener = eventListener;
        _clients = new ClientRegistry(this);
    }

    public void Start(int port)
    {
        if (IsRunning)
        {
            return;
        }

        _udpClient = new UdpClient(port);
        IsRunning = true;
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }

        _udpClient?.Close();
        _udpClient = null;

        _clients.Clear();

        IsRunning = false;
    }

    public void Update()
    {
        PollEvents();

        foreach (var client in _clients.Clients)
        {
            client.Update();
        }
    }

    private void PollEvents()
    {
        if (!IsRunning || _udpClient == null)
        {
            return;
        }

        while (_udpClient.Available > 0)
        {
            try
            {
                var result = _udpClient.Receive(ref _remoteEndPoint);

                try
                {
                    HandleIncomingPacket(result, _remoteEndPoint);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing packet from {_remoteEndPoint}: {ex}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error receiving data: {ex}");
            }
        }
    }

    private void HandleIncomingPacket(byte[] buffer, IPEndPoint remoteEndPoint)
    {
        if (buffer.Length < 2)
        {
            return;
        }

        _reader.SetBuffer(buffer);
        var connectionId = _reader.ReadUInt16();

        if (connectionId == 0)
        {
            HandleSystemPacket(_reader, remoteEndPoint);
        }
        else
        {
            HandleDataPacket(_reader, connectionId, remoteEndPoint);
        }
    }

    private void HandleSystemPacket(LLNetworkReader reader, IPEndPoint remoteEndPoint)
    {
        var requestType = reader.ReadEnum<SystemPacket.SystemRequestType>();
        reader.Position = 0;

        if (requestType == SystemPacket.SystemRequestType.ConnectRequest)
        {
            var connectRequestPacket = new ConnectPacket();
            connectRequestPacket.Deserialize(reader);
            HandleConnectRequest(connectRequestPacket, remoteEndPoint);
            return;
        }

        var client = _clients.Get(remoteEndPoint);
        if (client == null)
        {
            return;
        }

        switch (requestType)
        {
            case SystemPacket.SystemRequestType.Disconnect:
                var disconnectPacket = new DisconnectPacket();
                disconnectPacket.Deserialize(reader);
                RemoveClient(client, disconnectPacket.Reason);
                break;

            case SystemPacket.SystemRequestType.Ping:
                _pingPacket.Deserialize(reader);
                client.ProcessPing(_pingPacket);
                break;
        }
    }

    private void HandleDataPacket(LLNetworkReader reader, ushort connectionId, IPEndPoint remoteEndPoint)
    {
        var client = _clients.Get(remoteEndPoint);
        if (client == null || client.ConnectionId != connectionId)
        {
            return;
        }

        var packetId = reader.ReadUInt16();
        var sessionId = reader.ReadUInt16();

        var ackMessageId = reader.ReadUInt16();
        uint[] acks;

        if (_config.IsAcksLong)
        {
            acks = new uint[2];
            acks[0] = reader.ReadUInt32();
            acks[1] = reader.ReadUInt32();
        }
        else
        {
            acks = new uint[1];
            acks[0] = reader.ReadUInt32();
        }

        client.ProcessAcks(ackMessageId, acks);

        if (reader.IsAtEnd)
        {
            // Ack only packet
            return;
        }

        client.ProcessDataPacket(reader);
    }

    private void HandleConnectRequest(ConnectPacket packet, IPEndPoint remoteEndPoint)
    {
        if (_clients.Get(remoteEndPoint) != null)
        {
            return;
        }

        var request = new ConnectionRequest(this, packet, remoteEndPoint);
        _eventListener.OnConnectionRequest(request);
    }

    internal void AcceptConnection(ConnectionRequest request)
    {
        var client = _clients.Add(request);
        client.SendPing();
    }

    internal void DenyConnection(ConnectionRequest request, DisconnectPacket.DisconnectReason reason)
    {
        var disconnectPacket = new DisconnectPacket
        {
            ConnectionId = 0,
            RequestType = SystemPacket.SystemRequestType.Disconnect,
            PacketId = 0,
            SessionId = request.Packet.SessionId,
            LocalConnectionId = 0,
            RemoteConnectionId = request.Packet.LocalConnectionId,
            LibVersion = 16777472,
            Reason = reason
        };

        _writer.Reset();
        disconnectPacket.Serialize(_writer);
        Send(request.RemoteEndPoint, _writer);
    }

    public void Disconnect(UNetClient client, DisconnectPacket.DisconnectReason reason)
    {
        client.SendDisconnect(reason);
        RemoveClient(client, reason);
    }

    private void RemoveClient(UNetClient client, DisconnectPacket.DisconnectReason reason)
    {
        if (client.State == UNetClient.ConnectionState.Disconnected)
        {
            return;
        }

        client.State = UNetClient.ConnectionState.Disconnected;

        _clients.Remove(client);
        _eventListener.OnClientDisconnected(client, reason);
    }

    public void Send(IPEndPoint remoteEndPoint, byte[] data)
    {
        _udpClient?.Send(data, data.Length, remoteEndPoint);
    }

    internal void Send(IPEndPoint remoteEndPoint, LLNetworkWriter writer)
    {
        _udpClient?.Send(writer.WrittenMemory.Span, remoteEndPoint);
    }
}