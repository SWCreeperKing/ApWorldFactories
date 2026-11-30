using System.Diagnostics;
using System.Reflection;
using System.Threading.Tasks.Sources;
using CreepyUtil.Archipelago.WorldFactory;
using CreepyUtil.ClrCnsl;
using CreepyUtil.Pos;
using static WorldBuilder.Runner;

namespace WorldBuilder;

public abstract class BuildData
{
    public const string MainDirectory = "../../../";
    public const string RawOutputPath = $"{MainDirectory}Output/";
    public const string RawInputPath = $"{MainDirectory}Input/";

    public abstract string SteamDirectory { get; }
    public abstract string ModFolderName { get; }
    public abstract string GameName { get; }
    public abstract string ApWorldName { get; }
    public abstract string WorldVersion { get; }
    public virtual string ArchipelagoVersion => "0.6.5";
    public virtual string GameFolder => GameName;
    public virtual string MainSheetGid => "0";
    public virtual bool IsManual => false;

    public virtual string GamePath => SteamDirectory is "" ? "" : $"{SteamDirectory}/{GameFolder}";

    public virtual string WriteOutputDirectory => SteamDirectory is "" || ModFolderName is ""
        ? $"{RawOutputPath}{GameFolder}"
        : $"{GamePath}/Mods/{ModFolderName}/Data";

    public virtual string ReadInputDirectory => $"{RawInputPath}{GameName}/";
    public virtual string ApWorldPath => $"E:/coding projects/python/Deathipelago/worlds/{ApWorldName}";
    public virtual string CsvPath => $"E:/coding projects/C#/ApWorldFactories/ApWorldFactories/Spreadsheets/{GameName}";
    public virtual string GoogleSheetId => "";
    public virtual string MainSheetLink => $"https://docs.google.com/spreadsheets/d/{GoogleSheetId}/export?format=csv";
    public virtual string GraphOutput => "svg";
    public virtual LocalFillSettings LocalFillSettings => new(-1);

    public virtual Dictionary<string, string> SheetGids { get; } = [];

    public void DownloadSheets()
    {
        if (GoogleSheetId is "") return;
        if (!Directory.Exists(CsvPath)) Directory.CreateDirectory(CsvPath);
        using var client = new HttpClient();
        var pos = ClrCnsl.GetCursor();
        var amount = SheetGids.Count + 1;
        PrintProgress(pos, 0, amount, "Sheet(s) Downloaded");
        DownloadSheet(client, $"{MainSheetLink}&gid={MainSheetGid}", "main");
        PrintProgress(pos, 1, amount, "Sheet(s) Downloaded");
        var i = 2;
        foreach (var (name, gid) in SheetGids)
        {
            DownloadSheet(client, $"{MainSheetLink}&gid={gid}", name);
            PrintProgress(pos, i++, amount, "Sheet(s) Downloaded");
        }
    }

    private void DownloadSheet(HttpClient client, string url, string output)
    {
        var response = client.GetAsync(url).GetAwaiter().GetResult();
        var csvData = response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
        File.WriteAllBytes($"{CsvPath}/{output}.csv", csvData);
    }

    private static void PrintProgress(Pos pos, int curr, int amount, string text)
    {
        var real = ClrCnsl.GetCursor();
        ClrCnsl.SetCursor(pos);
        ClrCnsl.ProgressBar(curr, amount, 20, d => d switch { < 1 => ConsoleColor.Cyan, >= 1 => ConsoleColor.Green });
        ClrCnsl.WriteLine($"\n{curr}/{amount} {text}");
        ClrCnsl.SetCursor(real);
    }

    public CsvFactory GetSpreadsheet(string sheet = "main", int linesFromTop = 1, int linesFromLeft = 0)
        => new CsvParser($"{CsvPath}/{sheet}.csv", linesFromTop, linesFromLeft).ToFactory();

