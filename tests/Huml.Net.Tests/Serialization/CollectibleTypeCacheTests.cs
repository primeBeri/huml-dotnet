using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using AwesomeAssertions;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Regression tests for GitHub issue #58 (TASK-038): Huml.Net's static type caches must not
/// keep a collectible <see cref="AssemblyLoadContext"/> alive. A host (e.g. a Revit add-in) loads
/// plug-ins into a collectible context and unloads it on hot reload; any strong reference from a
/// static cache to a plug-in type roots the whole context and leaks a copy per reload.
/// </summary>
/// <remarks>
/// The plug-in is compiled with Roslyn so it can use the real attributes and base types, then
/// loaded into a collectible context that resolves Huml.Net from the default context (as a host
/// would share it). Each scenario runs in a non-inlined helper and hands back only a
/// <see cref="WeakReference"/> plus primitive results, so the test method itself holds nothing
/// from the plug-in when it forces collection.
/// <para>
/// Runs in a non-parallel collection: it forces full, compacting collections, which reset every
/// thread's allocation context and would skew the allocation-budget tests running alongside it.
/// </para>
/// </remarks>
[Collection(GcSensitiveCollection.Name)]
public sealed class CollectibleTypeCacheTests
{
    private const string PluginSource = """
        using System.Collections.Generic;
        using Huml.Net.Parser;
        using Huml.Net.Serialization;

        namespace Plugin;

        public enum Highlight { None, Red, Green }

        [HumlPolymorphic("kind")]
        [HumlDerivedType(typeof(Circle), "circle")]
        public abstract class Shape { }

        public sealed class Circle : Shape { public double R { get; set; } }

        [HumlConverter(typeof(TagConverter))]
        public sealed class Tag { public string Value { get; set; } = ""; }

        public sealed class TagConverter : HumlConverter<Tag>
        {
            public override Tag Read(HumlNode node) => new Tag { Value = (string)((HumlScalar)node).Value! };
            public override void Write(HumlWriterContext context, Tag value) => context.AppendRaw("\"" + value.Value + "\"");
        }

        public sealed class Settings
        {
            public string Name { get; set; } = "";
            public Highlight Badge { get; set; }
            public List<Highlight> History { get; set; } = new();
            public IReadOnlyList<Highlight> Recent { get; set; } = new List<Highlight>();
            public Dictionary<string, Highlight> Map { get; set; } = new();
            public Shape? Shape { get; set; }
            public Tag? Tag { get; set; }
            public Highlight? Maybe { get; set; }
        }

        public sealed class UpperCasePolicy : HumlNamingPolicy
        {
            public override string ConvertName(string name) => name.ToUpperInvariant();
        }
        """;

    private const string PluginDocument = """
        %HUML v0.2.0
        Name: "plug-in"
        Badge: "Red"
        History:: "Red", "Green"
        Recent:: "None"
        Map::
          a: "Green"
        Shape::
          kind: "circle"
          R: 2.5
        Tag: "t1"
        Maybe: "Green"
        """;

    /// <summary>Host-side type: a plug-in naming policy applied to it must not root the plug-in.</summary>
    public sealed class HostDto
    {
        public string Title { get; set; } = string.Empty;
        public HostColour Colour { get; set; }
    }

    public enum HostColour { Plain, Bold }

    private static readonly Lazy<byte[]> PluginImage = new(CompilePlugin);

    private static byte[] CompilePlugin()
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Where(p =>
            {
                var name = Path.GetFileNameWithoutExtension(p);
                return name.StartsWith("System.", StringComparison.Ordinal)
                    || name is "System" or "mscorlib" or "netstandard";
            })
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .Append(MetadataReference.CreateFromFile(typeof(HumlSerializer).Assembly.Location))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            "Huml.Net.Tests.CollectiblePlugin",
            new[] { CSharpSyntaxTree.ParseText(PluginSource) },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        if (!result.Success)
            throw new InvalidOperationException(
                "Plug-in failed to compile:\n" + string.Join("\n", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
        return stream.ToArray();
    }

    /// <summary>Collectible context that shares Huml.Net (and everything else) with the default context.</summary>
    private sealed class PluginLoadContext() : AssemblyLoadContext("huml-plugin", isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName assemblyName) => null;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Context, string Output, string Shape) RunPluginRoundTrip()
    {
        var alc = new PluginLoadContext();
        var assembly = alc.LoadFromStream(new MemoryStream(PluginImage.Value));
        var settingsType = assembly.GetType("Plugin.Settings", throwOnError: true)!;

        // Reflection path through the process-wide default options (whose converter cache lives forever).
        var settings = HumlSerializer.Deserialize(PluginDocument, settingsType, HumlOptions.Default)!;
        var output = HumlSerializer.Serialize(settings, settingsType, HumlOptions.Default);
        var reread = HumlSerializer.Deserialize(output, settingsType, HumlOptions.Default)!;
        var shape = settingsType.GetProperty("Shape")!.GetValue(reread)!.GetType().Name;

        // Untyped object values carrying plug-in instances go through the runtime-type paths too.
        HumlSerializer.Serialize(new Dictionary<string, object?> { ["s"] = settings }, HumlOptions.Default);

        alc.Unload();
        return (new WeakReference(alc), output, shape);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Context, string Output) RunHostTypeWithPluginPolicy()
    {
        var alc = new PluginLoadContext();
        var assembly = alc.LoadFromStream(new MemoryStream(PluginImage.Value));
        var policy = (HumlNamingPolicy)Activator.CreateInstance(assembly.GetType("Plugin.UpperCasePolicy", throwOnError: true)!)!;
        var options = new HumlOptions { PropertyNamingPolicy = policy };

        var output = HumlSerializer.Serialize(new HostDto { Title = "x", Colour = HostColour.Bold }, options);
        HumlSerializer.Deserialize<HostDto>(output, options);

        alc.Unload();
        return (new WeakReference(alc), output);
    }

    private static bool IsCollected(WeakReference reference)
    {
        for (int i = 0; i < 20 && reference.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        return !reference.IsAlive;
    }

    [Fact]
    public void Plugin_types_used_for_round_trip_do_not_keep_the_load_context_alive()
    {
        var (context, output, shape) = RunPluginRoundTrip();

        // The scenario really exercised enums, collections, polymorphism and a converter.
        output.Should().Contain("Badge: \"Red\"")
            .And.Contain("kind: \"circle\"")
            .And.Contain("Tag: \"t1\"")
            .And.Contain("Maybe: \"Green\"");
        shape.Should().Be("Circle");

        IsCollected(context).Should().BeTrue(
            "no Huml.Net cache may hold a strong reference to a type from a collectible AssemblyLoadContext");
    }

    [Fact]
    public void Plugin_naming_policy_applied_to_host_type_does_not_keep_the_load_context_alive()
    {
        var (context, output) = RunHostTypeWithPluginPolicy();

        output.Should().Contain("TITLE: \"x\"").And.Contain("COLOUR: \"BOLD\"");

        IsCollected(context).Should().BeTrue(
            "a naming policy from a collectible context must not be rooted by the (type, policy) caches");
    }
}
