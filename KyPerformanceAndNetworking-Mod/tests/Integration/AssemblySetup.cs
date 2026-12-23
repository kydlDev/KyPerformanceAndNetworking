// AssemblySetup.cs - installs the game / KydlCore assembly resolver for every test of this project.

using KyPerformanceAndNetworking.Tests.Common;

namespace KyPerformanceAndNetworking.Tests.Integration;

/// <summary>Runs <see cref="GameAssemblyResolver" /> once for every test in this project.</summary>
[SetUpFixture]
public sealed class AssemblySetup : GameAssemblyResolver
{
}
