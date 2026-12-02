using System.Text.Json;

namespace PocketXNA.Core;

/// <summary>Describes how to detect and launch a MonoGame/XNA game imported by the player.</summary>
public sealed class GameProfile
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string[] RequiredFiles { get; set; } = [];
    public string[] GameAssemblyCandidates { get; set; } = [];
    public string? GameTypeHint { get; set; }
    public string ContentRoot { get; set; } = "Content";
    public Dictionary<string, string> AssemblyRedirects { get; set; } = new();
    public Dictionary<string, string> NativeLibraryMap { get; set; } = new();

    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static GameProfile Load(Stream s) =>
        JsonSerializer.Deserialize<GameProfile>(s, Json) ?? throw new InvalidDataException("Empty profile");
}
