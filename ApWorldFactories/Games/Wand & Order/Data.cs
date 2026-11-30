using WorldBuilder;

namespace ApWorldFactories.Games.Wand___Order;

public readonly struct ContainersRowData(DataArray param)
{
    [Mark] public readonly string Section = param;
    [Mark] public readonly string[] Items = param;
}

public readonly struct ItemsRowData(DataArray param)
{
    [Mark] public readonly string Name = param;
}

public readonly struct CheckRowData(DataArray param)
{
    [Mark] public readonly string Name = param;
    [Mark] public readonly string NormalId = param;
    [Mark] public readonly string MegaMapId = param;
}

public readonly struct SubmapRowData(DataArray param)
{
    [Mark] public readonly string RealId = param;
    [Mark] public readonly string MegaId = param;
}