using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using AwesomeAssertions;
using Xunit;

namespace Huml.Net.Tests;

/// <summary>
/// The trimming/AOT warnings that callers see must describe what exists today, not promise a
/// future API (RadKit rc.3 feedback, TASK-043).
/// </summary>
public sealed class AotWarningTextTests
{
    public static TheoryData<string> AnnotatedMethods() =>
        new(typeof(HumlSerializer).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(m => m.GetCustomAttribute<RequiresUnreferencedCodeAttribute>() is not null)
            .Select(m => m.ToString()!)
            .Distinct());

    [Theory]
    [MemberData(nameof(AnnotatedMethods))]
    public void Warning_text_does_not_promise_a_future_api(string method)
    {
        var info = typeof(HumlSerializer).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(m => string.Equals(m.ToString(), method, StringComparison.Ordinal));

        var unreferenced = info.GetCustomAttribute<RequiresUnreferencedCodeAttribute>()!.Message;
        var dynamicCode = info.GetCustomAttribute<RequiresDynamicCodeAttribute>()!.Message;

        foreach (var message in new[] { unreferenced, dynamicCode })
        {
            message.Should().NotContain("future");
            message.Should().Contain("not supported yet");
            message.Should().Contain("HumlOptions.TypeInfoResolver");
        }
    }
}
