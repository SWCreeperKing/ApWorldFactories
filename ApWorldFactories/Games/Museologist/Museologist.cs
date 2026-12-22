using CreepyUtil.Archipelago.WorldFactory;
using WorldBuilder;

namespace ApWorldFactories.Games.Museologist;

public class Museologist : BuildData
{
    public override string SteamDirectory => PathConstants.DDrive;
    public override string ModFolderName => "SW_CreeperKing.Musepelago";
    public override string GameName => "Museologist Tidy Up the Museum";
    public override string GameFolder => "Museologist Tidy Up the Museum!";
    public override string ApWorldName => "museologist";
    public override string WorldVersion => "0.1.0";
    public override LocalFillSettings LocalFillSettings => new(65, 10);

    public Dictionary<string, string> MuseumObjectTypes = new()
    {
        ["Historical Museum"] = "HDRP_Historical_Museum_Trial_Scene.objects",
        ["Chinese Museum"] = "Showcase_HDRP_Static_Objects.objects",
    };

    public ObjectData[] MuseumObjects = [];
    public Dictionary<string, ObjectData[]> MuseumObjectDictionary = [];
    public Dictionary<string, string[]> CategoryUnlocks = [];
    public Dictionary<string, string[]> ChildRegions = [];

    public override void RunShenanigans()
    {
        // Aphrodite 4 -> 34? or remove?
        MuseumObjects =
        [
            .. MuseumObjectTypes.SelectMany(kv => ReadData(kv.Value)
               .Select(s => new ObjectData((string[])[kv.Key, .. s.Split("||")]))
            ).DistinctBy(o => o.LocationName),
        ];

        MuseumObjectDictionary = MuseumObjects.GroupBy(o => o.Section)
                                              .ToDictionary(g => g.Key, g => g.ToArray());

        CategoryUnlocks = MuseumObjectDictionary.ToDictionary(
            kv => kv.Key, kv => (string[])[.. kv.Value.Select(o => o.UnlockName).Distinct()]
        );

        ChildRegions = MuseumObjectDictionary.ToDictionary(
            kv => kv.Key, kv => (string[])[.. kv.Value.Select(o => o.RegionName).Distinct()]
        );

        WriteData("Locations", MuseumObjects.Select(o => $"{o.LocationName}|{o.UnlockName}"));
        WriteData("Scenes", MuseumObjectTypes.Select(kv => $"{kv.Value}|{kv.Key}".Replace(".objects", "")));
    }

    public override void Options(OptionsFactory options_fact)
    {
        options_fact
           .ForEachOf(
                MuseumObjectTypes.Keys,
                type => options_fact.AddOption(
                    $"Enable {type}", $"Enable {type} Checks",
                    type is "Historical Museum" ? new DefaultOnToggle() : new Toggle()
                )
            )
           .AddCheckOptions(method =>
                method
                   .AddCode(new Variable("starting_items", "[]"))
                   .ForEachOf(
                        CategoryUnlocks,
                        kv => method.AddCode(
                            new IfFactory($"options.enable_{kv.Key.LowerReplace()}")
                               .AddCode(
                                    $"starting_items = [*starting_items, {string.Join(",", kv.Value.Select(s => $"\"{s}\""))}]"
                                )
                        )
                    )
                   .AddCode(
                        new IfFactory("len(starting_items) == 0")
                           .AddCode(
                                method.Raw_RaiseYamlError(
                                    $"You must have at least one of [{string.Join(", ", MuseumObjectTypes.Keys.Select(k => $"enable_{k.LowerReplace()}"))}] enabled"
                                )
                            )
                    )
                   .AddCode(new Variable("world.starting_item", method.Random.Choice("starting_items")))
            );
    }

    public override void Locations(LocationFactory location_fact)
    {
        location_fact.AddLocations("muse_objects", MuseumObjects.Select(o => (string[])[o.LocationName, o.RegionName]));
    }

    public override void Items(ItemFactory item_fact)
    {
        var unlocks = MuseumObjects.GroupBy(o => o.Section).ToDictionary(
            g => g.Key.LowerReplace(), g => g.Select(o => o.UnlockName).Distinct().ToArray()
        );
        item_fact
           .ForEachOf(
                unlocks,
                kv => item_fact.AddItemListVariable(
                    $"enable_{kv.Key}", ItemFactory.ItemClassification.Progression, list: kv.Value
                )
            )
           .AddItem("Cobweb of Dust Bunnies", ItemFactory.ItemClassification.Filler)
           .AddCreateItems(method =>
                method
                   .ForEachOf(
                        unlocks, kv => method
                           .AddCode(
                                new IfFactory($"options.enable_{kv.Key}").AddCode(
                                    method.Raw_CreateItemsFromList($"enable_{kv.Key}")
                                )
                            )
                    )
                   .FillRemainingWithItem("Cobweb of Dust Bunnies")
            );
    }

    public override void Rules(RuleFactory rule_fact) { }

    public override void Regions(RegionFactory region_fact)
    {
        region_fact
           .ForEachOf(
                ChildRegions, kv =>
                    region_fact.AddRegions($"options.enable_{kv.Key.LowerReplace()}", [kv.Key, .. kv.Value])
                               .AddConnection("Menu", kv.Key)
                               .ForEachOf(
                                    kv.Value,
                                    s => region_fact.AddConnectionCompiledRule(kv.Key, s, $"has[\"Unlock: {s}\"]")
                                )
            )
           .AddLocationsFromList("muse_objects", localFillCondition: "location[0].split(' ')[-1] not in ['1', '2']");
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
                      .ForEachOf(
                           CategoryUnlocks,
                           kv => method.AddCode(
                               new IfFactory($"options.enable_{kv.Key.LowerReplace()}")
                                  .AddCode(
                                       $"goal_list = [*goal_list, {string.Join(",", kv.Value.Select(s => $"\"{s}\""))}]"
                                   )
                           )
                       ).CreateGoalCompiledCondition("all[goal_list]")
            )
           .UsePreFill(method => method.CreateLocalFill(false))
           .UseFillSlotData(
                new Dictionary<string, string>
                {
                    ["uuid"] = "str(shuffled)", ["starting_item"] = "str(self.starting_item)",
                },
                method => method.CreateUniqueId()
            )
           .UseGetFillerItemName("Cobweb of Dust Bunnies")
           .InjectCodeIntoWorld(world => world.AddVariable(new Variable("gen_puml", "False")))
           .UseGenerateOutput(method => method.PumlGenCode());
    }

    public override GraphBuilder? GenerateGraphViz(WorldFactory worldFactory, GraphBuilder builder) => builder;
}

public readonly struct ObjectData(DataArray param)
{
    public readonly string Section = param;
    public readonly string Name = param;
    public readonly string Type = param;
    public readonly string Area = param;
    public string RegionName => $"{Section} {Area} {Type}";
    public string UnlockName => $"Unlock: {Section} {Area} {Type}";
    public string LocationName => $"{Section}: ({Area} {Type}) {Name}";
}