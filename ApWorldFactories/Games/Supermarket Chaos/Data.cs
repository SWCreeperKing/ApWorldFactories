using WorldBuilder;

namespace ApWorldFactories.Games.Supermarket_Chaos;

public readonly struct CategoryRowData(DataArray param)
{
    [Mark] public readonly string CategoryType = param;
}

public readonly struct MapRowData(DataArray param)
{
    [Mark] public readonly string Category = param;
    [Mark] public readonly string ItemName = param;
    [Mark] public readonly string ItemId = param;

    public string GetName(int map) => $"Complete: {ItemName} (Map {map}k)";
}