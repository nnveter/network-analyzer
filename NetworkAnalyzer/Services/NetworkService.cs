using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using NetworkAnalyzer.Models;

namespace NetworkAnalyzer.Services;

public static class NetworkService
{
    public static List<NetworkInterfaceInfo> GetNetworkInterfaces()
    {
        var interfaces = NetworkInterface.GetAllNetworkInterfaces();
        var result = new List<NetworkInterfaceInfo>();

        foreach (var ni in interfaces)
        {
            var ipProps = ni.GetIPProperties();
            var ipv4 = ipProps.UnicastAddresses
                .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork);

            result.Add(new NetworkInterfaceInfo
            {
                Name = ni.Name,
                Description = ni.Description,
                IpAddress = ipv4?.Address.ToString() ?? "N/A",
                SubnetMask = ipv4?.IPv4Mask?.ToString() ?? "N/A",
                MacAddress = FormatMac(ni.GetPhysicalAddress()),
                Status = ni.OperationalStatus.ToString(),
                Speed = FormatSpeed(ni.Speed),
                InterfaceType = ni.NetworkInterfaceType.ToString()
            });
        }

        return result;
    }

    public static UrlInfo ParseUrl(string rawInput)
    {
        var normalized = rawInput.Contains("://") ? rawInput : "https://" + rawInput;

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri))
            throw new UriFormatException(
                "Некорректный URL. Проверьте формат (например: example.com или https://example.com/path)");

        return new UrlInfo
        {
            OriginalUrl = rawInput,
            Scheme = uri.Scheme,
            Host = uri.Host,
            Port = uri.Port,
            Path = uri.AbsolutePath,
            Query = uri.Query,
            Fragment = uri.Fragment,
            AddressType = DetermineAddressType(uri.Host)
        };
    }

    public static async Task<string> PingHost(string host)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, 3000);
            return reply.Status == IPStatus.Success
                ? $"Успешно: {reply.RoundtripTime} мс (TTL: {reply.Options?.Ttl})"
                : $"Недоступен: {reply.Status}";
        }
        catch (Exception ex)
        {
            return $"Ошибка: {ex.Message}";
        }
    }

    public static async Task<string> GetDnsInfo(string host)
    {
        try
        {
            var entry = await Dns.GetHostEntryAsync(host);
            var addresses = string.Join("\n", entry.AddressList.Select(a =>
                $"  {a} ({a.AddressFamily})"));
            var aliases = entry.Aliases.Length > 0
                ? "\nПсевдонимы: " + string.Join(", ", entry.Aliases)
                : "";
            return $"Имя хоста: {entry.HostName}\nАдреса:\n{addresses}{aliases}";
        }
        catch (Exception ex)
        {
            return $"Ошибка DNS: {ex.Message}";
        }
    }

    public static string DetermineAddressType(string host)
    {
        if (!IPAddress.TryParse(host, out var ip))
        {
            try
            {
                var entry = Dns.GetHostEntry(host);
                ip = entry.AddressList.FirstOrDefault(a =>
                    a.AddressFamily == AddressFamily.InterNetwork
                    || a.AddressFamily == AddressFamily.InterNetworkV6);
                if (ip == null) return "Не удалось определить";
            }
            catch (SocketException)
            {
                return "Доменное имя (DNS недоступен)";
            }
        }

        if (IPAddress.IsLoopback(ip))
            return "Loopback";

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (ip.IsIPv6LinkLocal) return "Link-local (IPv6)";
            if (ip.IsIPv6SiteLocal) return "Локальный (IPv6)";
            var v6bytes = ip.GetAddressBytes();
            if ((v6bytes[0] & 0xFE) == 0xFC) return "Локальный ULA (IPv6)";
            return "Публичный (IPv6)";
        }

        var bytes = ip.GetAddressBytes();
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            if (bytes[0] == 10) return "Локальный (10.0.0.0/8)";
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                return "Локальный (172.16.0.0/12)";
            if (bytes[0] == 192 && bytes[1] == 168)
                return "Локальный (192.168.0.0/16)";
            if (bytes[0] == 169 && bytes[1] == 254)
                return "Link-local (APIPA)";
        }

        return "Публичный";
    }

    private static string FormatMac(PhysicalAddress mac)
    {
        var bytes = mac.GetAddressBytes();
        return bytes.Length == 0
            ? "N/A"
            : string.Join(":", bytes.Select(b => b.ToString("X2")));
    }

    private static string FormatSpeed(long speed)
    {
        if (speed <= 0) return "N/A";
        if (speed >= 1_000_000_000) return $"{speed / 1_000_000_000.0:F1} Гбит/с";
        if (speed >= 1_000_000) return $"{speed / 1_000_000.0:F1} Мбит/с";
        return $"{speed / 1_000.0:F1} Кбит/с";
    }
}
