using Godot;
using System.Globalization;

internal static class GearMultiplier
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");

    public static void Show(Label label, string? equippedSignature, GearStat stat)
    {
        var item = InventoryState.EquippedFor(equippedSignature, stat);
        label.Text = item is null ? "—" : "×" + (1m + item.Percent / 100m).ToString("0.00", Portuguese);
        label.TooltipText = item is null ? "" : $"{item.Name}   •   {item.Bonus}";
        label.MouseFilter = item is null ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop;
        label.AddThemeColorOverride("font_color", new Color(item is null ? "7087a5" : "67e6c9"));
    }
}
