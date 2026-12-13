using CreepyUtil.Archipelago.WorldFactory;
using WorldBuilder;
using static ApWorldFactories.PathConstants;
using static CreepyUtil.Archipelago.WorldFactory.ItemFactory;

namespace ApWorldFactories.Games.Pilo;

public class Pilo : BuildData
{
    public override string SteamDirectory => DDrive;
    public override string ModFolderName => "SW_CreeperKing.Pilopelago";
    public override string GameName => "Pilo and the Holobook";
    public override string GameFolder => "Pilo";
    public override string ApWorldName => "pilo_and_the_holobook";
    public override string WorldVersion => "0.1.0";
    public override string GoogleSheetId => "1Pbg7h_-YMApn24icjE314DYBGhHYimCqKNDJoKLhgk0";
    public override LocalFillSettings LocalFillSettings => new(75, max:90);

    public RegionsRowData[] RegionsRowData = [];
    public ItemsRowData[] ItemsRowData = [];
    public EssenceRowData[] EssenceRowData = [];
    public LocationRowData[] LocationRowData = [];
    public FlowerQuestRowData[] FlowerQuestRowData = [];
    public string[] RegionUnlocks = [];

    public override void RunShenanigans()
    {
        GetSpreadsheet()
           .ReadTable(out RegionsRowData).SkipColumn()
           .ReadTable(out ItemsRowData).SkipColumn()
           .ReadTable(out EssenceRowData).SkipColumn()
           .ReadTable(out LocationRowData).SkipColumn()
           .ReadTable(out FlowerQuestRowData);

        RegionUnlocks = [.. RegionsRowData.Where(r => r.IsRegionUnlock).Select(r => $"Island Unlock: {r.ToRegion}")];
        
        WriteData("locationMap", LocationRowData.Select(l => $"{l.LocationName}|{l.Name}"));
        WriteData("memoryScanBlock", LocationRowData.Where(l => l.ItemsNeeded.Contains("Memory Scanner")).Select(l => l.LocationName));
        WriteData("essenceMap", EssenceRowData.Select(e => $"{e.LocationName}|{e.Id}"));
    }

    public override void Locations(LocationFactory location_fact)
    {
        location_fact
           .AddLocations("scan_essences", EssenceRowData.Select(e => (string[])[e.LocationName, "Menu"]))
           .AddLocations("scan_locations", LocationRowData.Skip(7).Select(l => (string[])[l.LocationName, l.Region]))
           .AddLocations(
                "scan_locations_localfill", LocationRowData.Take(7).Select(l => (string[])[l.LocationName, l.Region])
            );
    }

    public override void Items(ItemFactory item_fact)
    {
        ItemsRowData[] nonEventItems = [.. ItemsRowData.Where(i => i.Id is not "")];
        item_fact
           .AddItemListVariable("region_unlocks", ItemClassification.Progression, list: RegionUnlocks)
           .AddItemListVariable(
                "progression_items", ItemClassification.Progression,
                list: [.. nonEventItems.Select(i => i.ItemName)]
            ).AddItem("Sticker", ItemClassification.Filler)
           .AddCreateItems(method =>
                method
                   .CreateItemsFromList("region_unlocks")
                   .CreateItemsFromList("progression_items")
                   .BalanceLocalFill()
                   .FillRemainingWithItem("Sticker")
            );
    }

    public override void Rules(RuleFactory rule_fact)
    {
        rule_fact
           .AddCompoundLogicFunction(
                "fetch", "has_norberts_items",
                $"hasN[\"Norbert Item\", {LocationRowData.Count(i => i.IsNorbertItem)}]"
            )
           .AddCompoundLogicFunction("flower", "has_lai_flowers", "hasN[\"Flower Scan\", 23]")
           .AddCompoundLogicFunction(
                "anyR", "has_any_region", $"any[[{string.Join(", ", RegionUnlocks.Select(r => $"\"{r}\""))}]]"
            )
           .AddLogicRules(LocationRowData.ToDictionary(l => l.LocationName, l => l.GenRule()))
           .AddLogicRules(LocationRowData.ToDictionary(l => l.EssenceName, l => l.GenEssenceRule()))
           .AddLogicRules(EssenceRowData.ToDictionary(e => e.LocationName, e => $"has[\"{e.Name} Essence\"]"))
           .AddLogicRule("Get Norbert's Items", "fetch")
           .AddLogicRule("Finish Flower Quest", "flower");
    }

    public override void Regions(RegionFactory region_fact)
    {
        region_fact
           .AddRegions(regions: [.. RegionsRowData.Select(r => r.ToRegion)])
           .ForEachOf(RegionsRowData, r => region_fact.AddConnectionCompiledRule(r.FromRegion, r.ToRegion, r.GenRule()))
           .AddLocationsFromList("scan_essences")
           .AddLocationsFromList("scan_locations")
           .AddLocationsFromList("scan_locations_localfill")
           .AddEventLocations(
                locations:
                [
                    .. FlowerQuestRowData.Select(f =>
                        {
                            var flowerLoc = LocationRowData.First(l => l.Name == f.FlowerName);

                            return new EventLocationData(
                                flowerLoc.Region, $"Scan Flower: [{f.FlowerName}]", "Flower Scan",
                                flowerLoc.LocationName
                            );
                        }
                    ),
                    .. LocationRowData.Where(l => l.IsNorbertItem).Select(l => new EventLocationData(
                            l.Region, $"Get Item: [{l.Name}]", "Norbert Item", l.LocationName
                        )
                    ),
                    .. LocationRowData.Select(l => new EventLocationData(
                            l.Region, l.EssenceName, $"{l.Essence} Essence", l.EssenceName
                        )
                    ),
                    new EventLocationData("Menu", "Get Norbert's Items", "Norbert's Items", "Get Norbert's Items"),
                    new EventLocationData("Menu", "Finish Flower Quest", "Flower Quest", "Finish Flower Quest"),
                    new EventLocationData("Credits", "Reach Credits", "Credits")
                ]
            );
    }

    public override void Init(WorldInitFactory init_fact)
    {
        init_fact
           .AddUseUniversalTrackerPassthrough(yamlNeeded: false)
           .UseSetRules(method => method.CreateGoalCompiledCondition("has[\"Credits\"]"))
           .UsePreFill(method => method.CreateLocalFill())
           .UseFillSlotData(
                new Dictionary<string, string> { ["uuid"] = "str(shuffled)" },
                method => method.CreateUniqueId()
            )
           .UseGetFillerItemName("Sticker")
           .InjectCodeIntoWorld(world => world.AddVariable(new Variable("gen_puml", "False")))
           .UseGenerateOutput(method => method.PumlGenCode());
    }

    public override GraphBuilder? GenerateGraphViz(WorldFactory worldFactory, GraphBuilder builder) => builder;
}