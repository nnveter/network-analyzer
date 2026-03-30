namespace NetworkAnalyzer.Models;

public class NetworkInterfaceInfo
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string IpAddress { get; init; } = string.Empty;
    public string SubnetMask { get; init; } = string.Empty;
    public string MacAddress { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Speed { get; init; } = string.Empty;
    public string InterfaceType { get; init; } = string.Empty;
}
