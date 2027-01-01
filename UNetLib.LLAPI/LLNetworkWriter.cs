using System.Net;

namespace UNetLib.LLAPI;

public class LLNetworkWriter
{
    private readonly MemoryStream _stream;
    private readonly BinaryWriter _writer;

    public ReadOnlyMemory<byte> WrittenMemory => _stream.GetBuffer().AsMemory(0, (int) _stream.Length);

    public LLNetworkWriter()
    {
        _stream = new MemoryStream();
        _writer = new BinaryWriter(_stream);
    }

    public void Reset()
    {
        _stream.Position = 0;
        _stream.SetLength(0);
    }

    public byte[] ToArray()
    {
        return _stream.ToArray();
    }

    public void Write(byte value)
    {
        _writer.Write(value);
    }

    public void Write(byte[] value)
    {
        _writer.Write(value);
    }

    public void Write<T>(T value) where T : Enum
    {
        _writer.Write(Convert.ToByte(value));
    }

    public void Write(ushort value)
    {
        _writer.Write((ushort) IPAddress.HostToNetworkOrder((short) value));
    }

    public void Write(uint value)
    {
        _writer.Write((uint) IPAddress.HostToNetworkOrder((int) value));
    }
}