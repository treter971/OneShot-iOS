namespace Steamworks;

// Minimal stub: every call succeeds and does nothing (Steam achievements, cloud and overlay disabled).
public static class SteamAPI
{
    public static bool Init() => true;
    public static bool RestartAppIfNecessary(AppId_t appId) => false;
    public static void RunCallbacks() { }
    public static void Shutdown() { }
    public static bool IsSteamRunning() => false;
}

public readonly struct AppId_t(uint value) { public readonly uint m_AppId = value; }

public static class SteamUserStats
{
    public static bool RequestCurrentStats() => true;
    public static bool SetAchievement(string name) => true;
    public static bool GetAchievement(string name, out bool achieved) { achieved = false; return true; }
    public static bool ClearAchievement(string name) => true;
    public static bool StoreStats() => true;
}

public static class SteamFriends
{
    public static string GetPersonaName() => "Player";
}

public static class SteamApps
{
    public static string GetCurrentGameLanguage() => "english";
}
