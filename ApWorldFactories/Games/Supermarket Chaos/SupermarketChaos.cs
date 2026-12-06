using CreepyUtil.Archipelago.WorldFactory;
using WorldBuilder;

namespace ApWorldFactories.Games.Supermarket_Chaos;

public class SupermarketChaos : BuildData
{
    public override string SteamDirectory => PathConstants.DDrive;
    public override string ModFolderName => "SW_CreeperKing.Marketpelago";
    public override string GameName => "Supermarket Chaos";
    public override string GameFolder => "ChaosMarket";
    public override string ApWorldName => "supermarket_chaos";
    public override string WorldVersion => "0.1.0";
    public override string GoogleSheetId => "1emEuMIldN3YjfhngqPMaHQUBk23MWNInvZ2TXdQDB50";
    public override LocalFillSettings LocalFillSettings => new(45, 10);

    public CategoryRowData[] Category = [];
    public string[] Map4KCats = [];
    public string[] Map2KCats = [];
    public string[] Map9KCats = [];
    public MapRowData[] Map4K = [];
    public MapRowData[] Map2K = [];
    public MapRowData[] Map9K = [];

    public override void RunShenanigans()
    {
        GetSpreadsheet().ReadTable(out Category).SkipColumn()
                        .ReadTable(out Map4K).SkipColumn()
                        .ReadTable(out Map2K).SkipColumn()
                        .ReadTable(out Map9K).SkipColumn();

        Map4KCats =
        [
            .. Category.Where(c => Map4K.Any(m => m.Category == c.CategoryType))
                       .Select(c => $"Unlock {c.CategoryType} Items (Map 4k)")
        ];
        Map2KCats =
        [
            .. Category.Where(c => Map2K.Any(m => m.Category == c.CategoryType))
                       .Select(c => $"Unlock {c.CategoryType} Items (Map 2k)")
        ];
        Map9KCats =
        [
            .. Category.Where(c => Map9K.Any(m => m.Category == c.CategoryType))
                       .Select(c => $"Unlock {c.CategoryType} Items (Map 9k)")
        ];

        WriteData(
            "itemmap",
            [
                .. Map2K.Select(m => $"{m.GetName(2)}|{m.ItemId}"), .. Map4K.Select(m => $"{m.GetName(4)}|{m.ItemId}"),
                .. Map9K.Select(m => $"{m.GetName(9)}|{m.ItemId}"),
            ]
        );

        Dictionary<string, string[]> categoryData = [];
        FillData(Map4K, "Supermarket", 4);
        FillData(Map2K, "Supermarket_v2", 2);
        FillData(Map9K, "Supermarket_v3", 9);
        WriteData("containerData", categoryData.Select(kv => $"{kv.Key}|{string.Join(',', kv.Value)}"));

        return;

        void FillData(MapRowData[] map, string mapName, int mapCount)
        {
            var groups = map.GroupBy(m => m.Category);
            foreach (var g in groups)
            {
                categoryData[$"Unlock {g.Key} Items (Map {mapCount}k)"] = [.. g.Select(m => $"{m.ItemId}-{mapName}")];
            }
        }
    }

