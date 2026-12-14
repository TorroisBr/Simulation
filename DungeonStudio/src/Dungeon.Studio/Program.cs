using System.Globalization;
using System.Text;
using Avalonia;
using Dungeon.Core;
using Dungeon.ProjectFiles;

namespace Dungeon.Studio;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--validate")
            return ValidateProject(args[1]);
        if (args.Length == 3 && args[0] == "--smoke-create")
            return CreateSmokeProject(args[1], args[2]);

        App.LaunchArguments = args;
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(Array.Empty<string>());
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();

    private static int ValidateProject(string path)
    {
        try
        {
            var codec = new ProjectJsonCodec();
            var result = codec.ReadAndValidate(AtomicProjectFileStore.ReadCapped(path));
            if (!result.Success || result.Value == null)
            {
                foreach (var diagnostic in result.Diagnostics) Console.Error.WriteLine(diagnostic);
                return 2;
            }
            var document = result.Value;
            var simulationDiagnostics = DungeonValidator.ValidateForSimulation(document);
            if (simulationDiagnostics.Count != 0)
            {
                foreach (var diagnostic in simulationDiagnostics) Console.Error.WriteLine(diagnostic);
                return 2;
            }
            var digest = DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(codec.WriteCanonical(document)));
            var packResult = ContentPackLoader.LoadBuiltInDirectory(Path.Combine(AppContext.BaseDirectory, "content", "core"));
            var compatibility = new StudioProjectService(codec).AssessCompatibility(document, packResult.Value);
            Console.WriteLine("VALID project=" + document.ProjectId + " seed=" + document.Origin.Seed.ToString(CultureInfo.InvariantCulture)
                + " rooms=" + document.Rooms.Count + " semanticSha256=" + digest + " canRegenerate=" + compatibility.CanRegenerate);
            Console.WriteLine(compatibility.Message);
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            Console.Error.WriteLine("INVALID " + ex.Message);
            return 2;
        }
    }

    private static int CreateSmokeProject(string path, string seedText)
    {
        if (!long.TryParse(seedText, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seed))
        {
            Console.Error.WriteLine("Seed must be a signed 64-bit integer.");
            return 2;
        }
        var pack = ContentPackLoader.LoadBuiltInDirectory(Path.Combine(AppContext.BaseDirectory, "content", "core"));
        if (!pack.Success || pack.Value == null)
        {
            foreach (var diagnostic in pack.Diagnostics) Console.Error.WriteLine(diagnostic);
            return 2;
        }
        var codec = new ProjectJsonCodec();
        var document = new StudioProjectService(codec).GenerateSpatial(seed, pack.Value, DungeonGenerationProfile.Branching);
        if (!document.Success || document.Value == null)
        {
            foreach (var diagnostic in document.Diagnostics) Console.Error.WriteLine(diagnostic);
            return 2;
        }
        var bytes = codec.WriteCanonical(document.Value);
        var saved = AtomicProjectFileStore.Save(path, bytes, null, explicitOverwrite: false, codec);
        if (!saved.Success)
        {
            foreach (var diagnostic in saved.Diagnostics) Console.Error.WriteLine(diagnostic);
            return 2;
        }
        Console.WriteLine("CREATED " + Path.GetFullPath(path) + " sha256=" + saved.Value);
        return 0;
    }
}
