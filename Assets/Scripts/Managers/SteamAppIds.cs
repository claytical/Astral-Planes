#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

/// <summary>
/// Steam app ids. The demo is a separate Steam app from the full game. Stats (SteamStatNames),
/// Auto-Cloud and Steam Input are configured per app on the partner site, so each must be set up
/// on the demo app too.
/// </summary>
public static class SteamAppIds
{
    /// <summary>The full game. The demo's wishlist button opens this store page.</summary>
    public const uint FullGame = 3598920;

    /// <summary>The demo app. TODO: set this to the demo's app id from the partner site before
    /// uploading. While it is 0, a direct exe launch won't relaunch through Steam.</summary>
    public const uint Demo = 0;

    /// <summary>The app this build runs as, for SteamAPI.RestartAppIfNecessary. Built with the
    /// ASTRAL_DEMO scripting define, this is the demo.</summary>
#if ASTRAL_DEMO
    public const uint Current = Demo;
#else
    public const uint Current = FullGame;
#endif

    public const string FullGameStoreUrl = "https://store.steampowered.com/app/3598920/";
}

/// <summary>Opens the full game's store page so the player can wishlist it: the Steam overlay
/// when Steam is running, otherwise the browser.</summary>
public static class SteamStore
{
    public static void OpenFullGameStorePage()
    {
#if !DISABLESTEAMWORKS
        if (SteamManager.Initialized)
        {
            try
            {
                if (SteamUtils.IsOverlayEnabled())
                {
                    SteamFriends.ActivateGameOverlayToStore(new AppId_t(SteamAppIds.FullGame),
                        EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
                    return;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SteamStore] Overlay store page failed; opening the browser instead. " + e.Message);
            }
        }
#endif
        Application.OpenURL(SteamAppIds.FullGameStoreUrl);
    }
}