    public override void Options(OptionsFactory options_fact)
    {
        options_fact
           .AddOption("Map 4k", "Enable the 4k item map", new DefaultOnToggle())
           .AddOption("Map 2k", "Enable the 2k item map", new Toggle())
           .AddOption("Map 9k", "Enable the 9k item map", new Toggle())
           .AddCheckOptions(method =>
                method
                   .AddCode(
                        new IfFactory("(not options.map_2k) and (not options.map_4k) and (not options.map_9k)")
                           .AddCode("raise_yaml_error(world.player, \"You must have at least 1 map enabled\")")
                    ).AddCode(new Variable("item_list", "[]"))
                   .AddCode(
                        new IfFactory("options.map_2k")
                           .AddCode($"item_list = [*item_list, {string.Join(',', Map2KCats.Select(s => $"\"{s}\""))}]")
                    )
                   .AddCode(
                        new IfFactory("options.map_4k")
                           .AddCode($"item_list = [*item_list, {string.Join(',', Map4KCats.Select(s => $"\"{s}\""))}]")
                    )
                   .AddCode(
                        new IfFactory("options.map_9k")
                           .AddCode($"item_list = [*item_list, {string.Join(',', Map9KCats.Select(s => $"\"{s}\""))}]")
                    ).AddCode($"world.starting_item = {method.Random.Choice("item_list")}")
            );
    }

    public override void Locations(LocationFactory location_fact)
    {
        AddLocationsSplitLocalfill(Map4K, 4);
        AddLocationsSplitLocalfill(Map2K, 2);
        AddLocationsSplitLocalfill(Map9K, 9);
        return;

        void AddLocationsSplitLocalfill(MapRowData[] mapdata, int mapNumber)
        {
            var itemGroups = mapdata.GroupBy(m => m.Category);
            var nonLocalfill = itemGroups.Select(g => g.Take(2));
            var localfill = itemGroups.Select(g => g.Skip(2));
            location_fact
               .AddLocations(
                    $"map_{mapNumber}k",
                    nonLocalfill.SelectMany(g => g.ToArray())
                                .Select(m => (string[])[m.GetName(mapNumber), $"Map {mapNumber}k"])
                ).AddLocations(
                    $"map_{mapNumber}k_localfill",
                    localfill.SelectMany(g => g.ToArray())
                             .Select(m => (string[])[m.GetName(mapNumber), $"Map {mapNumber}k"])
                );
        }
    }

    public override void Items(ItemFactory item_fact)
    {
        item_fact
           .AddItemListVariable("map_4k_items", ItemFactory.ItemClassification.Progression, list: Map4KCats)
           .AddItemListVariable("map_2k_items", ItemFactory.ItemClassification.Progression, list: Map2KCats)
           .AddItemListVariable("map_9k_items", ItemFactory.ItemClassification.Progression, list: Map9KCats)
           .AddItem("CVS Receipts", ItemFactory.ItemClassification.Filler)
           .AddCreateItems(method =>
                method
                   .AddCode(
                        new IfFactory("options.map_4k").AddCode(
                            method.Raw_CreateItemsFromList(
                                "map_4k_items", exclusionCondition: "item == world.starting_item"
                            )
                        )
                    )
                   .AddCode(
                        new IfFactory("options.map_2k").AddCode(
                            method.Raw_CreateItemsFromList(
                                "map_2k_items", exclusionCondition: "item == world.starting_item"
                            )
                        )
                    )
                   .AddCode(
                        new IfFactory("options.map_9k").AddCode(
                            method.Raw_CreateItemsFromList(
                                "map_9k_items", exclusionCondition: "item == world.starting_item"
                            )
                        )
                    )
                   .BalanceLocalFill()
                   .FillRemainingWithItem("CVS Receipts")
            );
    }

    public override void Rules(RuleFactory rule_fact)
    {
        rule_fact
           .AddLogicRules(Map4K.ToDictionary(m => m.GetName(4), m => $"has[\"Unlock {m.Category} Items (Map 4k)\"]"))
           .AddLogicRules(Map2K.ToDictionary(m => m.GetName(2), m => $"has[\"Unlock {m.Category} Items (Map 2k)\"]"))
           .AddLogicRules(Map9K.ToDictionary(m => m.GetName(9), m => $"has[\"Unlock {m.Category} Items (Map 9k)\"]"));
    }

    public override void Regions(RegionFactory region_fact)
    {
        region_fact
           .AddRegion("Map 2k", "options.map_2k")
           .AddRegion("Map 4k", "options.map_4k")
           .AddRegion("Map 9k", "options.map_9k")
           .AddConnection("Menu", "Map 2k")
           .AddConnection("Menu", "Map 4k")
           .AddConnection("Menu", "Map 9k")
           .AddLocationsFromList("map_2k", isLocalFillable: false)
           .AddLocationsFromList("map_4k", isLocalFillable: false)
           .AddLocationsFromList("map_9k", isLocalFillable: false)
           .AddLocationsFromList("map_2k_localfill")
           .AddLocationsFromList("map_4k_localfill")
           .AddLocationsFromList("map_9k_localfill")
            ;
    }

    public override void Init(WorldInitFactory init_fact)
    {
        init_fact
           .UseInitFunction(method => method.AddCode(new Variable("self.starting_item", "\"\"")))
           .AddUseUniversalTrackerPassthrough(
                method => method
                   .CreateUtPassthrough("\"starting_item\"", "self.starting_item"), yamlNeeded: false
            )
           .UseGenerateEarly(method => method.CreatePushPrecollected("self.starting_item", stringify: false))
           .UseSetRules(method =>
                method.AddCode(new Variable("goal_list", "[]"))
                      .AddCode(
                           new IfFactory("options.map_2k")
                              .AddCode(
                                   $"goal_list = [*goal_list, {string.Join(',', Map2KCats.Select(s => $"\"{s}\""))}]"
                               )
                       )
                      .AddCode(
                           new IfFactory("options.map_4k")
                              .AddCode(
                                   $"goal_list = [*goal_list, {string.Join(',', Map4KCats.Select(s => $"\"{s}\""))}]"
                               )
                       )
                      .AddCode(
                           new IfFactory("options.map_9k")
                              .AddCode(
                                   $"goal_list = [*goal_list, {string.Join(',', Map9KCats.Select(s => $"\"{s}\""))}]"
                               )
                       ).CreateGoalCompiledCondition("all[goal_list]")
            )
           .UsePreFill(method => method.CreateLocalFill())
           .UseFillSlotData(
                new Dictionary<string, string>
                {
                    ["uuid"] = "str(shuffled)", ["starting_item"] = "str(self.starting_item)",
                },
                method => method.CreateUniqueId()
            )
           .UseGetFillerItemName("CVS Receipts")
           .InjectCodeIntoWorld(world => world.AddVariable(new Variable("gen_puml", "False")))
           .UseGenerateOutput(method => method.PumlGenCode());
    }

    public override GraphBuilder? GenerateGraphViz(WorldFactory worldFactory, GraphBuilder builder) => builder;
}