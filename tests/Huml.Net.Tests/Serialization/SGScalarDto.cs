namespace Huml.Net.Tests.Serialization;

/// <summary>
/// Source-generation parity DTO for the string-backed, special-float, unsigned and date scalars
/// fixed for GitHub issues #54–#57.
/// </summary>
public sealed class SGScalarDto
{
    public Guid Id { get; set; }
    public Uri? Link { get; set; }
    public Version? Ver { get; set; }
    public ulong Big { get; set; }
    public DateTimeOffset At { get; set; }
    public object? Any { get; set; }
}
