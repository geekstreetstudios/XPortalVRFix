using System.Collections;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using static BepInEx.BepInDependency;

[BepInPlugin("XPortalVRFix", "XPortal VR Fix", "1.0.0")]
[BepInDependency("ValheimVRMod", DependencyFlags.SoftDependency)]
[BepInDependency("randyknapp.mods.xportal", DependencyFlags.SoftDependency)]
public class XPortalVRPatch : BaseUnityPlugin
{
    public static ConfigEntry<bool> EnableVRFix;
    public static ConfigEntry<bool> DebugMode;
    public static XPortalVRPatch Instance;

    private Harmony _harmony;
    private bool _xportalLoaded = false;

    public new ManualLogSource Logger => base.Logger;

    void Awake()
    {
        Instance = this;

        EnableVRFix = Config.Bind("General", "Enable VR Fix", true, "Enable VR UI fixes for XPortal");
        DebugMode = Config.Bind("General", "Debug Mode", false, "Enable debug logging (for testing only)");

        if (EnableVRFix.Value)
        {
            _harmony = new Harmony("XPortalVRFix");
            StartCoroutine(WaitForXPortalAndPatch());
        }
    }

    void OnDestroy()
    {
        _harmony?.UnpatchSelf();
    }

    private IEnumerator WaitForXPortalAndPatch()
    {
        if (!EnableVRFix.Value)
        {
            LogInfo("XPortal VR Fix is disabled in configuration");
            yield break;
        }

        int maxAttempts = 60; // 60 seconds max
        int attempts = 0;

        while (attempts < maxAttempts && !_xportalLoaded)
        {
            yield return new WaitForSeconds(1f);
            attempts++;

            // Check if XPortal is now loaded
            if (XPortal.XPortalVRUI.IsXPortalLoaded())
            {
                _xportalLoaded = true;
                ApplyPatches();

                if (DebugMode.Value)
                    LogInfo("XPortal detected, patches applied!");
                yield break;
            }

            if (attempts % 10 == 0 && DebugMode.Value) // Log every 10 seconds
            {
                LogInfo($"Waiting for XPortal... ({attempts}s)");
            }
        }

        if (!_xportalLoaded && DebugMode.Value)
        {
            LogWarning("XPortal not detected after waiting. VR UI fix will not be active.");
        }
    }

    private void ApplyPatches()
    {
        try
        {
            XPortal.XPortalVRUI.PatchXPortalUI(_harmony);

            if (DebugMode.Value)
                LogInfo("XPortal VR UI patches applied successfully");
        }
        catch (System.Exception e)
        {
            LogError($"Error applying patches: {e}");
        }
    }

    public static void LogInfo(string message)
    {
        if (DebugMode.Value)
        {
            Instance.Logger.LogInfo(message);
        }
    }

    public static void LogWarning(string message)
    {
        if (DebugMode.Value)
        {
            Instance.Logger.LogWarning(message);
        }
    }

    public static void LogError(string message)
    {
        // Always log errors, even when debug mode is off
        Instance.Logger.LogError(message);
    }
}