using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Test collection for tests that force garbage collections (e.g. assembly-unload checks). It runs
/// with parallelisation disabled so forced, compacting GCs cannot perturb the per-thread
/// allocation measurements of tests running concurrently.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GcSensitiveCollection
{
    /// <summary>The collection name used by <see cref="CollectionAttribute"/>.</summary>
    public const string Name = "GC-sensitive (non-parallel)";
}
