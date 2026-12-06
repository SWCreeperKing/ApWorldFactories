using CreepyUtil.Archipelago.WorldFactory;
using WorldBuilder;
using static ApWorldFactories.PathConstants;

namespace ApWorldFactories.Games.Wand___Order;

public class WandNOrder : BuildData
{
    public override string SteamDirectory => DDrive;
    public override string ModFolderName => "SW_CreeperKing.WandNPelago";
    public override string GameName => "Wand And Order";
    public override string GameFolder => "WandAndOrder";
    public override string ApWorldName => "wand_n_order";
    public override string WorldVersion => "0.1.1";
    public override string GoogleSheetId => "1Zq0zBwnzfX6-tXp-KYfGH2fOWjWkgCT7qPn-rYSTFL0";

    public override Dictionary<string, string> SheetGids
        => new() { ["2"] = "372909059", ["3"] = "542117436", ["submap"] = "548219085" };

    public override LocalFillSettings LocalFillSettings => new(35, 10, 100);

    public ContainersRowData[] AllContainers = [];
    public ContainersRowData[] Zone1Containers = [];
    public ContainersRowData[] Zone2Containers = [];
    public ContainersRowData[] Zone3Containers = [];
    public ItemsRowData[] Zone1ItemsData = [];
    public ItemsRowData[] Zone2ItemsData = [];
    public ItemsRowData[] Zone3ItemsData = [];
    public ItemsRowData[] AllItemsData = [];
    public CheckRowData[] Zone1 = [];
    public CheckRowData[] Zone2 = [];
    public CheckRowData[] Zone3 = [];
    public CheckRowData[] ZoneMegaMap = [];
    public SubmapRowData[] Submap = [];
    public int[] Indexes = [0, 1, 2];

    public override void RunShenanigans()
    {
        GetSpreadsheet("submap").ReadTable(out Submap);
        Populate("main", ref Zone1, ref Zone1ItemsData, ref Zone1Containers);
        Populate("2", ref Zone2, ref Zone2ItemsData, ref Zone2Containers);
        Populate("3", ref Zone3, ref Zone3ItemsData, ref Zone3Containers);
        CheckRowData[][] allZones = [Zone1, Zone2, Zone3];
        WriteData("containerData", AllContainers.Select(c => $"{c.Section}|{string.Join(',', c.Items)}"));
        WriteData(
            "normalMapIds", ((CheckRowData[])[.. Zone1, .. Zone2, .. Zone3]).Select(c => $"{c.Name}|{c.NormalId}")
        );
        WriteData(
            "normalMapIds",
            Indexes.SelectMany(i =>
                allZones[i]
                   .Select(c => $"{c.Name}|ZONE_0{i + 1}{c.NormalId}")
            )
        );
        WriteData("megaMapIds", ZoneMegaMap.Select(c => $"{c.Name}|ZONE_X_MEGAMAP{c.MegaMapId}"));
        WriteData("submap", Submap.Select(m => $"{m.RealId}|{m.MegaId}"));
        return;

        void Populate(string sheet, ref CheckRowData[] arr, ref ItemsRowData[] itemArr, ref ContainersRowData[] contArr)
        {
            GetSpreadsheet(sheet).ReadTable(out contArr).SkipColumn()
                                 .ReadTable(out itemArr).SkipColumn()
                                 .ReadTable(out CheckRowData[] checks);

            AllContainers = [.. AllContainers, .. contArr];
            AllItemsData = [.. AllItemsData, .. itemArr];
            arr = [.. checks.Where(c => c.NormalId.ToLowerInvariant() is not "null")];
            ZoneMegaMap = [.. ZoneMegaMap, .. checks.Where(c => c.MegaMapId.ToLowerInvariant() is not "null")];
        }
    }

    public override void Options(OptionsFactory options_fact)
    {
        options_fact.AddOption("Map", "Which map to do", new Choice(0, "Normal", "Mega"))
                    .AddCheckOptions(m =>
                         m.AddCode(
                             $"world.starting_item = {m.Random.Choice([.. Zone1Containers.Select(z => z.Section)])}"
                         )
                     )
            ;
    }

