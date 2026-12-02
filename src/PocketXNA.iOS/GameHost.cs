using System.Reflection;
using Microsoft.Xna.Framework;
using PocketXNA.Core;

namespace PocketXNA.iOS;

/// <summary>Charge l'assembly du jeu importé et lance sa classe Game avec MonoGame iOS.</summary>
static class GameHost
{
    static Game? _running;

    public static void Launch(InstalledGame game)
    {
        if (_running is not null) return;

        // Le jeu lit ses fichiers en relatif : on se place dans son dossier importé.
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
    /// Sur iOS, MonoGame lit le contenu dans le bundle de l'app (TitleContainer.Location).
    /// Les fichiers du joueur sont dans Documents : on redirige cette propriété interne.
    /// À valider sur la version de MonoGame retenue ; sinon, petit patch du fork MonoGame.
    /// </summary>
    static void RedirectTitleContainer(string root)
    {
        var prop = typeof(TitleContainer).GetProperty("Location", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (prop?.SetMethod is { } set) { set.Invoke(null, [root]); return; }
        var field = typeof(TitleContainer).GetField("<Location>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        field?.SetValue(null, root);
    }
}
