using UNetLib.HLAPI.Messages;
using UNetLib.LLAPI;

namespace UNetLib.HLAPI;

public static class ClientExtensions
{
    public static void SendReliable(this UNetClient client, short type, IMessageBase message)
    {
        client.SendByChannel(type, message, Channels.DefaultReliable);
    }

    public static void SendReliable(this UNetClient client, short type, NetworkWriter networkWriter)
    {
        client.SendByChannel(type, networkWriter, Channels.DefaultReliable);
    }

    public static void SendUnreliable(this UNetClient client, short type, IMessageBase message)
    {
        client.SendByChannel(type, message, Channels.DefaultUnreliable);
    }

    public static void SendUnreliable(this UNetClient client, short type, NetworkWriter networkWriter)
    {
        client.SendByChannel(type, networkWriter, Channels.DefaultUnreliable);
    }

    public static void SendByChannel(this UNetClient client, short type, IMessageBase message, byte channelId)
    {
        var msgWriter = new NetworkWriter();
        message.Serialize(msgWriter);
        client.SendByChannel(type, msgWriter, channelId);
    }

    public static void SendByChannel(this UNetClient client, short type, NetworkWriter networkWriter, byte channelId)
    {
        var msgBuffer = networkWriter.ToArray();
        var size = (ushort) msgBuffer.Length;

        var writer = new NetworkWriter();
        writer.Write(size);
        writer.Write(type);
        writer.Write(msgBuffer);

        client.SendByChannel(writer.ToArray(), channelId);
    }
}