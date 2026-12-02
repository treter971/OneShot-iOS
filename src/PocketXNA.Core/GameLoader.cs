using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace PocketXNA.Core;

/// <summary>
/// Charge l'assembly du jeu importé, redirige ses dépendances vers les versions
/// embarquées dans le launcher (MonoGame iOS, stub Steamworks) et mappe les DllImport
/// natifs (FMOD, SDL) vers les bibliothèques liées statiquement ("__Internal").
/// </summary>
public sealed class GameLoader
{
    readonly InstalledGame _game;
    readonly Func<string, Assembly?> _bundled;

    /// <param name="bundled">Retourne une assembly déjà embarquée par son nom (ex. typeof(Game).Assembly).</param>
    public GameLoader(InstalledGame game, Func<string, Assembly?> bundled)
    {
        _game = game; _bundled = bundled;
    }

    public Assembly Load()
    {
        AssemblyLoadContext.Default.Resolving += (ctx, name) =>
        {
            if (name.Name is { } n && _game.Profile.AssemblyRedirects.TryGetValue(n, out var target)
                && _bundled(target) is { } a)
                return a;                                         // version iOS embarquée, quelle que soit la version demandée
            var local = Path.Combine(_game.RootPath, name.Name + ".dll");
            return File.Exists(local) && ManagedPe.IsManaged(local) ? ctx.LoadFromAssemblyPath(local) : null;
        };

        var asm = AssemblyLoadContext.Default.LoadFromAssemblyPath(_game.AssemblyPath);
        NativeLibrary.SetDllImportResolver(asm, ResolveNative);
        return asm;
    }

    IntPtr ResolveNative(string lib, Assembly asm, DllImportSearchPath? path)
    {
        var key = Path.GetFileNameWithoutExtension(lib);
        if (_game.Profile.NativeLibraryMap.TryGetValue(key, out var mapped))
            return NativeLibrary.GetMainProgramHandle();          // symboles liés statiquement dans l'exécutable iOS
        return IntPtr.Zero;
    }

    /// <summary>Trouve la classe qui hérite de Microsoft.Xna.Framework.Game.</summary>
    public static Type FindGameType(Assembly asm, Type xnaGameBase, string? hint)
    {
        if (hint is not null && asm.GetType(hint) is { } t) return t;
        Type[] types;
        try { types = asm.GetTypes(); }
        catch (ReflectionTypeLoadException e) { types = e.Types.Where(x => x is not null).ToArray()!; }
        return types.FirstOrDefault(x => !x.IsAbstract && xnaGameBase.IsAssignableFrom(x))
               ?? throw new InvalidOperationException("Classe Game introuvable dans l'assembly du jeu.");
    }
}