    public void WriteData(string file, IEnumerable<string> data, string ext = "txt")
    {
        if (WriteOutputDirectory is "") return;
        ClrCnsl.WriteLine($"[#darkgray]Writing: [{WriteOutputDirectory}/{file}.{ext}]");
        File.WriteAllLines($"{WriteOutputDirectory}/{file}.{ext}", data);
    }

    public T[] ReadData<T>(string file, Func<string, T> iterAction, string ext = "txt")
        => [.. ReadData(file, ext).Select(iterAction)];

    public string[] ReadData(string file, string ext = "txt") => File.ReadAllLines($"{ReadInputDirectory}{file}.{ext}");

    public string ReadDataWhile(string file, string ext = "txt")
        => File.ReadAllText($"{ReadInputDirectory}{file}.{ext}");

    public CsvFactory ReadCsv(string fileName, int linesFromTop = 1, int linesFromLeft = 0)
        => new CsvParser($"{ReadInputDirectory}{fileName}.csv", linesFromTop, linesFromLeft).ToFactory();

    public void Run()
    {
        ClrCnsl.Clr();
        var builder = new WorldFactory(GameName)
                     .SetOnCompilerError((e, s) => ClrCnsl.WriteLine($"[#red]Error: [{s}]\n{e}"))
                     .SetOutputDirectory(ApWorldPath);

        if (LocalFillSettings.Enabled)
            builder.EnableLocalFill(LocalFillSettings.Min, LocalFillSettings.Default, LocalFillSettings.Max);

        if (WriteOutputDirectory is not "" && !Directory.Exists(WriteOutputDirectory))
            Directory.CreateDirectory(WriteOutputDirectory);
        if (!Directory.Exists(ApWorldPath)) Directory.CreateDirectory(ApWorldPath);

        var options_fact = builder.GetOptionsFactory(GithubLink);
        var host_fact = builder.GetHostSettingsFactory(GithubLink);
        var location_fact = builder.GetLocationFactory(GithubLink);
        var item_fact = builder.GetItemFactory(GithubLink);
        var rule_fact = builder.GetRuleFactory(GithubLink);
        var region_fact = builder.GetRegionFactory(GithubLink);
        var init_fact = builder.GetInitFactory(GithubLink);

        var cur = ClrCnsl.GetCursor();
        const int stepCount = 18;
        var i = 0;
        ClrCnsl.SetCursor(cur.X, cur.Y + 2);
        PrintProgress(cur, i++, stepCount, "Manipulating Data");
        RunShenanigans();

        PrintProgress(cur, i++, stepCount, "Generating Options");
        Options(options_fact);
        PrintProgress(cur, i++, stepCount, "Generating Host Settings");
        HostSettings(host_fact);
        PrintProgress(cur, i++, stepCount, "Generating Locations    ");
        Locations(location_fact);
        PrintProgress(cur, i++, stepCount, "Generating Items    ");
        Items(item_fact);
        PrintProgress(cur, i++, stepCount, "Generating Rules");
        Rules(rule_fact);
        PrintProgress(cur, i++, stepCount, "Generating Regions");
        Regions(region_fact);
        PrintProgress(cur, i++, stepCount, "Generating Init   ");
        Init(init_fact);

        PrintProgress(cur, i++, stepCount, "Outputting Options");
        GenerateOptions(options_fact);
        PrintProgress(cur, i++, stepCount, "Outputting Host Settings");
        GenerateHostSettings(host_fact);
        PrintProgress(cur, i++, stepCount, "Outputting Locations    ");
        GenerateLocations(out var locationList, location_fact);
        PrintProgress(cur, i++, stepCount, "Outputting Items    ");
        GenerateItems(out var itemList, item_fact);
        PrintProgress(cur, i++, stepCount, "Outputting Rules");
        GenerateRules(rule_fact);
        PrintProgress(cur, i++, stepCount, "Outputting Regions");
        GenerateRegions(region_fact);
        PrintProgress(cur, i++, stepCount, "Outputting Init   ");
        GenerateInit(init_fact);

        PrintProgress(cur, i++, stepCount, "Writing Ap Json");
        GenerateJson(builder);

        PrintProgress(cur, i++, stepCount, "Processing Locations");
        ProcessLocationList(locationList);
        PrintProgress(cur, i++, stepCount, "Processing Items    ");
        ProcessItemList(itemList);
        PrintProgress(cur, i++, stepCount, "World Built!    ");

        ClrCnsl.WriteLine("Checking for Graph Gen");
        var associations = rule_fact.GetRuleMapAssociations();
        Func<string, string> getRule = s => associations.GetValueOrDefault(s, "");
        string[][] locationDoubleArray =
        [
            .. location_fact.ReadLocationsDoubleArray().SelectMany(kv => kv.Value.ToArray())
        ];

        var graphBuilder =
            new GraphBuilder(GameName, locationDoubleArray, getRule)
               .AddRegions(region_fact.StoredRegions)
               .ForEachOf(region_fact.StoredRegionData, (b, d) => b.AddConnection(d.RawFrom, d.RawTo, d.Rule))
               .AddLocationsFromDoubleArray(locationDoubleArray, getRule)
               .ForEachOf(region_fact.StoredLocationData, (b, d) => b.AddLocation(d.RawRegion, getRule, d.RawLocationName))
               .ForEachOf(
                    region_fact.StoredEventLocationData,
                    (b, d) => b.AddEventLocation(d.RawRegion, getRule, d.RawLocationName, d.RawInheritLocationRule, d.RawItemName)
                );

        var graph = GenerateGraphViz(builder, graphBuilder);

        if (graph is null)
        {
            ClrCnsl.WriteLine("No Graph Detected :(");
            return;
        }

        var graphData = graph.GenString();
        ClrCnsl.WriteLine("Writing Graph Data");
        if (!Directory.Exists($"{RawOutputPath}/Raw Graph Data"))
            Directory.CreateDirectory($"{RawOutputPath}/Raw Graph Data");
        if (!Directory.Exists($"{RawOutputPath}/Graph Output"))
            Directory.CreateDirectory($"{RawOutputPath}/Graph Output");

        File.WriteAllText($"{RawOutputPath}/Raw Graph Data/{GameName}.dot", graphData);

        ClrCnsl.WriteLine("Generating Graph");

        var curDir = Directory.GetCurrentDirectory();
        var cmd1 = $"cd {curDir}";
        var cmd2
            = $"\"{GraphVizPath}\" -T{GraphOutput} \"{RawOutputPath}Raw Graph Data/{GameName}.dot\" > \"{RawOutputPath}Graph Output/{GameName}.{GraphOutput}\"";

        var graphProcess = new ProcessStartInfo
        {
            FileName = "cmd.exe", RedirectStandardOutput = true, RedirectStandardError = true,
            CreateNoWindow = true, RedirectStandardInput = true
        };

        using var process = new Process();
        process.StartInfo = graphProcess;
        process.Start();

        using var sw = process.StandardInput;
        if (sw.BaseStream.CanWrite)
        {
            ClrCnsl.WriteLine($"Running: [#darkgray]{cmd1}");
            sw.WriteLine(cmd1);
            ClrCnsl.WriteLine($"Running: [#darkgray]{cmd2}");
            sw.WriteLine(cmd2);
            sw.WriteLine("exit");
        }

        var output = process.StandardOutput.ReadToEnd();
        if (output.Trim() is not "") ClrCnsl.WriteLine($"Output: [#darkgray]{output}");
        var error = process.StandardError.ReadToEnd();

        ClrCnsl.WriteLine(!string.IsNullOrEmpty(error) ? $"[#red]Error: {error}" : "Graph Generated");
    }

