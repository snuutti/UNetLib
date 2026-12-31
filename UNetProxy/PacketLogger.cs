using System.Net;
using Spectre.Console;
using UNetLib.HLAPI;
using UNetLib.HLAPI.Messages;
using UNetLib.LLAPI;
using UNetLib.LLAPI.Packet;
using UNetLib.LLAPI.Utils;

namespace UNetProxy;

internal sealed class PacketLogger
{
    private readonly ConnectionConfig _config;

    private readonly ProxySettings _settings;

    public PacketLogger(ConnectionConfig config, ProxySettings settings)
    {
        _config = config;
        _settings = settings;
    }

    public void Write(byte[] buffer, IPEndPoint from, IPEndPoint to, bool fromClient)
    {
        var direction = fromClient ? "[[CLIENT -> SERVER]]" : "[[SERVER -> CLIENT]]";
        var route = $"[[{DateTime.Now:HH:mm:ss}]] {direction} From {from} To {to} ({buffer.Length} bytes)";

        var reader = new LLNetworkReader(buffer);
        var connectionId = reader.ReadUInt16();
        if (connectionId == 0)
        {
            WriteSystemPacket(reader, route);
            return;
        }

        var header = ReadDataHeader(reader, connectionId);
        if (reader.IsAtEnd)
        {
            if (_settings.LogAcks)
            {
                AnsiConsole.MarkupLine($"[green]{route} (Acknowledge Packet)[/]\n{header}");
            }

            return;
        }

        AnsiConsole.MarkupLine($"[green]{route} (User Packet)[/]\n{header}");

        while (!reader.IsAtEnd)
        {
            WriteUserPacket(reader);
        }
    }

    private string ReadDataHeader(LLNetworkReader reader, ushort connectionId)
    {
        var packetId = reader.ReadUInt16();
        var sessionId = reader.ReadUInt16();

        var header = $"ConnectionId={connectionId}, PacketId={packetId}, SessionId={sessionId}";

        if (_config.Channels.Exists(ChannelUtils.IsChannelReliable))
        {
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

            header += $", AckMessageId={ackMessageId}, Acks={string.Join(", ", acks)}";
        }

        return header;
    }

    private void WriteSystemPacket(LLNetworkReader reader, string route)
    {
        var type = reader.ReadEnum<SystemPacket.SystemRequestType>();
        reader.Position = 0;
        if (type == SystemPacket.SystemRequestType.Ping && !_settings.LogPings)
        {
            return;
        }

        SystemPacket? packet = type switch
        {
            SystemPacket.SystemRequestType.ConnectRequest => new ConnectPacket(),
            SystemPacket.SystemRequestType.Disconnect => new DisconnectPacket(),
            SystemPacket.SystemRequestType.Ping => new PingPacket(),
            _ => null
        };

        if (packet == null)
        {
            AnsiConsole.MarkupLine($"[red]{route} (Unknown System Packet: {type})[/]");
            return;
        }

        packet.Deserialize(reader);
        AnsiConsole.MarkupLine($"[blue]{route} ({type})[/]\n{packet}");
    }

    private void WriteUserPacket(LLNetworkReader reader)
    {
        var start = reader.Position;
        var channelId = reader.ReadByte();
        if (channelId >= _config.Channels.Count)
        {
            AnsiConsole.MarkupLine($"[red]Invalid ChannelId={channelId}[/]");
            return;
        }

        var size = reader.ReadUInt16();
        var end = start + size;

        var qosType = _config.GetChannel(channelId);
        var info = ReadUserPacketHeader(reader, channelId, qosType, out var partial);

        if (partial)
        {
            AnsiConsole.WriteLine($"{info}, PayloadBytes={end - reader.Position}");
            return;
        }

        AnsiConsole.WriteLine(info);

        var bytes = reader.ReadBytes((int) (end - reader.Position));
        WriteUserPacketPayload(bytes);
    }

    private string ReadUserPacketHeader(LLNetworkReader reader, byte channelId, QosType qosType, out bool partial)
    {
        var reliable = ChannelUtils.IsChannelReliable(qosType);
        var sequenced = ChannelUtils.IsChannelSequenced(qosType);
        var fragmented = ChannelUtils.IsChannelFragmented(qosType);

        var info = $"ChannelId={channelId}/{qosType}";

        if (reliable)
        {
            var messageId = reader.ReadUInt16();
            info += $", MessageId={messageId}";
        }

        if (sequenced)
        {
            var sequenceId = reader.ReadUInt16();
            info += $", OrderedMessageId={sequenceId}";
        }

        partial = false;

        if (!fragmented)
        {
            return info;
        }

        var groupId = reader.ReadByte();
        var fragmentIndex = reader.ReadByte();
        var totalFragments = reader.ReadByte();
        partial = totalFragments != 1;

        return $"{info}, FragmentGroupId={groupId}, FragmentId={fragmentIndex}, TotalFragments={totalFragments}";
    }

    private void WriteUserPacketPayload(byte[] bytes)
    {
        var payload = new NetworkReader(bytes);

        while (payload.Length - payload.Position >= 4)
        {
            var size = payload.ReadInt16();
            var type = payload.ReadInt16();

            if (size > payload.Length - payload.Position)
            {
                break;
            }

            var messageBytes = payload.ReadBytes(size);
            WriteMessage(type, messageBytes);
        }
    }

    private void WriteMessage(short type, byte[] bytes)
    {
        var reader = new NetworkReader(bytes);

        if (type is MsgType.Command or MsgType.UpdateVars)
        {
            string prefix;
            string name;
            if (type == MsgType.Command)
            {
                var cmdHash = (int) reader.ReadPackedUInt32();
                prefix = $"Server Command: CmdHash={cmdHash}, ";
                name = "CmdBuffer";
            }
            else
            {
                prefix = "UpdateVars: ";
                name = "VarBuffer";
            }

            var netId = reader.ReadNetworkId();
            var data = "";
            if (reader.Position < reader.Length)
            {
                data = BitConverter.ToString(bytes, (int)reader.Position);
            }

            AnsiConsole.WriteLine($"  {prefix}NetId={netId}, {name}={data}");
            return;
        }

        IMessageBase? message = type switch
        {
            MsgType.ObjectDestroy or MsgType.ObjectHide => new ObjectDestroyMessage(),
            MsgType.ObjectSpawn => new ObjectSpawnMessage(),
            MsgType.Owner => new OwnerMessage(),
            MsgType.ObjectSpawnScene => new ObjectSpawnSceneMessage(),
            MsgType.SpawnFinished => new ObjectSpawnFinishedMessage(),
            MsgType.CRC => new CrcMessage(),
            MsgType.Error => new ErrorMessage(),
            MsgType.Ready => new ReadyMessage(),
            MsgType.NotReady => new NotReadyMessage(),
            MsgType.AddPlayer => new AddPlayerMessage(),
            MsgType.RemovePlayer => new RemovePlayerMessage(),
            MsgType.Scene => new StringMessage(),
            MsgType.LobbyReadyToBegin => new LobbyReadyToBeginMessage(),
            MsgType.LobbySceneLoaded => new IntegerMessage(),
            MsgType.LobbyAddPlayerFailed => new EmptyMessage(),
            _ => null
        };

        if (message == null)
        {
            AnsiConsole.WriteLine($"  HLAPI Message: Size={bytes.Length}, MsgType={type}, MsgBuffer={BitConverter.ToString(bytes)}");
            return;
        }

        message.Deserialize(reader);
        AnsiConsole.WriteLine($"  HLAPI Message: {message}");
    }
}