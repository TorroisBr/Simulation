using System;

internal static class Program
{
    internal static int Main(string[] args)
    {
        if (ConnectedWorldProfileAcceptance.IsInvocation(args))
            return ConnectedWorldProfileAcceptance.Run(args, Console.Out, Console.Error);

        if (DailyV1StdioObservationProfileSelector.TrySelect(
                args, out DailyV1StdioObservationProfile profile))
            return DailyV1StdioChildHost.RunNet10NoSaveGenesis(
                Console.OpenStandardInput(),
                Console.OpenStandardOutput(),
                Console.Error,
                new DailyV1GenesisNet10StdioRuntimeAdapter(profile));

        Console.Error.WriteLine(
            "usage: Simulation.Lab.GenesisNet10 serve-daily-stdio-v1 [--runtime-profile ConnectedWorld-Daily-NoSave-v1] | --acceptance-connected-world-v1 <owned-temp-parent> <volume-serial-hex8> <file-index-hex16>");
        return 2;
    }
}
