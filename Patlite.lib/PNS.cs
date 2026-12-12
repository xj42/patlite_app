using Microsoft.Extensions.Logging;
using System.Net.Sockets;

namespace Patlite.lib;

public enum UdpSendResult { Sent, HostUnavailable, Failed }

public interface IPNS
{
    bool send_pns(PatliteConfig cfg, PatlitePattern pattern);
    Task<bool> SendPnsAsync(PatliteConfig cfg, PatlitePattern pattern, CancellationToken cancellationToken = default);
    async Task<UdpSendResult> SendWithResultAsync(PatliteConfig cfg, PatlitePattern pattern, CancellationToken cancellationToken)
        => await SendPnsAsync(cfg, pattern, cancellationToken) ? UdpSendResult.Sent : UdpSendResult.Failed;
}

public class PNS : IPNS
{
    private readonly ILogger<PNS> _logger;
    private readonly IPatliteCommandBuilder _builder;
    public PNS(ILogger<PNS> logger, IPatliteCommandBuilder patliteCommandBuilder)
    {
        _logger = logger;
        _builder = patliteCommandBuilder;
    }
    public bool send_pns(PatliteConfig cfg, PatlitePattern pattern)
    {

        UdpClient udpClient = new UdpClient();

        try
        {
            // Convert the message string to a byte array
            var message = _builder.GenerateUDPMessage(pattern);

            // Send the data to the specified IP address and port
            udpClient.Send(message, message.Length, cfg.ip, cfg.port);
            
            _logger.LogDebug("Sent.");
            
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError($"Error sending UDP packet: {e.ToString()}");
            return false;
        }
        finally
        {
            udpClient.Close();
        }
    }
    public async Task<bool> SendPnsAsync(
          PatliteConfig cfg,
          PatlitePattern pattern,
          CancellationToken cancellationToken = default)
        => await SendWithResultAsync(cfg, pattern, cancellationToken) == UdpSendResult.Sent;

    public async Task<UdpSendResult> SendWithResultAsync(PatliteConfig cfg, PatlitePattern pattern,
        CancellationToken cancellationToken)
    {
        try
        {
            using var udpClient = new UdpClient();
            var message = await _builder.GenerateUDPMessageAsync(pattern, cancellationToken);

            await udpClient.SendAsync(message.AsMemory(), cfg.ip, cfg.port, cancellationToken);

            _logger?.LogDebug("Sent (async).");
            return UdpSendResult.Sent;
        }
        catch (SocketException ex)
        {
            _logger.LogWarning("UDP send to {Ip}:{Port} failed ({Code}): {Reason}",
                cfg.ip, cfg.port, ex.NativeErrorCode, ex.Message);
            return ex.SocketErrorCode is SocketError.HostDown or SocketError.HostUnreachable or SocketError.NetworkUnreachable
                ? UdpSendResult.HostUnavailable : UdpSendResult.Failed;
        }
        catch (OperationCanceledException)
        {
            _logger?.LogWarning("Send canceled.");
            return UdpSendResult.Failed;
        }
        catch (Exception e)
        {
            _logger?.LogError(e, "Error sending UDP packet (async)");
            return UdpSendResult.Failed;
        }
    }
}
