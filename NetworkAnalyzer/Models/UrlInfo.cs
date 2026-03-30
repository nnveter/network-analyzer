namespace NetworkAnalyzer.Models;

public class UrlInfo
{
    public string OriginalUrl { get; init; } = string.Empty;
    public string Scheme { get; init; } = string.Empty;
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; }
    public string Path { get; init; } = string.Empty;
    public string Query { get; init; } = string.Empty;
    public string Fragment { get; init; } = string.Empty;
    public string AddressType { get; init; } = string.Empty;
    public DateTime CheckedAt { get; init; } = DateTime.Now;
}
