# Date and Time

Huml.Net serialises and deserialises `DateTime`, `DateTimeOffset`, `TimeSpan`, `DateOnly`,
and `TimeOnly` natively as quoted ISO-8601 / canonical strings. No custom converter is required.

## Supported Types

| Type              | Format             | Example                               | Availability     |
| ----------------- | ------------------ | ------------------------------------- | ---------------- |
| `DateTime`        | `"O"`              | `"2026-05-19T14:30:00.0000000"`       | All TFMs         |
| `DateTimeOffset`  | `"O"`              | `"2026-05-19T14:30:00.0000000+01:00"` | All TFMs         |
| `TimeSpan`        | `"c"`              | `"1.02:03:04"`                        | All TFMs         |
| `DateOnly`        | `yyyy-MM-dd`       | `"2026-05-19"`                        | .NET 6 and later |
| `TimeOnly`        | `HH:mm:ss.FFFFFFF` | `"14:30:00"`                          | .NET 6 and later |

All five types serialise as quoted HUML string scalars and deserialise back with full fidelity.

## Accepted input forms

The serialiser always writes the round-trip formats above. When **reading**, each type also
accepts the ISO 8601 forms people write by hand, so a config author can write
`"2026-12-10T10:00:00Z"` instead of seven fractional digits. Reading is culture-invariant:
locale forms such as `"10/12/2026"` or `"10 December 2026"` are rejected, never guessed.

| Type             | Accepted when reading                                                                 | Examples                                                                 |
| ---------------- | ------------------------------------------------------------------------------------- | ------------------------------------------------------------------------ |
| `DateTime`       | `yyyy-MM-ddTHH:mm[:ss[.fffffff]]`, optionally followed by `Z` or `±hh:mm`; `yyyy-MM-dd` | `"2026-12-10T10:00:00Z"`, `"2026-12-10T10:00"`, `"2026-12-10"`           |
| `DateTimeOffset` | `yyyy-MM-ddTHH:mm[:ss[.fffffff]]` followed by `Z` or `±hh:mm`                          | `"2026-12-10T10:00:00Z"`, `"2026-12-10T11:00:00.5+01:00"`                |
| `TimeSpan`       | `[-][d.]hh:mm:ss[.fffffff]` (`"c"`) or `[-][d:]h:mm:ss[.fffffff]` (`"g"`)               | `"1.02:03:04"`, `"02:03:04"`, `"00:00:01.5"`                             |
| `DateOnly`       | `yyyy-MM-dd`                                                                          | `"2026-12-10"`                                                           |
| `TimeOnly`       | `HH:mm` or `HH:mm:ss[.fffffff]` (24-hour)                                             | `"10:00"`, `"10:00:30.5"`                                                |

Fractional seconds take 1–7 digits. A `DateTime` keeps the kind the text implies: `Z` gives
`DateTimeKind.Utc`, no designator gives `Unspecified`, and an offset converts to local time
(the same as the `"O"` round-trip reading). A `DateTimeOffset` **must** carry `Z` or an
offset: reading one without would silently stamp the machine's local offset on it, so the
same file would mean different instants on different machines.

A value that matches none of the forms throws `HumlDeserializeException`. The message names
the key, the line, the value (see [Error Handling](error-handling.md#conversion-errors-name-the-value)),
and the accepted forms. `DateOnly` reports its accepted form the same way.

## Usage

```csharp
using Huml.Net;

public class Event
{
    public string Name { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public TimeSpan Duration { get; set; }
}

var ev = HumlSerializer.Deserialize<Event>("""
    %HUML v0.2.0
    Name: "conference"
    OccurredAt: "2026-05-19T09:00:00.0000000"
    Duration: "0.08:00:00"
    """);
// ev.OccurredAt == new DateTime(2026, 5, 19, 9, 0, 0)
// ev.Duration   == TimeSpan.FromHours(8)
```

## DateOnly and TimeOnly

`DateOnly` and `TimeOnly` are available on .NET 6 and later only. These types do not exist
on `netstandard2.1`. If your project targets `netstandard2.1`, use `DateTime` or a custom
converter instead.

```csharp
using Huml.Net;

public class Schedule
{
    public DateOnly Date { get; set; }
    public TimeOnly StartsAt { get; set; }
}

var schedule = HumlSerializer.Deserialize<Schedule>("""
    %HUML v0.2.0
    Date: "2026-05-19"
    StartsAt: "09:30:00"
    """);
// schedule.Date     == new DateOnly(2026, 5, 19)
// schedule.StartsAt == new TimeOnly(9, 30)
```

## Compatibility

| Type             | netstandard2.1 | .NET 8 | .NET 9 | .NET 10 |
| ---------------- | -------------- | ------ | ------ | ------- |
| `DateTime`       | Yes            | Yes    | Yes    | Yes     |
| `DateTimeOffset` | Yes            | Yes    | Yes    | Yes     |
| `TimeSpan`       | Yes            | Yes    | Yes    | Yes     |
| `DateOnly`       | No             | Yes    | Yes    | Yes     |
| `TimeOnly`       | No             | Yes    | Yes    | Yes     |

## Guid, Uri and Version

`Guid`, `Uri` and `Version` are also written as quoted strings and read back without a custom
converter (since 0.2.0-rc.2):

| Type      | Written as                       | Read from                                                                 |
| --------- | -------------------------------- | ------------------------------------------------------------------------- |
| `Guid`    | `"D"` format, lower case         | Any form `Guid.Parse` accepts (`D`, `N`, `B`, `P`; any case)              |
| `Uri`     | `OriginalString`                 | Absolute or relative (`UriKind.RelativeOrAbsolute`)                       |
| `Version` | `Version.ToString()`             | Two to four numeric components (`"1.2"`, `"1.2.3"`, `"1.2.3.4"`)          |

Nullable `Guid?` works the same way, and all three work as collection elements and dictionary
values. A malformed value throws `HumlDeserializeException` naming the key, the line and the
target type. A converter registered for one of these types still takes precedence.

## Migration Note

Prior to 0.2.0-alpha.2, all five types fell through to the POCO reflection path. `DateTime`
and `DateTimeOffset` produced incorrect output and `DateOnly`/`TimeOnly` would throw
`InvalidCastException` during deserialisation. Any custom converter previously used to work
around this can be removed.

## See also

- [Write a custom converter](custom-converters.md) — for non-default date/time formats.
- [Handle errors](error-handling.md) — what a malformed date scalar throws.
