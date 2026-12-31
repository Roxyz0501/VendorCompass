using Roxyz0501.Dalamud.CommonUi;

namespace VendorCompass;

internal static class CommandReference
{
    public const string Open = "/vendorcompass";

    public static readonly StandardPluginCommands Tab = new(
        new PluginCommand(Open, new InfoText(
            "Open the Vendor Compass window.",
            "Vendor Compass のウィンドウを開きます。",
            "Öffnet das Fenster von Vendor Compass.",
            "Ouvre la fenêtre de Vendor Compass.",
            "Vendor Compass 창을 엽니다.",
            "打开 Vendor Compass 窗口。",
            "開啟 Vendor Compass 視窗。")));
}
