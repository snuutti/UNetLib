using UNetLib.LLAPI.Packet;

namespace UNetLib.LLAPI.Tests;

public class ReaderWriterTests
{
    [Test]
    public async Task ReadWrite_Byte_IsSymmetrical()
    {
        const byte originalValue = 123;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadByte()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_ByteArray_IsSymmetrical()
    {
        var originalValue = new byte[] { 1, 2, 3, 4, 5 };
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadBytes(originalValue.Length)).IsEquivalentTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Enum_IsSymmetrical()
    {
        const SystemPacket.SystemRequestType originalValue = SystemPacket.SystemRequestType.Ping;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadEnum<SystemPacket.SystemRequestType>()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_UInt16_IsSymmetrical()
    {
        const ushort originalValue = 54321;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadUInt16()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_UInt32_IsSymmetrical()
    {
        const uint originalValue = 1234567890;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadUInt32()).IsEqualTo(originalValue);
    }

    private static LLNetworkReader ReadBack(Action<LLNetworkWriter> write)
    {
        var writer = new LLNetworkWriter();
        write(writer);

        return new LLNetworkReader(writer.ToArray());
    }
}