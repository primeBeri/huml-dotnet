# Read & write numbers as strings

By default Huml.Net is **strict**: numeric targets accept only HUML number scalars, and numbers
serialise as bare numbers. `HumlNumberHandling` opts into the quoted-string behaviours that
`System.Text.Json`'s `JsonNumberHandling` provides.

## The modes

`HumlNumberHandling` is a `[Flags]` enum, so the read and write opt-ins can be combined:

| Value                    | Effect |
| ------------------------ | ------ |
| `Strict` (default, `0`)  | Numbers only on read; bare numbers on write. |
| `AllowReadingFromString` | A quoted string scalar (`"42"`) is coerced to a numeric target during deserialisation. |
| `WriteAsString`          | Finite numeric values are emitted as quoted strings during serialisation. |

`NaN`, `+inf`, and `-inf` are **never** quoted, regardless of mode.

## Integer targets need integer literals

An integer property (`int`, `long`, `short`, `byte`, `sbyte`, `uint`, `ulong`, `ushort`, or
their nullable forms) accepts only an integer literal: decimal, hex, octal or binary, such as
`42` or `0xFF`. A float literal, meaning anything with a decimal point or an exponent, throws
`HumlDeserializeException`. **This includes whole-valued floats** such as `1.0`, `1e3` and
`-0.0`, matching `System.Text.Json`:

```text
port: 8080.0   →  [line 1, col 6] Key 'port': Cannot convert 8080.0 to 'Int32'. Integer types need an integer literal, without a decimal point or exponent.
```

Values are never rounded or truncated, so a document can't silently load a different number
from the one it contains. The same rule applies to properties, constructor parameters,
collection elements and dictionary values, on both the reflection and source-generated paths.
Quoted values behave the same way under `AllowReadingFromString`: `"42"` reads into an `int`,
but `"1.5"` and `"1.0"` do not. `float`, `double` and `decimal` targets accept both integer and
float literals.

## Global default

Set `HumlOptions.NumberHandling` to apply a mode to every numeric property:

```csharp
using Huml.Net.Versioning;

var options = new HumlOptions
{
    NumberHandling = HumlNumberHandling.AllowReadingFromString | HumlNumberHandling.WriteAsString,
};

var dto = HumlSerializer.Deserialize<Measurement>("""
    %HUML v0.2.0
    Value: "12.5"
    """, options);
// dto.Value == 12.5  (quoted string coerced because AllowReadingFromString is set)

string huml = HumlSerializer.Serialize(dto, options);
// Value: "12.5"      (quoted because WriteAsString is set)
```

## Per-member override

`[HumlNumberHandling]` overrides the global option for a single property or a whole type, and
takes precedence over `HumlOptions.NumberHandling`:

```csharp
using Huml.Net.Serialization;
using Huml.Net.Versioning;

public class Measurement
{
    [HumlNumberHandling(HumlNumberHandling.WriteAsString)]
    public double Value { get; set; }

    // Uses the global HumlOptions.NumberHandling.
    public int Samples { get; set; }
}
```

## Notes

- The flags compose: `AllowReadingFromString` affects only the read direction, `WriteAsString`
  only the write direction. Combine them for symmetric quoted round-trips.
- `AllowReadingFromString` coerces; it does not change which CLR types are valid targets — a
  non-numeric quoted string still throws `HumlDeserializeException`.

## See also

- [Options reference](options-reference.md) — the `NumberHandling` option.
- [Attributes reference](attributes-reference.md) — `[HumlNumberHandling]`.
- [Custom converters](custom-converters.md) — for number formats beyond these modes.