    public abstract void RunShenanigans();

    public virtual void Options(OptionsFactory options_fact) => options_fact.AddCheckOptions();

    public virtual void HostSettings(HostSettingsFactory host_fact) { }

    public abstract void Locations(LocationFactory location_fact);
    public abstract void Items(ItemFactory item_fact);
    public abstract void Rules(RuleFactory rule_fact);
    public abstract void Regions(RegionFactory region_fact);
    public abstract void Init(WorldInitFactory init_fact);

    public virtual void GenerateOptions(OptionsFactory optionsFactory) => optionsFactory.GenerateOptionFile();

    public virtual void GenerateHostSettings(HostSettingsFactory hostSettingsFactory)
        => hostSettingsFactory.GenerateHostSettingsFile();

    public virtual void GenerateLocations(out string[] locationList, LocationFactory locationFactory)
        => locationFactory.GenerateLocationFile(out locationList);

    public virtual void GenerateItems(out string[] itemList, ItemFactory itemFactory)
        => itemFactory.GenerateItemsFile(out itemList);

    public virtual void GenerateRules(RuleFactory ruleFactory) => ruleFactory.GenerateRulesFile();
    public virtual void GenerateRegions(RegionFactory regionFactory) => regionFactory.GenerateRegionFile();
    public virtual void GenerateInit(WorldInitFactory initFactory) => initFactory.GenerateInitFile();

