using System.Reflection;
using Microsoft.Xna.Framework;
using PocketXNA.Core;

namespace PocketXNA.iOS;

/// <summary>Loads the imported game's assembly and runs its Game class with MonoGame iOS.</summary>
static class GameHost
{
    static Game? _running;

    public static void Launch(InstalledGame game)
    {
        if (_running is not null) return;

        // The game reads its files with relative paths: run from its imported folder.
        Environment.CurrentDirectory = game.RootPath;
        RedirectTitleContainer(game.RootPath);

        var loader = new GameLoader(game, name => name switch
        {
            "MonoGame.Framework" => typeof(Game).Assembly,
            "Steamworks.NET" => typeof(Steamworks.SteamAPI).Assembly,
            _ => null,
        });
        var asm = loader.Load();
        var type = GameLoader.FindGameType(asm, typeof(Game), game.Profile.GameTypeHint);

        _running = (Game)Activator.CreateInstance(type)!;
        _running.Content.RootDirectory = game.Profile.ContentRoot;
        _running.Run();
    }

    /// <summary>
    /// On iOS, MonoGame reads content from the app bundle (TitleContainer.Location).
    /// The player's files are in Documents, so we redirect this internal property.
    /// To be checked on the chosen MonoGame version; otherwise, a small patch in a MonoGame fork.
    /// </summary>
    static void RedirectTitleContainer(string root)
    {
        var prop = typeof(TitleContainer).GetProperty("Location", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (prop?.SetMethod is { } set) { set.Invoke(null, [root]); return; }
        var field = typeof(TitleContainer).GetField("<Location>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        field?.SetValue(null, root);
    }
}
