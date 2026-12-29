using System;
using System.Collections.Generic;
using AssetEditorTools.Utils;
using ColossalFramework.UI;
using HarmonyLib;

namespace AssetEditorTools.Patches
{
    /// <summary>
    /// Stops a save that would write a building part without its model.
    /// </summary>
    [HarmonyPatch(typeof(SaveAssetPanel), "SaveRoutine")]
    public static class SaveRoutinePatch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            return SaveCheck.CanSave(false);
        }
    }

    [HarmonyPatch(typeof(SaveAssetPanel), "AutoSave")]
    public static class AutoSavePatch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            return SaveCheck.CanSave(true);
        }
    }

    public static class SaveCheck
    {
        private static string lastEmptyWarning;

        private static string lastAutoSaveWarning;

        public static bool CanSave(bool autoSave)
        {
            try
            {
                var building = ToolsModifierControl.toolController?.m_editPrefabInfo as BuildingInfo;
                if (building == null || !BuildingMeshUtil.IsAssetEditor())
                {
                    return true;
                }

                var tooBig = new List<string>();
                var empty = new List<string>();
                BuildingMeshUtil.CheckBuilding(building, tooBig, empty);

                if (tooBig.Count > 0)
                {
                    var names = string.Join(", ", [.. tooBig]);
                    LogHelper.Error("Save stopped, too many vertices: {0}", names);
                    // Autosave runs again and again, so only show it once
                    if (!autoSave || lastAutoSaveWarning != names)
                    {
                        Show("The asset was not saved. These parts have too many vertices, so the game would save them without a model:\n" + names);
                    }
                    if (autoSave)
                    {
                        lastAutoSaveWarning = names;
                    }
                    return false;
                }

                if (empty.Count > 0)
                {
                    var names = string.Join(", ", [.. empty]);
                    LogHelper.Warning("Parts with an empty or unreadable model: {0}", names);
                    if (!autoSave && lastEmptyWarning != names)
                    {
                        lastEmptyWarning = names;
                        Show("The asset was not saved yet. The model of these parts is empty or can't be read, so they will be invisible:\n" + names + "\n\nSave again to save it anyway.");
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.Error("Checking the asset before saving failed: {0}", ex);
            }
            return true;
        }

        private static void Show(string message)
        {
            UIView.library.ShowModal<ExceptionPanel>("ExceptionPanel").SetMessage("Asset Editor Tools", message, false);
        }
    }
}
