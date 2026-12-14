using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

/// <summary>
/// Assembly identity used only by the fixed .NET 10 NoSave Genesis host.
/// This is deliberately independent of P12's assembly identity DTO.
/// </summary>
internal sealed class DailyV1NoSaveGenesisAssemblyIdentity
{
    internal DailyV1NoSaveGenesisAssemblyIdentity(Assembly assembly)
    {
        if (assembly == null || assembly.IsDynamic)
            throw new ArgumentException("A fixed NoSave host assembly is required.", nameof(assembly));
        AssemblyName name = assembly.GetName();
        if (string.IsNullOrWhiteSpace(name.Name) || name.Version == null)
            throw new ArgumentException("The NoSave host assembly identity is incomplete.", nameof(assembly));
        SimpleName = name.Name;
        Version = name.Version.ToString();
        ModuleVersionId = assembly.ManifestModule.ModuleVersionId.ToString("D").ToLowerInvariant();
    }

    internal string SimpleName { get; }
    internal string Version { get; }
    internal string ModuleVersionId { get; }
}

/// <summary>
/// Ephemeral, non-persisted identity for the single supported .NET 10
/// Windows-x64 NoSave Genesis route. It is not a P12 host identity or
/// compatibility descriptor.
/// </summary>
internal sealed class DailyV1NoSaveGenesisRuntimeIdentity
{
    private const string RequiredEntryAssemblyName = "Simulation.Lab.GenesisNet10";
    private const string RequiredFrameworkDescription = ".NET 10.0.15";
    private const string RequiredRuntimeVersion = "10.0.15";
    private const string RequiredTargetFramework = ".NETCoreApp,Version=v10.0";
    private const string RequiredProtocolAnchorName = "DailyV1StdioChildHost";
    private const string RequiredObservationAnchorName = "DailyV1ObservationV1Encoder";
    private readonly Type hostEntryPointType;
    private readonly Type protocolAnchorType;
    private readonly Type observationAnchorType;
    private readonly ReadOnlyCollection<DailyV1NoSaveGenesisAssemblyIdentity> assemblies;

    private DailyV1NoSaveGenesisRuntimeIdentity(
        Type hostEntryPointType,
        Type protocolAnchorType,
        Type observationAnchorType,
        string runtimeFrameworkDescription,
        string runtimeVersion,
        string operatingSystemDescription,
        string operatingSystemArchitecture,
        string runtimeIdentifier,
        string processArchitecture,
        string targetFramework,
        string numericProfileId,
        int numericProfileVersion,
        IEnumerable<DailyV1NoSaveGenesisAssemblyIdentity> assemblies)
    {
        this.hostEntryPointType = hostEntryPointType;
        this.protocolAnchorType = protocolAnchorType;
        this.observationAnchorType = observationAnchorType;
        RuntimeFrameworkDescription = runtimeFrameworkDescription;
        RuntimeVersion = runtimeVersion;
        OperatingSystemDescription = operatingSystemDescription;
        OperatingSystemArchitecture = operatingSystemArchitecture;
        RuntimeIdentifier = runtimeIdentifier;
        ProcessArchitecture = processArchitecture;
        TargetFramework = targetFramework;
        NumericProfileId = numericProfileId;
        NumericProfileVersion = numericProfileVersion;
        this.assemblies = new ReadOnlyCollection<DailyV1NoSaveGenesisAssemblyIdentity>(
            new List<DailyV1NoSaveGenesisAssemblyIdentity>(assemblies));
    }

    internal string RuntimeFrameworkDescription { get; }
    internal string RuntimeVersion { get; }
    internal string OperatingSystemDescription { get; }
    internal string OperatingSystemArchitecture { get; }
    internal string RuntimeIdentifier { get; }
    internal string ProcessArchitecture { get; }
    internal string TargetFramework { get; }
    internal string NumericProfileId { get; }
    internal int NumericProfileVersion { get; }
    internal IReadOnlyList<DailyV1NoSaveGenesisAssemblyIdentity> Assemblies => assemblies;
    internal string RouteIdentity => "DailyV1/NoSaveGenesis/Windows-x64/net10";