    public override void Locations(LocationFactory location_fact)
    {
        CheckRowData[][] allZones = [Zone1, Zone2, Zone3];
        ItemsRowData[][] allItems = [Zone1ItemsData, Zone2ItemsData, Zone3ItemsData];
        var zoneMegaMapRandom = ZoneMegaMap.ToArray();
        var zoneMapRandom = allZones[0].ToArray();
        Random.Shared.Shuffle(zoneMegaMapRandom);
        Random.Shared.Shuffle(zoneMapRandom);
        location_fact
           .AddLocations(
                "normal_map_startings",
                Indexes.SelectMany(i =>
                    allItems[i].Take(2)
                               .Select(d => (string[])[$"Complete: {d.Name}", $"Zone {i + 1}"])
                ).Concat(zoneMapRandom.Take(5).Select(c => (string[])[c.Name, "Zone 1"]))
            ).AddLocations(
                "mega_map_startings",
                zoneMegaMapRandom.Take(5).Select(c => (string[])[c.Name, "Zone Mega"])
                                 .Concat(
                                      AllItemsData.Take(2).Select(d => (string[])[$"Complete: {d.Name}", "Zone Mega"])
                                  )
            )
           .AddLocations(
                "normal_map",
                Indexes.Skip(1).SelectMany(i =>
                    allZones[i]
                       .Select(c => (string[])[c.Name, $"Zone {i + 1}"])
                ).Concat(
                    Indexes.SelectMany(i => allItems[i].Skip(2)
                                                       .Select(d => (string[])[$"Complete: {d.Name}", $"Zone {i + 1}"])
                    )
                ).Concat(zoneMapRandom.Skip(5).Select(c => (string[])[c.Name, "Zone 1"]))
            ).AddLocations(
                "mega_map",
                zoneMegaMapRandom.Skip(5).Select(c => (string[])[c.Name, "Zone Mega"]).Concat(
                    AllItemsData.Skip(2).Select(d => (string[])[$"Complete: {d.Name}", "Zone Mega"])
                )
            );
    }

    public override void Items(ItemFactory item_fact)
    {
        item_fact.AddItemListVariable(
                      "containers", ItemFactory.ItemClassification.Progression,
                      list: [.. AllContainers.Select(c => c.Section)]
                  ).AddItem("Dust Bnuy", ItemFactory.ItemClassification.Filler)
                 .AddCreateItems(method =>
                      method
                         .CreateItemsFromList("containers", exclusionCondition: "item == world.starting_item")
                         .BalanceLocalFill()
                         .FillRemainingWithItem("Dust Bnuy")
                  );
    }

    public override void Rules(RuleFactory rule_fact)
    {
        rule_fact.AddLogicRules(
            AllContainers.SelectMany(c => c.Items.Select(i => (string[])[i, c.Section])).ToDictionary(
                arr => $"Complete: {arr[0]}", arr => $"has[\"{arr[1]}\"]"
            )
        );
    }

    public override void Regions(RegionFactory region_fact)
    {
        region_fact
           .AddRegions("options.map == 0", "Zone 1", "Zone 2", "Zone 3")
           .AddRegion("Zone Mega", "options.map == 1")
           .AddConnection("Menu", "Zone 1")
           .AddConnectionCompiledRule(
                "Zone 1", "Zone 2", string.Join(" and ", Zone1Containers.Select(c => $"has[\"{c.Section}\"]"))
            )
           .AddConnectionCompiledRule(
                "Zone 2", "Zone 3", string.Join(" and ", Zone2Containers.Select(c => $"has[\"{c.Section}\"]"))
            )
           .AddConnection("Menu", "Zone Mega")
           .AddLocationsFromList("normal_map_startings", isLocalFillable: false)
           .AddLocationsFromList("mega_map_startings", isLocalFillable: false)
           .AddLocationsFromList("normal_map")
           .AddLocationsFromList("mega_map");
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
           .UseSetRules(method => method.CreateGoalCompiledCondition(
                    string.Join(" and ", AllContainers.Select(c => $"has[\"{c.Section}\"]"))
                )
            )
           .UsePreFill(method => method.CreateLocalFill())
           .UseFillSlotData(
                new Dictionary<string, string>
                {
                    ["uuid"] = "str(shuffled)", ["starting_item"] = "str(self.starting_item)",
                },
                method => method.CreateUniqueId()
            )
           .UseGetFillerItemName("Dust Bnuy")
           .InjectCodeIntoWorld(world => world.AddVariable(new Variable("gen_puml", "False")))
           .UseGenerateOutput(method => method.PumlGenCode());
    }

    public override GraphBuilder? GenerateGraphViz(WorldFactory worldFactory, GraphBuilder builder) => builder;
}