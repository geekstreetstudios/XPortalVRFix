using System.Collections;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace XPortal
{
    public static class XPortalVRUI
    {
        private static Canvas xportalVrCanvas;

        public static bool IsXPortalLoaded()
        {
            try
            {
                var portalConfigPanelType = AccessTools.TypeByName("XPortal.UI.PortalConfigurationPanel");
                return portalConfigPanelType != null;
            }
            catch
            {
                return false;
            }
        }

        public static void PatchXPortalUI(Harmony harmony)
        {
            try
            {
                var portalConfigPanelType = AccessTools.TypeByName("XPortal.UI.PortalConfigurationPanel");
                if (portalConfigPanelType == null) return;

                var showMethod = AccessTools.Method(portalConfigPanelType, "Show");
                if (showMethod != null)
                {
                    harmony.Patch(showMethod, postfix: new HarmonyMethod(typeof(XPortalVRUI), nameof(OnUIShown)));
                    XPortalVRPatch.LogInfo("Successfully patched XPortal Show method for VR");
                }
            }
            catch (System.Exception e)
            {
                XPortalVRPatch.LogError($"Error patching XPortal: {e}");
            }
        }

        public static void OnUIShown()
        {
            XPortalVRPatch.LogInfo("=== XPORTAL UI SHOWN ===");
            XPortalVRPatch.Instance.StartCoroutine(CreateVRUICanvas());
        }

        private static IEnumerator CreateVRUICanvas()
        {
            yield return null;
            yield return new WaitForSeconds(0.1f);

            try
            {
                // Find the XPortal_MainPanel GameObject
                GameObject xportalPanel = GameObject.Find("XPortal_MainPanel");
                if (xportalPanel == null)
                {
                    XPortalVRPatch.LogError("XPortal_MainPanel not found");
                    yield break;
                }

                XPortalVRPatch.LogInfo($"Found XPortal_MainPanel: '{xportalPanel.name}'");

                // Create a dedicated VR canvas for XPortal
                if (xportalVrCanvas == null)
                {
                    CreateEpicLootStyleCanvas();
                }

                // Get VHVR instance
                var vrguiInstance = GetVHVRVRGUI();
                if (vrguiInstance != null)
                {
                    // Set up the canvas with VR camera
                    SetupCanvasForVR(xportalVrCanvas, vrguiInstance);
                }

                // Move the XPortal panel to our VR canvas
                xportalPanel.transform.SetParent(xportalVrCanvas.transform, false);

                // Reset panel position to center
                RectTransform panelRT = xportalPanel.GetComponent<RectTransform>();
                if (panelRT != null)
                {
                    panelRT.anchoredPosition = Vector2.zero;
                    panelRT.localPosition = Vector3.zero;
                    panelRT.localScale = Vector3.one;
                    XPortalVRPatch.LogInfo("Centered XPortal panel in VR canvas");
                }

                // Add our canvas to VHVR
                if (vrguiInstance != null)
                {
                    AddCanvasToVHVR(xportalVrCanvas, vrguiInstance);
                    XPortalVRPatch.LogInfo("XPortal VR canvas added to VHVR - should be centered like EpicLoot");
                }
            }
            catch (System.Exception e)
            {
                XPortalVRPatch.LogError($"Error creating VR UI: {e}");
            }
        }

        private static void CreateEpicLootStyleCanvas()
        {
            // Create a new GameObject for the VR canvas
            GameObject canvasGO = new GameObject("XPortal_VRCanvas");
            xportalVrCanvas = canvasGO.AddComponent<Canvas>();

            // Set up the canvas
            xportalVrCanvas.renderMode = RenderMode.WorldSpace;
            xportalVrCanvas.gameObject.layer = 5; // UI layer

            // Add CanvasScaler
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // Set RectTransform
            RectTransform rt = canvasGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1920, 1080); // Full screen size
            rt.anchoredPosition = Vector2.zero;
            rt.anchorMin = new Vector2(0.0f, 0.0f); // Bottom-left anchors
            rt.anchorMax = new Vector2(0.0f, 0.0f);
            rt.pivot = new Vector2(0.5f, 0.5f); // Centered pivot

            XPortalVRPatch.LogInfo("Created VR canvas for XPortal");
        }

        private static void SetupCanvasForVR(Canvas canvas, object vrguiInstance)
        {
            try
            {
                var vrguiType = AccessTools.TypeByName("ValheimVRMod.VRCore.UI.VRGUI");

                // Set VR camera
                var guiCameraField = AccessTools.Field(vrguiType, "_guiCamera");
                if (guiCameraField != null)
                {
                    var guiCamera = guiCameraField.GetValue(vrguiInstance) as Camera;
                    if (guiCamera != null)
                    {
                        canvas.worldCamera = guiCamera;
                        XPortalVRPatch.LogInfo($"Set VR camera: {guiCamera.name}");
                    }
                }

                // Set position to center
                RectTransform rt = canvas.GetComponent<RectTransform>();
                rt.position = new Vector3(960f, 540f, 0f); // Centered position

                // Set canvas dimensions to match VHVR
                var guiDimensionsField = AccessTools.Field(vrguiType, "GUI_DIMENSIONS");
                if (guiDimensionsField != null)
                {
                    Vector2 guiDimensions = (Vector2)guiDimensionsField.GetValue(null);
                    rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, guiDimensions.x);
                    rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, guiDimensions.y);
                    XPortalVRPatch.LogInfo($"Set canvas size to VHVR dimensions: {guiDimensions}");
                }

                XPortalVRPatch.LogInfo("Set up XPortal canvas for VR");
            }
            catch (System.Exception e)
            {
                XPortalVRPatch.LogError($"Error setting up canvas for VR: {e}");
            }
        }

        private static object GetVHVRVRGUI()
        {
            try
            {
                var vrguiType = AccessTools.TypeByName("ValheimVRMod.VRCore.UI.VRGUI");
                if (vrguiType == null) return null;

                var vrguiInstances = Resources.FindObjectsOfTypeAll(vrguiType);
                return vrguiInstances.Length > 0 ? vrguiInstances[0] : null;
            }
            catch (System.Exception e)
            {
                XPortalVRPatch.LogError($"Error getting VHVR VRGUI: {e}");
                return null;
            }
        }

        private static void AddCanvasToVHVR(Canvas canvas, object vrguiInstance)
        {
            try
            {
                var vrguiType = AccessTools.TypeByName("ValheimVRMod.VRCore.UI.VRGUI");
                var guiCanvasesField = AccessTools.Field(vrguiType, "_guiCanvases");
                var guiCanvases = guiCanvasesField?.GetValue(vrguiInstance) as System.Collections.IList;

                if (guiCanvases != null && !guiCanvases.Contains(canvas))
                {
                    guiCanvases.Add(canvas);
                    XPortalVRPatch.LogInfo($"Added XPortal VR canvas to VHVR _guiCanvases list");
                }
            }
            catch (System.Exception e)
            {
                XPortalVRPatch.LogWarning($"Error adding to VHVR list: {e}");
            }
        }
    }
}