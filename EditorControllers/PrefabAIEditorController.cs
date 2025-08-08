using System;
using ColossalFramework.UI;
using UnityEngine;
using AssetEditorTools.Utils;
using System.Reflection;
using AssetEditorTools.Panels;

namespace AssetEditorTools.EditorControllers
{
	public class PrefabAIEditorController : MonoBehaviour
	{
		private ToolController m_toolController;
		private UIView m_view;

		private PrefabAIPanel prefabAIPanel;

		public void Start() 
		{
			m_view = UIView.GetAView();

			prefabAIPanel = m_view.FindUIComponent<PrefabAIPanel>("PrefabAIPanel");

			prefabAIPanel.m_PrefabAIApplyButton.eventClicked += ApplyNewAI;

			m_toolController = ToolsModifierControl.toolController;
			m_toolController.eventEditPrefabChanged += OnEditPrefabChanged;
        }

		// Sets the ItemClass dropdown box and the UICategory dropdown box to the currently loaded prefab and category.
		private void OnEditPrefabChanged(PrefabInfo info)
		{
            if(ShouldShowAIPanel())
            {
                prefabAIPanel.m_PrefabAIDropDown.selectedIndex = Array.IndexOf(prefabAIPanel.m_PrefabAIDropDown.items, info.GetAI().GetType().Name);
                prefabAIPanel.isVisible = true;
            }
            else
            {
                prefabAIPanel.m_PrefabAIDropDown.selectedIndex = -1;
                prefabAIPanel.isVisible = false;
            }
        }

		// Attempts to matches the selected item class name with an actual ItemClass.
		private void ApplyNewAI(UIComponent component, UIMouseEventParameter eventParam) 
		{
			ref PrefabInfo info = ref m_toolController.m_editPrefabInfo;
			if(info.GetAI().GetType().Name != prefabAIPanel.m_PrefabAIDropDown.selectedValue)
			{
				var index = PrefabAIPanel.prefabAIList.FindIndex(x => x.type.Name == prefabAIPanel.m_PrefabAIDropDown.selectedValue);

				var oldAI = info.GetComponent<PrefabAI>();
                DestroyImmediate(oldAI);
                var newAI = (PrefabAI)info.gameObject.AddComponent(PrefabAIPanel.prefabAIList[index].type);
                PrefabUtil.TryCopyAttributes(oldAI, newAI, false);

                InitializeAI(info, newAI);
				RefreshPropertiesPanel(info);
			}
		}

		private void RefreshPropertiesPanel(PrefabInfo prefabInfo) 
		{
			var decorationProperties = UIView.GetAView().FindUIComponent("FullScreenContainer").Find<UIPanel>("DecorationProperties");
			decorationProperties.GetType().InvokeMember("Refresh", BindingFlags.InvokeMethod | BindingFlags.NonPublic, null, decorationProperties, new object[] {prefabInfo});
		}

        private void InitializeAI(PrefabInfo info, PrefabAI newAI)
        {
            // Check the type of the PrefabInfo and cast your 'newAI' accordingly
            if (info is BuildingInfo buildingInfo)
            {
                buildingInfo.m_buildingAI = (BuildingAI)newAI;
                buildingInfo.m_buildingAI.m_info = buildingInfo;
            }
            else if (info is CitizenInfo citizenInfo)
            {
                citizenInfo.m_citizenAI = (CitizenAI)newAI;
                citizenInfo.m_citizenAI.m_info = citizenInfo;
            }
            else if (info is NetInfo netInfo)
            {
                netInfo.m_netAI = (NetAI)newAI;
                netInfo.m_netAI.m_info = netInfo;
            }
            else if (info is VehicleInfo vehicleInfo)
            {
                vehicleInfo.m_vehicleAI = (VehicleAI)newAI;
                vehicleInfo.m_vehicleAI.m_info = vehicleInfo;
            }
            // Add more types here as needed.
        }

        private bool ShouldShowAIPanel()
        {
            PrefabInfo info = m_toolController.m_editPrefabInfo;

            // Check if a prefab is even loaded
            if (info == null)
            {
                return false;
            }

            // Check if the loaded asset has a building AI
            if (info is BuildingInfo buildingInfo)
            {
                return buildingInfo.m_buildingAI != null;
            }

            // Check if the loaded asset has a citizen AI
            if (info is CitizenInfo citizenInfo)
            {
                return citizenInfo.m_citizenAI != null;
            }

            // Check if the loaded asset has a network AI
            if (info is NetInfo netInfo)
            {
                return netInfo.m_netAI != null;
            }

            // Check if the loaded asset has a vehicle AI
            if (info is VehicleInfo vehicleInfo)
            {
                return vehicleInfo.m_vehicleAI != null;
            }

            // For all other types (props, trees, etc.), no AI panel should be shown.
            return false;
        }

    }
}