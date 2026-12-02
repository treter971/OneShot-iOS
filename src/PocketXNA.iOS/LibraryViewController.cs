using Foundation;
using PocketXNA.Core;
using UIKit;
using UniformTypeIdentifiers;

namespace PocketXNA.iOS;

/// <summary>Liste des jeux pris en charge : Importer (dossier via Fichiers) ou Jouer.</summary>
public sealed class LibraryViewController(GameLibrary library, List<GameProfile> profiles)
    : UITableViewController(UITableViewStyle.InsetGrouped), IUIDocumentPickerDelegate
{
    GameProfile? _pending;

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();
        Title = "Mes jeux";
        TableView.RegisterClassForCellReuse(typeof(UITableViewCell), "c");
    }

    public override void ViewWillAppear(bool animated) { base.ViewWillAppear(animated); TableView.ReloadData(); }

    public override nint RowsInSection(UITableView tv, nint section) => profiles.Count;

    public override string TitleForFooter(UITableView tv, nint section) =>
        "Importe le dossier du jeu depuis TA copie achetée (Fichiers, AirDrop ou Finder → PocketXNA). " +
        "Aucun fichier de jeu n'est inclus ni téléchargé par l'app.";

    public override UITableViewCell GetCell(UITableView tv, NSIndexPath ip)
    {
        var p = profiles[ip.Row];
        var cell = tv.DequeueReusableCell("c", ip);
        var cfg = UIListContentConfiguration.SubtitleCellConfiguration;
        cfg.Text = p.DisplayName;
        cfg.SecondaryText = library.Find(p) is null ? "Non importé : toucher pour importer" : "Prêt : toucher pour jouer";
        cell.ContentConfiguration = cfg;
        return cell;
    }

    public override void RowSelected(UITableView tv, NSIndexPath ip)
    {
        tv.DeselectRow(ip, true);
        var p = profiles[ip.Row];
        if (library.Find(p) is { } game) { GameHost.Launch(game); return; }

        _pending = p;
        var picker = new UIDocumentPickerViewController([UTTypes.Folder], asCopy: false) { Delegate = this };
        PresentViewController(picker, true, null);
    }

    [Export("documentPicker:didPickDocumentsAtURLs:")]
    public async void DidPickDocuments(UIDocumentPickerViewController c, NSUrl[] urls)
    {
        if (_pending is null || urls.Length == 0) return;
        var url = urls[0];
        bool scoped = url.StartAccessingSecurityScopedResource();
        try
        {
            Title = "Import…";
            await library.ImportAsync(_pending, url.Path!, new Progress<double>(v => Title = $"Import {v:P0}"));
            Alert("Import terminé", $"{_pending.DisplayName} est prêt.");
        }
        catch (Exception e) { Alert("Import impossible", e.Message); }
        finally
        {
            if (scoped) url.StopAccessingSecurityScopedResource();
            Title = "Mes jeux"; TableView.ReloadData();
        }
    }

    void Alert(string t, string m)
    {
        var a = UIAlertController.Create(t, m, UIAlertControllerStyle.Alert);
        a.AddAction(UIAlertAction.Create("OK", UIAlertActionStyle.Default, null));
        PresentViewController(a, true, null);
    }
}
