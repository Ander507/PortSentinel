namespace PortSentinel.Models;

public record PortEntry(
    int Port,
    Protocol Protocol,
    string? ProcessName,
    int? Pid,
    DateTime FirstSeen,
    PortStatus Status
);
