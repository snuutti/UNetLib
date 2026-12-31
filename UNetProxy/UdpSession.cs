using System.Net;
using System.Net.Sockets;
using Spectre.Console;
using UNetLib.LLAPI;

namespace UNetProxy;

public sealed class UdpSession : IDisposable
{
    private readonly IPEndPoint _clientEndPoint;
    private readonly IPEndPoint _targetEndPoint;
    private readonly UdpClient _clientListener;
    private readonly UdpClient _forwardingClient;
    private readonly CancellationTokenSource _cts;
    private readonly PacketLogger _packetLogger;
    private readonly SemaphoreSlim _logSemaphore = new(1, 1);

    public UdpSession(IPEndPoint clientEndPoint, IPEndPoint targetEndPoint, UdpClient clientListener,
        ConnectionConfig connectionConfig, CancellationTokenSource parentCts, ProxySettings settings)
    {
        _clientEndPoint = clientEndPoint;
        _targetEndPoint = targetEndPoint;
        _clientListener = clientListener;
        _forwardingClient = new UdpClient();
        _forwardingClient.Connect(targetEndPoint);
        _cts = CancellationTokenSource.CreateLinkedTokenSource(parentCts.Token);
        _packetLogger = new PacketLogger(connectionConfig, settings);

        _ = ReceiveLoopAsync();
    }

    private async Task ReceiveLoopAsync()
    {
        var ct = _cts.Token;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var result = await _forwardingClient.ReceiveAsync(ct);
                await OnPacketReceived(result.Buffer, false);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            AnsiConsole.WriteException(e);
        }
    }

    public async Task OnPacketReceived(byte[] buffer, bool fromClient)
    {
        await _logSemaphore.WaitAsync(_cts.Token);

        try
        {
            if (fromClient)
            {
                try
                {
                    LogPacket(buffer, true);
                }
                catch (Exception e)
                {
                    AnsiConsole.WriteException(e);
                }

                await _forwardingClient.SendAsync(buffer, buffer.Length);
            }
            else
            {
                try
                {
                    LogPacket(buffer, false);
                }
                catch (Exception e)
                {
                    AnsiConsole.WriteException(e);
                }

                await _clientListener.SendAsync(buffer, buffer.Length, _clientEndPoint);
            }
        }
        finally
        {
            _logSemaphore.Release();
        }
    }

    private void LogPacket(byte[] buffer, bool fromClient)
    {
        var from = _clientEndPoint;
        var to = _targetEndPoint;
        if (!fromClient)
        {
            (from, to) = (to, from);
        }

        _packetLogger.Write(buffer, from, to, fromClient);
    }

    public void Dispose()
    {
        _cts.Dispose();
        _forwardingClient.Dispose();
        _logSemaphore.Dispose();
    }
}