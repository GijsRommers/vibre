namespace VibeRe.Contracts;

public static class ServerProtocol
{
    public const string ReadinessPath = "/.well-known/vibe-re/server";
    public const int Version = 3;
    public const string Transport = "http";
}
