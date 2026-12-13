using WorldBuilder;

namespace ApWorldFactories.Games.Pilo;

public readonly struct RegionsRowData(DataArray param)
{
    [Mark] public readonly string FromRegion = param.GetOrDefault(s => s is "" ? "Menu" : s);
    [Mark] public readonly string ToRegion = param;
    [Mark] public readonly string Id = param;
    [Mark] public readonly string[] ItemsNeeded = param;
    [Mark] public readonly bool IsRegionUnlock = param;
    [Mark] public readonly bool AnyRegionNeeded = param;

    public string GenRule() => PiloLogicHelper.GenRule(
        ItemsNeeded, AnyRegionNeeded, IsRegionUnlock ? $"Island Unlock: {ToRegion}" : ""
    );
}

public readonly struct ItemsRowData(DataArray param)
{
    [Mark] public readonly string ItemName = param;
    [Mark] public readonly string Id = param;
}

public readonly struct EssenceRowData(DataArray param)
{
    [Mark] public readonly string Name = param;
    [Mark] public readonly string Id = param;

    public string LocationName => $"Scan {Name} Essence";
}

public readonly struct LocationRowData(DataArray param)
{
    [Mark] public readonly string NameOverride = param;
    [Mark] public readonly string Name = param;
    [Mark] public readonly string Region = param;
    [Mark] public readonly string Essence = param;
    [Mark] public readonly string[] ItemsNeeded = param;
    [Mark] public readonly bool AnyRegionNeeded = param;
    [Mark] public readonly bool IsNorbertItem = param;

    public string LocationName => $"Scan {(NameOverride is "" ? Name : NameOverride)} ({Region})";
    public string EssenceName => $"Scan {Name} {Essence} ({Region})";
    public string GenRule() => PiloLogicHelper.GenRule(ItemsNeeded, AnyRegionNeeded);
    public string GenEssenceRule() => PiloLogicHelper.GenRule([.. ItemsNeeded, "Essence Pump"], AnyRegionNeeded);
}

public readonly struct FlowerQuestRowData(DataArray param)
{
    [Mark] public readonly string FlowerName = param;
}

public static class PiloLogicHelper
{
    public static string GenRule(string[] items, bool needAnyRegion, string unlock = "")
    {
        List<string> rules = [.. items.Select(i => $"has[\"{i}\"]")];
        if (needAnyRegion) rules.Add("anyR");
        if (unlock is not "") rules.Add($"has[\"{unlock}\"]");
        return string.Join(" and ", rules);
    }
}