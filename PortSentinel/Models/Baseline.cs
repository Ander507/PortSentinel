namespace PortSentinel.Models;

public record Baseline(
    List<PortEntry> Ports,
    List<LanDevice> Devices,
    DateTime CreatedAt
);
