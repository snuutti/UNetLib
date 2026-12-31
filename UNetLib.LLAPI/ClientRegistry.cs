using System.Net;

namespace UNetLib.LLAPI;

internal sealed class ClientRegistry
{
    private readonly UNetServer _server;

    private readonly Dictionary<IPEndPoint, UNetClient> _clients = new();

    private readonly Queue<ushort> _connectionIds = new();

    private int _nextConnectionId;

    public IReadOnlyCollection<UNetClient> Clients => _clients.Values;

    public ClientRegistry(UNetServer server)
    {
        _server = server;
    }

    public UNetClient? Get(IPEndPoint peer)
    {
        return _clients.GetValueOrDefault(peer);
    }

    public UNetClient Add(ConnectionRequest request)
    {
        var newConnectionId = GetNextConnectionId();
        var newSessionId = (ushort) Random.Shared.Next(1, ushort.MaxValue);

        var packet = request.Packet;
        var client = new UNetClient(_server, request.RemoteEndPoint, newConnectionId, packet.LocalConnectionId,
            newSessionId, packet.SessionId);
        _clients[request.RemoteEndPoint] = client;
        return client;
    }

    public bool Remove(UNetClient client)
    {
        if (!ReferenceEquals(Get(client.RemoteEndPoint), client))
        {
            return false;
        }

        _clients.Remove(client.RemoteEndPoint);
        _connectionIds.Enqueue(client.ConnectionId);
        return true;
    }

    public void Clear()
    {
        _clients.Clear();
        _connectionIds.Clear();
        _nextConnectionId = 0;
    }

    private ushort GetNextConnectionId()
    {
        if (_connectionIds.TryDequeue(out var id))
        {
            return id;
        }

        return (ushort) Interlocked.Increment(ref _nextConnectionId);
    }
}