namespace PortSentinel.Models;

public enum SignatureStatus
{
    Unknown,
    Signed,
    Unsigned
}

public sealed record ProcessMetadata(
    int Pid,
    DateTime StartTimeUtc,
    string? ExecutablePath,
    string? CommandLine,
    SignatureStatus SignatureStatus
);
