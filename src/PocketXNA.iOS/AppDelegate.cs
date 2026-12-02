using Foundation;
using PocketXNA.Core;
using UIKit;

namespace PocketXNA.iOS;

[Register(nameof(AppDelegate))]
public sealed class AppDelegate : UIApplicationDelegate
{
    public override UIWindow? Window { get; set; }

    public override bool FinishedLaunching(UIApplication app, NSDictionary? options)
    {
        var docs = NSFileManager.DefaultManager.GetUrls(NSSearchPathDirectory.DocumentDirectory, NSSearchPathDomain.User)[0].Path!;
        var library = new GameLibrary(docs);
        var profiles = Directory.GetFiles(Path.Combine(NSBundle.MainBundle.ResourcePath, "Profiles"), "*.json")
            .Select(p => { using var s = File.OpenRead(p); return GameProfile.Load(s); })
            .ToList();

        Window = new UIWindow(UIScreen.MainScreen.Bounds)
        {
            RootViewController = new UINavigationController(new LibraryViewController(library, profiles))
        };
        Window.MakeKeyAndVisible();
        return true;
    }
}
