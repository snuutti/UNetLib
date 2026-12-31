using System.Drawing;
using System.Numerics;

namespace UNetLib.HLAPI.Tests;

public class ReaderWriterTests
{
    [Test]
    public async Task ReadWrite_Char_IsSymmetrical()
    {
        const char originalValue = 'A';
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadChar()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Byte_IsSymmetrical()
    {
        const byte originalValue = 123;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadByte()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_SByte_IsSymmetrical()
    {
        const sbyte originalValue = -100;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadSByte()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Boolean_IsSymmetrical()
    {
        var reader = ReadBack(writer => writer.Write(true));

        await Assert.That(reader.ReadBoolean()).IsTrue();
    }

    [Test]
    public async Task ReadWrite_ByteArray_IsSymmetrical()
    {
        var originalValue = new byte[] { 1, 2, 3, 4, 5 };
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadBytes(originalValue.Length)).IsEquivalentTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Int16_IsSymmetrical()
    {
        const short originalValue = 12345;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadInt16()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_UInt16_IsSymmetrical()
    {
        const ushort originalValue = 12345;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadUInt16()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Int32_IsSymmetrical()
    {
        const int originalValue = 123456789;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadInt32()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_UInt32_IsSymmetrical()
    {
        const uint originalValue = 123456789;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadUInt32()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Int64_IsSymmetrical()
    {
        const long originalValue = 1234567890123456789;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadInt64()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_UInt64_IsSymmetrical()
    {
        const ulong originalValue = 12345678901234567890;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadUInt64()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Float_IsSymmetrical()
    {
        const float originalValue = 123.456f;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadSingle()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Double_IsSymmetrical()
    {
        const double originalValue = 123.456789;
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadDouble()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_PackedUInt32_IsSymmetrical()
    {
        const uint originalValue = 300;
        var reader = ReadBack(writer => writer.WritePackedUInt32(originalValue));

        await Assert.That(reader.ReadPackedUInt32()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_PackedUInt64_IsSymmetrical()
    {
        const ulong originalValue = 70000;
        var reader = ReadBack(writer => writer.WritePackedUInt64(originalValue));

        await Assert.That(reader.ReadPackedUInt64()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_String_IsSymmetrical()
    {
        const string originalValue = "Hello, World!";
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadString()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Vector2_IsSymmetrical()
    {
        var originalValue = new Vector2(1.0f, 2.0f);
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadVector2()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Vector3_IsSymmetrical()
    {
        var originalValue = new Vector3(1.0f, 2.0f, 3.0f);
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadVector3()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Vector4_IsSymmetrical()
    {
        var originalValue = new Vector4(1.0f, 2.0f, 3.0f, 4.0f);
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadVector4()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Color_IsSymmetrical()
    {
        var originalValue = Color.FromArgb(255, 100, 150, 200);
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadColor()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Color32_IsSymmetrical()
    {
        var originalValue = Color.FromArgb(255, 100, 150, 200);
        var reader = ReadBack(writer => writer.Write(originalValue, asByte: true));

        await Assert.That(reader.ReadColor32()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Quaternion_IsSymmetrical()
    {
        var originalValue = new Quaternion(1.0f, 2.0f, 3.0f, 4.0f);
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadQuaternion()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Matrix4x4_IsSymmetrical()
    {
        var originalValue = new Matrix4x4(
            1.0f, 2.0f, 3.0f, 4.0f,
            5.0f, 6.0f, 7.0f, 8.0f,
            9.0f, 10.0f, 11.0f, 12.0f,
            13.0f, 14.0f, 15.0f, 16.0f);

        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadMatrix4x4()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_Bytes_IsSymmetrical()
    {
        var originalValue = new byte[] { 1, 2, 3, 4, 5 };
        var reader = ReadBack(writer => writer.WriteBytesFull(originalValue));

        await Assert.That(reader.ReadBytesAndSize()).IsEquivalentTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_NetworkInstanceId_IsSymmetrical()
    {
        var originalValue = new NetworkInstanceId(123456);
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadNetworkId()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_NetworkSceneId_IsSymmetrical()
    {
        var originalValue = new NetworkSceneId(654321);
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadSceneId()).IsEqualTo(originalValue);
    }

    [Test]
    public async Task ReadWrite_NetworkHash128_IsSymmetrical()
    {
        var guid = Guid.NewGuid();
        var originalValue = NetworkHash128.Parse(guid);
        var reader = ReadBack(writer => writer.Write(originalValue));

        await Assert.That(reader.ReadNetworkHash128()).IsEqualTo(originalValue);
    }

    private static NetworkReader ReadBack(Action<NetworkWriter> write)
    {
        var writer = new NetworkWriter();
        write(writer);

        return new NetworkReader(writer.ToArray());
    }
}