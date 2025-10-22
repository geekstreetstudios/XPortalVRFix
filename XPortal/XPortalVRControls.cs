using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace XPortal
{
    public static class XPortalVRControls
    {
        private static Coroutine _inputCoroutine;

        // Cached reflection results to avoid expensive lookups every frame
        private static System.Type _vrControlsType;
        private static System.Reflection.PropertyInfo _instanceProperty;
        private static System.Reflection.MethodInfo _getButtonDownMethod;
        private static bool _reflectionCached = false;

        public static void Initialize(Canvas canvas)
        {
            // Stop any existing input coroutine
            if (_inputCoroutine != null)
            {
                XPortalVRPatch.Instance.StopCoroutine(_inputCoroutine);
                _inputCoroutine = null;
            }

            // Cache reflection results once
            CacheReflection();

            _inputCoroutine = XPortalVRPatch.Instance.StartCoroutine(WaitForVRInput());
            XPortalVRPatch.LogInfo("XPortal VR controls initialized");
        }

        private static void CacheReflection()
        {
            if (_reflectionCached) return;

            try
            {
                _vrControlsType = AccessTools.TypeByName("ValheimVRMod.VRCore.UI.VRControls");
                if (_vrControlsType != null)
                {
                    _instanceProperty = AccessTools.Property(_vrControlsType, "instance");
                    if (_instanceProperty != null)
                    {
                        _getButtonDownMethod = AccessTools.Method(_vrControlsType, "GetButtonDown");
                    }
                }
                _reflectionCached = true;
                XPortalVRPatch.LogInfo("VR controls reflection cached");
            }
            catch (System.Exception e)
            {
                XPortalVRPatch.LogError($"Error caching reflection: {e}");
            }
        }

        private static IEnumerator WaitForVRInput()
        {
            // Just wait for the VR button press - no need to check canvas state
            while (true)
            {
                yield return null;

                try
                {
                    // Check for VR menu buttons
                    if (IsVRMenuButtonPressed())
                    {
                        XPortalVRPatch.LogInfo("VR button pressed - closing XPortal UI");
                        CloseXPortalUI();
                        yield break;
                    }
                }
                catch (System.Exception e)
                {
                    XPortalVRPatch.LogError($"Error in VR input check: {e}");
                }
            }
        }

        private static bool IsVRMenuButtonPressed()
        {
            if (!_reflectionCached || _vrControlsType == null || _instanceProperty == null || _getButtonDownMethod == null)
                return false;

            try
            {
                var vrControlsInstance = _instanceProperty.GetValue(null);
                if (vrControlsInstance != null)
                {
                    // Check both menu and inventory buttons using cached method
                    bool menuPressed = (bool)_getButtonDownMethod.Invoke(vrControlsInstance, new object[] { "JoyMenu" });
                    bool inventoryPressed = (bool)_getButtonDownMethod.Invoke(vrControlsInstance, new object[] { "Inventory" });

                    return menuPressed || inventoryPressed;
                }
            }
            catch (System.Exception e)
            {
                XPortalVRPatch.LogError($"Error checking VR menu button: {e}");
            }

            return false;
        }

        private static void CloseXPortalUI()
        {
            try
            {
                // Directly call XPortal's Hide method - same as pressing Escape or Cancel
                var portalConfigPanelType = AccessTools.TypeByName("XPortal.UI.PortalConfigurationPanel");
                var hideMethod = AccessTools.Method(portalConfigPanelType, "Hide");

                if (hideMethod != null)
                {
                    hideMethod.Invoke(null, null);
                    XPortalVRPatch.LogInfo("Successfully called XPortal Hide() method");
                }
                else
                {
                    XPortalVRPatch.LogError("Could not find XPortal Hide method");
                }
            }
            catch (System.Exception e)
            {
                XPortalVRPatch.LogError($"Error closing XPortal UI: {e}");
            }

            Cleanup();
        }

        private static void Cleanup()
        {
            if (_inputCoroutine != null)
            {
                XPortalVRPatch.Instance.StopCoroutine(_inputCoroutine);
                _inputCoroutine = null;
            }
            // Removed the "XPortal VR controls cleaned up" log message to match EpicLoot pattern
        }
    }
}