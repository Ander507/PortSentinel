namespace PortSentinel.Models;

public record LanDevice(
    string IpAddress,
    string MacAddress,
    DateTime FirstSeen,
    PortStatus Status
);
