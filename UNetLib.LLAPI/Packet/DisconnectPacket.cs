namespace UNetLib.LLAPI.Packet;

/// <summary>
/// Sent by either the client or server to terminate a connection.
/// </summary>
public class DisconnectPacket : SystemPacket
{
    public uint LibVersion { get; set; }
    public DisconnectReason Reason { get; set; }

    public override void Serialize(LLNetworkWriter writer)
    {
        base.Serialize(writer);
        writer.Write(LibVersion);
        writer.Write(Reason);
    }

    public override void Deserialize(LLNetworkReader reader)
    {
        base.Deserialize(reader);
        LibVersion = reader.ReadUInt32();
        Reason = reader.ReadEnum<DisconnectReason>();
    }

    public override string ToString()
    {
        return $"{base.ToString()}, LibVersion={LibVersion}, Reason={Reason}";
    }

    public enum DisconnectReason : byte
    {
        /// <summary>
        /// The operation completed successfully.
        /// </summary>
        Ok,
        /// <summary>
        /// The specified host not available.
        /// </summary>
        WrongHost,
        /// <summary>
        /// The specified connectionId doesn't exist.
        /// </summary>
        WrongConnection,
        /// <summary>
        /// The specified channel doesn't exist.
        /// </summary>
        WrongChannel,
        /// <summary>
        /// Not enough resources are available to process this request.
        /// </summary>
        NoResources,
        /// <summary>
        /// Not a data message.
        /// </summary>
        BadMessage,
        /// <summary>
        /// Connection timed out.
        /// </summary>
        Timeout,
        /// <summary>
        /// The message is too long to fit the buffer.
        /// </summary>
        MessageToLong,
        /// <summary>
        /// Operation is not supported.
        /// </summary>
        WrongOperation,
        /// <summary>
        /// The protocol versions are not compatible. Check your library versions.
        /// </summary>
        VersionMismatch,
        /// <summary>
        /// The ConnectionConfig does not match the other endpoint.
        /// </summary>
        CRCMismatch,
        /// <summary>
        /// The address supplied to connect to was invalid or could not be resolved.
        /// </summary>
        DNSFailure
    }
}