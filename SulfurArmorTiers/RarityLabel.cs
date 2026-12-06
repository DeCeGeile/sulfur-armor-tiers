using System.Runtime.CompilerServices;
using TMPro;

namespace SulfurArmorTiers;

internal static class RarityLabel
{
    private static readonly string[] Names = { "Standard", "Blessed", "Hallowed", "Sacred", "Holy" };
    private static readonly string[] Colors = { "", "BDEBB3", "A9DCFF", "D9BEFF", "FFB5C8" };
    private const string Background = "121C26";
    private static readonly ConditionalWeakTable<TMP_Text, OriginalSorting> OriginalSortOrders = new();

    private sealed class OriginalSorting
    {
        internal OriginalSorting(VertexSortingOrder order) => Order = order;
        internal VertexSortingOrder Order { get; }
    }

    internal static string Format(int tier) =>
        $"<nobr><mark=#{Background} padding=\"12,12,0,0\"><b><color=#{Colors[tier]}>({Names[tier]})</color></b></mark></nobr>";

    internal static void Apply(TMP_Text text, int tier)
    {
        if (text == null)
            return;

        if (tier == 0)
        {
            if (OriginalSortOrders.TryGetValue(text, out var sorting))
            {
                text.geometrySortingOrder = sorting.Order;
                OriginalSortOrders.Remove(text);
            }

            return;
        }

        OriginalSortOrders.GetValue(text, label => new OriginalSorting(label.geometrySortingOrder));
        // TMP appends highlight geometry after the glyphs. Draw the backdrop first.
        text.geometrySortingOrder = VertexSortingOrder.Reverse;
        text.text += " " + Format(tier);
    }
}