    public virtual void GenerateJson(WorldFactory worldFactory)
        => worldFactory.GenerateArchipelagoJson(ArchipelagoVersion, WorldVersion, DefaultAuthors);

    public virtual void ProcessLocationList(string[] locationList) { }

    public virtual void ProcessItemList(string[] itemList) { }

    public virtual GraphBuilder? GenerateGraphViz(WorldFactory worldFactory, GraphBuilder builder) => null;
}

public class DataCreator<T> : CsvTableRowCreator<T>
{
    public override T CreateRowData(string[] param) => (T)Activator.CreateInstance(typeof(T), [(DataArray)param])!;
}

public static class Extensions
{
    public static string[] SplitAndTrim(this string txt, char splitter)
        => [.. txt.Split(splitter).Select(s => s.Trim())];

    public static string[] SplitAndTrim(this string txt, string splitter)
        => [.. txt.Split(splitter).Select(s => s.Trim())];

    public static bool IsTrue(this string text) => text is not "" && text[0] is 't' or 'T' or 'y' or 'Y';

    public static string OptionVariableFormat(this string text, string prefix = "", string suffix = "")
        => $"{prefix.LowerReplace()}{text.LowerReplace()}{suffix.LowerReplace()}";

    public static string OptionFormat(this string text, string options = "options", string prefix = "",
        string suffix = "") => $"{options}.{prefix.LowerReplace()}{text.LowerReplace()}{suffix.LowerReplace()}";

    public static string LowerReplace(this string text) => text.ToLower().Replace(' ', '_');

    public static CsvFactory ReadTable<T>(this CsvFactory factory, CsvTableRowCreator<T> creator, out T[] table)
    {
        var fieldsCount = typeof(T).GetFields().Count(f => f.GetCustomAttributes<MarkAttribute>().Any());
        return factory.ReadTable(creator, fieldsCount, out table);
    }

    public static CsvFactory ReadTable<T>(this CsvFactory factory, out T[] table)
        => factory.ReadTable(new DataCreator<T>(), out table);

    public static T ForEachOf<T, TV>(this T t, IEnumerable<TV> arr, Action<TV> action)
    {
        foreach (var v in arr) action(v);
        return t;
    }

    public static T ForEachOf<T, TV>(this T t, IEnumerable<TV> arr, Action<T, TV> action)
    {
        foreach (var v in arr) action(t, v);
        return t;
    }

    public static string AsStringifiedArray(this IEnumerable<string> arr, string surround = "\"",
        string separator = ", ", string leftEnd = "[",
        string rightEnd = "]")
        => $"{leftEnd}{string.Join(separator, arr.Select(s => s.Surround(surround)))}{rightEnd}";
}

public readonly struct LocalFillSettings(int def = -1, int min = 0, int max = 97)
{
    public readonly int Default = def;
    public readonly int Min = min;
    public readonly int Max = max;
    public bool Enabled => Default >= 0;
}

[AttributeUsage(AttributeTargets.Field)]
public class MarkAttribute : Attribute;