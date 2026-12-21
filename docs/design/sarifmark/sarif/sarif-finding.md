### SarifFinding

![Sarif Structure](SarifView.svg)

#### Purpose

`SarifFinding` is an immutable record that represents a single static analysis finding
extracted from a SARIF file. It carries the minimum set of fields needed to identify,
describe, and locate a finding in a generated markdown report.

#### Data Model

**RuleId**: `string` — The rule identifier for the finding, e.g. `"CA1234"`. Always
present; sourced from the SARIF result's `ruleId` property.

**Level**: `string` — The severity level of the finding; one of `"error"`, `"warning"`,
or `"note"`. Always present; sourced from the SARIF result's `level` property.

**Message**: `string` — Descriptive message text for the finding. Always present; sourced
from the SARIF result's `message.text` property.

**Uri**: `string?` — File URI where the finding was located; `null` when the SARIF result
contains no location data. Sourced from the first element of the result's `locations` array.

**StartLine**: `int?` — Starting line number within the file; `null` when the SARIF result
contains no physical location data. `Uri` and `StartLine` are both nullable because the
SARIF specification does not require location data for every result.

**RelatedLocations**: `IReadOnlyList<SarifFinding.RelatedLocation>` — The entries of the result's `relatedLocations`
array that can be the target of an embedded message link, in file order. Each `RelatedLocation` is an immutable nested
record of `Id` (`int`, non-negative), `Uri` (`string?`) and `StartLine` (`int?`), taken from the entry's `id` and
physical location. Empty when the result has none; a shared empty list is used so that findings without related
locations remain equal under record equality. `SarifFinding` overrides `Equals` and `GetHashCode` so that
`RelatedLocations` is compared element by element (its elements are records and compare by value) and hashed
accordingly; every other member is compared as before. This is deliberate: the compiler-generated equality would compare
the list by reference and make two findings parsed from the same content unequal. The related locations are not ignored,
because they change how the message is rendered, so findings that differ in them are different findings. Findings
without related locations therefore compare and hash exactly as they did before related locations existed. An empty or
null list passed to the constructor is normalized to the shared empty list. Embedded links of the form `[text](n)` in
`Message` (SARIF 2.1.0 §3.11.6) refer to the entry whose `Id` is `n`; `SarifRun` resolves them when the report is
written. `Message` itself always holds the text exactly as it appears in the SARIF file.

#### Key Methods

N/A - `SarifFinding` is a record class with no public instance methods beyond the
auto-generated equality members. All construction is performed through the `internal`
constructor by `SarifResults.ParseResults`.

#### Error Handling

`SarifFinding` performs no validation in its constructor; all field validation is the
responsibility of `SarifResults.ParseResults`, which constructs `SarifFinding` instances
only after verifying the relevant JSON properties are present.

The internal constructor is not called directly by external consumers; the project file
includes `<InternalsVisibleTo Include="DemaConsulting.SarifMark.Tests" />` to allow the
test assembly to construct instances directly for unit testing.

#### Dependencies

N/A - `SarifFinding` has no dependencies on other units, subsystems, or OTS items.

#### Callers

- **SarifResults** — constructs `SarifFinding` instances inside `ParseResults` during the
  SARIF file parsing pipeline.