    /// <summary>Captures the actual fixed runtime and executable assembly facts.</summary>
    internal static bool TryCapture(
        Type hostEntryPointType,
        Type protocolAnchorType,
        Type observationAnchorType,
        out DailyV1NoSaveGenesisRuntimeIdentity identity)
    {
        identity = null;
        if (hostEntryPointType == null || protocolAnchorType == null
            || observationAnchorType == null || hostEntryPointType.Assembly.IsDynamic
            || protocolAnchorType.Assembly.IsDynamic || observationAnchorType.Assembly.IsDynamic)
            return false;

        try
        {
            Assembly hostAssembly = hostEntryPointType.Assembly;
            AssemblyName hostName = hostAssembly.GetName();
            TargetFrameworkAttribute targetFramework =
                hostAssembly.GetCustomAttribute<TargetFrameworkAttribute>();
            if (hostName == null
                || !string.Equals(hostName.Name, RequiredEntryAssemblyName, StringComparison.Ordinal)
                || !ReferenceEquals(Assembly.GetEntryAssembly(), hostAssembly)
                || !string.Equals(protocolAnchorType.FullName,
                    RequiredProtocolAnchorName, StringComparison.Ordinal)
                || !ReferenceEquals(protocolAnchorType.Assembly, hostAssembly)
                || !string.Equals(observationAnchorType.FullName,
                    RequiredObservationAnchorName, StringComparison.Ordinal)
                || !ReferenceEquals(observationAnchorType.Assembly, hostAssembly)
                || targetFramework == null
                || !string.Equals(targetFramework.FrameworkName, RequiredTargetFramework, StringComparison.Ordinal)
                || !RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                || RuntimeInformation.OSArchitecture != Architecture.X64
                || RuntimeInformation.ProcessArchitecture != Architecture.X64
                || !string.Equals(GetRuntimeIdentifier(), "win-x64", StringComparison.Ordinal)
                || !string.Equals(Environment.Version.ToString(), RequiredRuntimeVersion, StringComparison.Ordinal)
                || !string.Equals(RuntimeInformation.FrameworkDescription,
                    RequiredFrameworkDescription, StringComparison.Ordinal))
                return false;

            var requestedAnchors = new List<Assembly>
            {
                hostAssembly,
                protocolAnchorType.Assembly,
                observationAnchorType.Assembly,
                typeof(DailyV1NoSaveGenesisRuntimeIdentity).Assembly,

                typeof(DailyV1ApplicationHost).Assembly,
                typeof(P12ANumericProfileIdentity).Assembly
            };
            var anchoredAssemblies = new List<Assembly>(requestedAnchors.Count);
            var seenAssemblies = new HashSet<Assembly>();
            foreach (Assembly assembly in requestedAnchors)
                if (seenAssemblies.Add(assembly))
                    anchoredAssemblies.Add(assembly);
            anchoredAssemblies.Sort((left, right) =>
                StringComparer.Ordinal.Compare(left.GetName().Name, right.GetName().Name));
            var assemblyIdentities = new List<DailyV1NoSaveGenesisAssemblyIdentity>(
                anchoredAssemblies.Count);
            var mvids = new List<string>(anchoredAssemblies.Count);
            for (int index = 0; index < anchoredAssemblies.Count; index++)
            {
                string mvid = anchoredAssemblies[index].ManifestModule.ModuleVersionId.ToString("D");
                mvids.Add(mvid);
                assemblyIdentities.Add(
                    new DailyV1NoSaveGenesisAssemblyIdentity(anchoredAssemblies[index]));
            }
            if (!P12ANumericProfileIdentity.TryCreateCoreClr(
                    mvids, out string numericProfileId, out int numericProfileVersion))
                return false;

            identity = new DailyV1NoSaveGenesisRuntimeIdentity(
                hostEntryPointType,
                protocolAnchorType,
                observationAnchorType,
                RuntimeInformation.FrameworkDescription,
                Environment.Version.ToString(),
                RuntimeInformation.OSDescription,
                RuntimeInformation.OSArchitecture.ToString(),
                GetRuntimeIdentifier(),
                RuntimeInformation.ProcessArchitecture.ToString(),
                targetFramework.FrameworkName,
                numericProfileId,
                numericProfileVersion,
                assemblyIdentities);
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is InvalidOperationException || exception is NotSupportedException
            || exception is TypeLoadException || exception is TargetInvocationException)
        {
            identity = null;
            return false;
        }
    }

    internal bool MatchesCurrentProcess()
    {
        if (hostEntryPointType == null
            || !TryCapture(hostEntryPointType, protocolAnchorType, observationAnchorType,
                out DailyV1NoSaveGenesisRuntimeIdentity current))
            return false;
        if (!string.Equals(RuntimeFrameworkDescription, current.RuntimeFrameworkDescription, StringComparison.Ordinal)
            || !string.Equals(RuntimeVersion, current.RuntimeVersion, StringComparison.Ordinal)
            || !string.Equals(OperatingSystemDescription, current.OperatingSystemDescription, StringComparison.Ordinal)
            || !string.Equals(OperatingSystemArchitecture, current.OperatingSystemArchitecture, StringComparison.Ordinal)
            || !string.Equals(RuntimeIdentifier, current.RuntimeIdentifier, StringComparison.Ordinal)
            || !string.Equals(ProcessArchitecture, current.ProcessArchitecture, StringComparison.Ordinal)
            || !string.Equals(TargetFramework, current.TargetFramework, StringComparison.Ordinal)
            || !string.Equals(NumericProfileId, current.NumericProfileId, StringComparison.Ordinal)
            || NumericProfileVersion != current.NumericProfileVersion
            || assemblies.Count != current.assemblies.Count)
            return false;
        for (int index = 0; index < assemblies.Count; index++)
        {
            DailyV1NoSaveGenesisAssemblyIdentity left = assemblies[index];
            DailyV1NoSaveGenesisAssemblyIdentity right = current.assemblies[index];
            if (!string.Equals(left.SimpleName, right.SimpleName, StringComparison.Ordinal)
                || !string.Equals(left.Version, right.Version, StringComparison.Ordinal)
                || !string.Equals(left.ModuleVersionId, right.ModuleVersionId, StringComparison.Ordinal))
                return false;
        }
        return true;
    }

    private static string GetRuntimeIdentifier() =>
        AppContext.GetData("RUNTIME_IDENTIFIER") as string;
}
