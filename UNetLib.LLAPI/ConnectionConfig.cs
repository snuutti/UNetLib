namespace UNetLib.LLAPI;

public class ConnectionConfig
{
    /// <summary>
    /// What should be maximum fragment size (in Bytes) for fragmented messages.
    /// </summary>
    public ushort FragmentSize { get; set; } = 500;
    /// <summary>
    /// How long (in ms) library will wait before it will consider connection as disconnected.
    /// </summary>
    public uint DisconnectTimeout { get; set; } = 2000;
    /// <summary>
    /// Timeout in ms between control protocol messages.
    /// </summary>
    public uint PingTimeout { get; set; } = 500;
    /// <summary>
    /// If it is true, connection will use 64 bit mask to acknowledge received reliable messages.
    /// </summary>
    public bool IsAcksLong { get; set; }
    public List<QosType> Channels { get; set; } = [];

    /// <summary>
    /// Return the QoS set for the given channel or throw an out of range exception.
    /// </summary>
    /// <param name="channelId">Index in array.</param>
    /// <returns>Channel QoS.</returns>
    public QosType GetChannel(byte channelId)
    {
        if (channelId >= Channels.Count)
        {
            return QosType.Unreliable;
        }

        return Channels[channelId];
    }
}