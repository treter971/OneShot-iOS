using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace PocketXNA.Core;

/// <summary>
/// Loads the imported game's assembly, redirects its dependencies to the versions
/// bundled in the launcher (MonoGame iOS, Steamworks stub) and maps native DllImports
/// (FMOD, SDL) to the statically linked libraries ("__Internal").
/// </summary>
public sealed class GameLoader
{
    readonly InstalledGame _game;
    readonly Func<string, Assembly?> _bundled;

    /// <param name="bundled">Returns an already bundled assembly by name (e.g. typeof(Game).Assembly).</param>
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
                return a;                                         // bundled iOS version, whatever version was requested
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
            return NativeLibrary.GetMainProgramHandle();          // symbols statically linked into the iOS executable
        return IntPtr.Zero;
    }

    /// <summary>Finds the class that derives from Microsoft.Xna.Framework.Game.</summary>
    public static Type FindGameType(Assembly asm, Type xnaGameBase, string? hint)
    {
        if (hint is not null && asm.GetType(hint) is { } t) return t;
        Type[] types;
        try { types = asm.GetTypes(); }
        catch (ReflectionTypeLoadException e) { types = e.Types.Where(x => x is not null).ToArray()!; }
        return types.FirstOrDefault(x => !x.IsAbstract && xnaGameBase.IsAssignableFrom(x))
               ?? throw new InvalidOperationException("No Game class found in the game assembly.");
    }
}
