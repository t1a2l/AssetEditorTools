using ColossalFramework.UI;

namespace AssetEditorTools.Utils
{
    public static class MessageUtil
    {
        public static void Show(string message)
        {
            UIView.library.ShowModal<ExceptionPanel>("ExceptionPanel").SetMessage("Asset Editor Tools", message, false);
        }
    }
}
