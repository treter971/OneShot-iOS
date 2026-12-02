namespace PocketXNA.Core;

public sealed record InstalledGame(GameProfile Profile, string RootPath, string AssemblyPath);

public sealed record ValidationResult(bool Ok, string? AssemblyPath, IReadOnlyList<string> Problems);

/// <summary>
/// Gère les jeux importés dans le bac à sable de l'app (Documents/Games/&lt;id&gt;).
/// Rien n'est jamais téléchargé : la seule source est un dossier choisi par le joueur.
/// </summary>
public sealed class GameLibrary(string documentsRoot)
{
    public string GamesRoot { get; } = Path.Combine(documentsRoot, "Games");

    public static ValidationResult Validate(GameProfile profile, string folder)
    {
        var problems = new List<string>();
        foreach (var req in profile.RequiredFiles)
            if (!File.Exists(Path.Combine(folder, req)) && !Directory.Exists(Path.Combine(folder, req)))
                problems.Add($"Élément manquant : {req}");

        string? asm = profile.GameAssemblyCandidates
            .Select(c => Path.Combine(folder, c))
            .FirstOrDefault(p => File.Exists(p) && ManagedPe.IsManaged(p));
        if (asm is null)
            problems.Add("Aucune assembly .NET du jeu trouvée (le jeu est peut-être compilé en natif).");
        return new ValidationResult(problems.Count == 0, asm, problems);
    }

    /// <summary>Copie le dossier choisi par le joueur dans le bac à sable, puis le valide.</summary>
    public async Task<InstalledGame> ImportAsync(GameProfile profile, string sourceFolder,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var check = Validate(profile, sourceFolder);
        if (!check.Ok) throw new InvalidOperationException(string.Join("\n", check.Problems));

        var dest = Path.Combine(GamesRoot, profile.Id);
        var tmp = dest + ".importing";
        if (Directory.Exists(tmp)) Directory.Delete(tmp, true);

        var files = Directory.GetFiles(sourceFolder, "*", SearchOption.AllDirectories);
        for (int i = 0; i < files.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            var rel = Path.GetRelativePath(sourceFolder, files[i]);
            var target = Path.Combine(tmp, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await using (var src = File.OpenRead(files[i]))
            await using (var dst = File.Create(target))
                await src.CopyToAsync(dst, ct);
            progress?.Report((i + 1) / (double)files.Length);
        }

        if (Directory.Exists(dest)) Directory.Delete(dest, true);
        Directory.Move(tmp, dest);
        var asm = Path.Combine(dest, Path.GetRelativePath(sourceFolder, check.AssemblyPath!));
        return new InstalledGame(profile, dest, asm);
    }

    public InstalledGame? Find(GameProfile profile)
    {
        var dir = Path.Combine(GamesRoot, profile.Id);
        if (!Directory.Exists(dir)) return null;
        var v = Validate(profile, dir);
        return v.Ok ? new InstalledGame(profile, dir, v.AssemblyPath!) : null;
    }

    public void Remove(GameProfile profile)
    {
        var dir = Path.Combine(GamesRoot, profile.Id);
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
    }
}
