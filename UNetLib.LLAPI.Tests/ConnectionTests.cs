using UNetLib.LLAPI.Utils;

namespace UNetLib.LLAPI.Tests;

public class ConnectionTests
{
    [Test]
    public async Task ConnectionUtils_CalculateRemoteSessionId_ReturnsCorrectValue()
    {
        const ushort clientSessionId = 0x1234;
        var remoteSessionId = ConnectionUtils.CalculateRemoteSessionId(clientSessionId);

        await Assert.That(remoteSessionId).IsEqualTo(0x3412);
    }
}