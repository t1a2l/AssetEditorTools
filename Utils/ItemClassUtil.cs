using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AssetEditorTools.Panels;
using AssetEditorTools.Panels.GroupContainer;
using ColossalFramework.UI;

namespace AssetEditorTools.Utils
{
    /// <summary>
    /// Only the name of an ItemClass is saved with an asset and the class is shared by all assets that use it,
    /// so a class is never changed. The asset gets another existing class instead.
    /// </summary>
    public static class ItemClassUtil
    {
        public static ItemClass GetClass(PrefabInfo info)
        {
            return info switch
            {
                BuildingInfo building => building.m_class,
                NetInfo net => net.m_class,
                PropInfo prop => prop.m_class,
                TransportInfo transport => transport.m_class,
                TreeInfo tree => tree.m_class,
                VehicleInfo vehicle => vehicle.m_class,
                _ => null
            };
        }

        /// <summary>
        /// Gives the asset the class that has the Service, SubService and Level that are selected in the panels.
        /// </summary>
        public static void ApplySelection()
        {
            var info = ToolsModifierControl.toolController.m_editPrefabInfo;
            var current = GetClass(info);
            if (current == null)
            {
                return;
            }

            var view = UIView.GetAView();
            var service = view.FindUIComponent<ServicePanel>("ServicePanel").m_serviceDropDown.selectedValue;
            var subService = view.FindUIComponent<SubServicePanel>("SubServicePanel").m_subServiceDropDown.selectedValue;
            var level = view.FindUIComponent<LevelPanel>("LevelPanel").m_levelDropDown.selectedValue;
            if (string.IsNullOrEmpty(service) || string.IsNullOrEmpty(subService) || string.IsNullOrEmpty(level))
            {
                MessageUtil.Show("Nothing was changed. Choose a Service, a SubService and a Level first.");
                return;
            }

            var classes = GetAllClasses();
            var matches = classes.Where(c => IsMatch(c, service, subService, level)).ToList();
            if (matches.Count == 0)
            {
                MessageUtil.Show("Nothing was changed. The game has no ItemClass with Service " + service + ", SubService " + subService
                    + " and Level " + level + ".\n\n" + DescribeChoices(classes, service));
                return;
            }

            var newClass = matches.Contains(current) ? current : PickClass(matches, current, GetUsedClasses(info));
            SetClass(info, newClass);
            RefreshPanels(info);
            LogHelper.Information("Changed the ItemClass of {0} from {1} to {2}", info.name, current.name, newClass.name);
        }

        /// <summary>
        /// Shows the class of the asset in the ItemClass, Service, SubService and Level dropdown boxes.
        /// </summary>
        public static void RefreshPanels(PrefabInfo info)
        {
            var itemClass = GetClass(info);
            if (itemClass == null)
            {
                return;
            }

            var view = UIView.GetAView();
            Select(view.FindUIComponent<ItemClassPanel>("ItemClassPanel")?.m_itemClassDropDown, itemClass.name);
            Select(view.FindUIComponent<ServicePanel>("ServicePanel")?.m_serviceDropDown, itemClass.m_service.ToString());
            Select(view.FindUIComponent<SubServicePanel>("SubServicePanel")?.m_subServiceDropDown, itemClass.m_subService.ToString());
            Select(view.FindUIComponent<LevelPanel>("LevelPanel")?.m_levelDropDown, itemClass.m_level.ToString());
        }

        /// <summary>
        /// Several classes can match. First the ones that other assets of the same type use, then the ones on the same layer, then by name.
        /// </summary>
        public static ItemClass PickClass(List<ItemClass> matches, ItemClass current, HashSet<ItemClass> used)
        {
            return matches
                .OrderByDescending(c => used.Contains(c))
                .ThenByDescending(c => c.m_layer == current.m_layer)
                .ThenBy(c => c.name, StringComparer.Ordinal)
                .First();
        }

        public static bool IsMatch(ItemClass itemClass, string service, string subService, string level)
        {
            return itemClass.m_service.ToString() == service
                && itemClass.m_subService.ToString() == subService
                && itemClass.m_level.ToString() == level;
        }

        public static string DescribeChoices(List<ItemClass> classes, string service)
        {
            var lines = classes
                .Where(c => c.m_service.ToString() == service)
                .GroupBy(c => c.m_subService)
                .OrderBy(g => g.Key.ToString(), StringComparer.Ordinal)
                .Select(g => g.Key + ": " + string.Join(", ", [.. g.Select(c => c.m_level).Distinct().OrderBy(l => (int)l).Select(l => l.ToString())]))
                .ToArray();
            return "SubServices and Levels you can use with " + service + ":\n" + string.Join("\n", lines);
        }

        private static List<ItemClass> GetAllClasses()
        {
            var dictionary = (Dictionary<string, ItemClass>)typeof(ItemClassCollection)
                .GetField("m_classDict", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            return [.. dictionary.Values.Where(c => c != null)];
        }

        private static HashSet<ItemClass> GetUsedClasses(PrefabInfo info)
        {
            return info switch
            {
                BuildingInfo => GetUsedClasses<BuildingInfo>(info),
                NetInfo => GetUsedClasses<NetInfo>(info),
                PropInfo => GetUsedClasses<PropInfo>(info),
                TransportInfo => GetUsedClasses<TransportInfo>(info),
                TreeInfo => GetUsedClasses<TreeInfo>(info),
                VehicleInfo => GetUsedClasses<VehicleInfo>(info),
                _ => []
            };
        }

        private static HashSet<ItemClass> GetUsedClasses<T>(PrefabInfo edited) where T : PrefabInfo
        {
            var used = new HashSet<ItemClass>();
            var count = PrefabCollection<T>.LoadedCount();
            for (uint i = 0; i < count; i++)
            {
                var prefab = PrefabCollection<T>.GetLoaded(i);
                if (prefab == null || prefab == edited)
                {
                    continue;
                }
                var itemClass = GetClass(prefab);
                if (itemClass != null)
                {
                    used.Add(itemClass);
                }
            }
            return used;
        }

        private static void SetClass(PrefabInfo info, ItemClass itemClass)
        {
            switch (info)
            {
                case BuildingInfo building: building.m_class = itemClass; break;
                case NetInfo net: net.m_class = itemClass; break;
                case PropInfo prop: prop.m_class = itemClass; break;
                case TransportInfo transport: transport.m_class = itemClass; break;
                case TreeInfo tree: tree.m_class = itemClass; break;
                case VehicleInfo vehicle: vehicle.m_class = itemClass; break;
            }
        }

        private static void Select(UIDropDown dropDown, string value)
        {
            dropDown?.selectedIndex = Array.IndexOf(dropDown.items, value);
        }
    }
}
