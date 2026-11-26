using CreepyUtil.Archipelago.WorldFactory;
using WorldBuilder;
using static CreepyUtil.Archipelago.WorldFactory.ItemFactory;

namespace ApWorldFactories.Games.Shelve_the_Potions;

public class ShelveThePotions : BuildData
{
    public override string SteamDirectory => PathConstants.DDrive;
    public override string ModFolderName => "SW_CreeperKing.Potionpelago";
    public override string GameName => "Shelve the Potions";
    public override string GameFolder => "Shelve the Potions!";
    public override string ApWorldName => "shelve_the_potions";
    public override string WorldVersion => "0.1.0";
    public string[] PuzzleTypes = [];
    public string[][] RawPotionPuzzles = [];
    public Dictionary<string, string[]> PotionPuzzles = [];

    public override void RunShenanigans()
    {
        RawPotionPuzzles = [.. ReadData("Puzzles").Select(s => s.Split('|'))];
        PotionPuzzles = RawPotionPuzzles.GroupBy(arr => arr[0]).ToDictionary(
            g => g.Key, g => (string[])[.. g.Select(arr => arr[1])]
        );
        PuzzleTypes = [.. PotionPuzzles.SelectMany(kv => kv.Value).DistinctBy(s => s)];
    }

    public override void Options(OptionsFactory options_fact)
    {
        options_fact.AddCheckOptions(method =>
            method
               .AddCode("items = random.choice(random_starting_config)")
               .AddCode("items2 = random.choice(random_starting_config)")
               .AddCode("world.starting_color = items[0]")
               .AddCode("world.starting_puzzle = items[1]")
               .AddCode("world.starting_color2 = items2[0]")
               .AddCode("world.starting_puzzle2 = items2[1]")
        );
    }

    public override void Locations(LocationFactory location_fact)
    {
        location_fact
           .AddLocations(
                "shelves",
                PotionPuzzles
                   .SelectMany(kv => kv.Value.Select(p => (string[])[$"Complete {kv.Key} Potions: {p} Puzzle", kv.Key]))
            ).AddIndependentVariable(
                new StringDoubleArray(
                    "random_starting_config",
                    [
                        .. RawPotionPuzzles.Select(arr => (string[])
                            [
                                $"Unlock {arr[0]} Potions", $"Unlock {arr[1]} Puzzles"
                            ]
                        )
                    ]
                )
            );
    }

    public override void Items(ItemFactory item_fact)
    {
        item_fact.AddItemListVariable(
                      "potions", ItemClassification.Progression,
                      list: [.. PotionPuzzles.Keys.Select(s => $"Unlock {s} Potions")]
                  ).AddItemListVariable(
                      "puzzles", ItemClassification.Progression,
                      list: [.. PuzzleTypes.Select(s => $"Unlock {s} Puzzles")]
                  ).AddItem("Cat Food", ItemClassification.Filler)
                 .AddCreateItems(method =>
                      method.CreateItemsFromList(
                                 "potions",
                                 exclusionCondition: "item == world.starting_color or item == world.starting_color2"
                             )
                            .CreateItemsFromList(
                                 "puzzles",
                                 exclusionCondition: "item == world.starting_puzzle or item == world.starting_puzzle2"
                             )
                            .FillRemainingWithItem("Cat Food")
                  );
    }

    public override void Rules(RuleFactory rule_fact)
    {
        rule_fact.AddLogicRules(
            PotionPuzzles
               .SelectMany(kv => kv.Value.Select(p =>
                        (string[])[$"Complete {kv.Key} Potions: {p} Puzzle", $"has[\"Unlock {p} Puzzles\"]"]
                    )
                )
               .ToDictionary(arr => arr[0], arr => arr[1])
        );
    }

    public override void Regions(RegionFactory region_fact)
    {
        region_fact
           .AddRegions(regions: [.. PotionPuzzles.Keys])
           .ForEachOf(
                PotionPuzzles.Keys,
                p => region_fact.AddConnectionCompiledRule("Menu", p, $"has[\"Unlock {p} Potions\"]")
            )
           .AddLocationsFromList("shelves");
    }

    public override void Init(WorldInitFactory init_fact)
    {
        init_fact
           .UseInitFunction(method => method
                                     .AddCode(new Variable("self.starting_color", "\"\""))
                                     .AddCode(new Variable("self.starting_color2", "\"\""))
                                     .AddCode(new Variable("self.starting_puzzle", "\"\""))
                                     .AddCode(new Variable("self.starting_puzzle2", "\"\""))
            )
           .AddUseUniversalTrackerPassthrough(
                method => method
                         .CreateUtPassthrough("\"starting_color\"", "self.starting_color")
                         .CreateUtPassthrough("\"starting_color2\"", "self.starting_color2")
                         .CreateUtPassthrough("\"starting_puzzle\"", "self.starting_puzzle")
                         .CreateUtPassthrough("\"starting_puzzle2\"", "self.starting_puzzle2"),
                yamlNeeded: false
            )
           .UseGenerateEarly(method =>
                method
                   .CreatePushPrecollected("self.starting_color", stringify: false)
                   .CreatePushPrecollected("self.starting_color2", stringify: false)
                   .CreatePushPrecollected("self.starting_puzzle", stringify: false)
                   .CreatePushPrecollected("self.starting_puzzle2", stringify: false)
            )
           .UseSetRules(method =>
                method.CreateGoalCompiledCondition(
                    string.Join(
                        " and ",
                        PuzzleTypes.Select(p => $"has[\"Unlock {p} Puzzles\"]").Concat(
                            PotionPuzzles.Keys.Select(p => $"has[\"Unlock {p} Potions\"]")
                        )
                    )
                )
            )
           .UseFillSlotData(
                new Dictionary<string, string>
                {
                    ["uuid"] = "str(shuffled)", ["starting_color"] = "str(self.starting_color)",
                    ["starting_color2"] = "str(self.starting_color)", ["starting_puzzle"] = "str(self.starting_puzzle)",
                    ["starting_puzzle2"] = "str(self.starting_puzzle)",
                },
                method => method.CreateUniqueId()
            )
           .UseGetFillerItemName("Cat Food")
           .InjectCodeIntoWorld(world => world.AddVariable(new Variable("gen_puml", "False")))
           .UseGenerateOutput(method => method.PumlGenCode());
    }

    public override GraphBuilder? GenerateGraphViz(WorldFactory worldFactory, GraphBuilder builder) => builder;
}