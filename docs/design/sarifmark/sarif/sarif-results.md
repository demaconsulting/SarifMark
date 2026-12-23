### SarifResults

![Sarif Structure](SarifView.svg)

#### Purpose

`SarifResults` is the primary record for working with SARIF file content. It holds the
collection of parsed runs and exposes the static `Read` factory method for loading a
SARIF 2.1.0 file, and the `ToMarkdown` method for generating the complete markdown report.

#### Data Model

**Runs**: `IReadOnlyList<SarifRun>` — The collection of all parsed runs from the SARIF
file. At least one element is guaranteed after a successful `Read` call (an empty `runs`
array in the SARIF file causes `InvalidOperationException`).

**HasIssues**: `bool` — Derived; `true` if any run in `Runs` has `HasIssues` equal to
`true`. Used by `Program.ProcessSarifAnalysis` to evaluate the `--enforce` flag.

**Warnings**: `IReadOnlyList<string>` — Warnings found while reading, in the order they were
found; empty when there are none. Each entry is a complete sentence without a `Warning:`
prefix, for example `SARIF version '2.0.0' is not 2.1.0; the report may be incomplete.`
The Sarif subsystem has no dependency on the Cli subsystem, so it returns warnings as data and
`Program` decides how to show them.

#### Key Methods

**Read**: Parses a SARIF 2.1.0 file and returns an immutable `SarifResults` record.

- *Parameters*: `string filePath` — path to the SARIF file
- *Returns*: `SarifResults` — fully populated record graph
- *Preconditions*: `filePath` is non-null, non-empty, and non-whitespace; the file exists.
- *Postconditions*: Returns a `SarifResults` containing at least one `SarifRun`, each
  containing zero or more non-suppressed `SarifFinding` records.

`Read` validates the path, reads the file with `File.ReadAllText`, parses it with
`JsonDocument.Parse` (translating `JsonException` to `InvalidOperationException`), calls
`ValidateSarifStructure` to verify `version` and `runs`, calls `CheckVersion` to collect a
warning when the version is not 2.1.0, then processes each run element through
`ExtractToolInformation`, `ParseResults`, and `ExtractFileCount`.

**ToMarkdown**: Generates a markdown string from all loaded results.

- *Parameters*: `int depth` — heading depth (1–6); `string? heading` — optional custom heading
- *Returns*: `string` — UTF-8 markdown content
- *Preconditions*: `depth` must be between 1 and 6 inclusive.
- *Postconditions*: Returns a non-null string; for single-run files identical to
  `Runs[0].ToMarkdown`; for multi-run files, concatenates indexed run reports.

For single-run files, delegates directly to `Runs[0].ToMarkdown(depth, heading)`. For
multi-run files, emits indexed headings (`"[ToolName] Analysis (#1)"`, built from
`SarifRun.DefaultHeading` so the tool name is escaped exactly as in a single-run report) and
concatenates all run reports. When a custom heading is provided for a multi-run file, the heading format
becomes `"{customHeading} (#N)"` — consistent with the default multi-run format `"[ToolName] Analysis (#N)"`.
This ensures the custom heading prefix is preserved while the run index suffix still distinguishes
each run. The custom heading is the caller's own text and is written as supplied, not escaped.

**ValidateSarifStructure**: Verifies the root JSON element and returns the runs array.

- Throws `InvalidOperationException` if `version` is absent.
- Throws `InvalidOperationException` if `runs` is absent or empty.
- Returns the `runs` JSON array element for iteration.

**CheckVersion**: Checks the declared SARIF version and describes a mismatch as a warning.

- *Parameters*: `JsonElement root` — the root element, already checked to have `version`
- *Returns*: `string?` — `null` when `version` is the JSON string `2.1.0` (ordinal
  comparison); otherwise `SARIF version 'V' is not 2.1.0; the report may be incomplete.`,
  where `V` is the string value, or the raw JSON text when `version` is not a string (for
  example `2` or `null`), with each control character in `V` replaced by its `\uXXXX` escape.

The warning is written to the console, and `V` comes from the file, so each control character
in it (`char.IsControl`, such as the escape character that starts a terminal escape sequence) is
shown as `\u` and four uppercase hexadecimal digits, for example `\u001B`. This keeps the value
identifiable, stays plain ASCII on every console, and matches how the character is written in
SARIF JSON; terminal escape sequences in the file cannot reach the console through the warning.

SarifMark is written for SARIF 2.1.0 (`SupportedVersion`). Other versions are read anyway,
because the properties SarifMark uses are largely unchanged, so a mismatch is a warning rather
than an error. A missing `version`, a missing or empty `runs` array, and a missing
`tool.driver` remain errors.

**ExtractToolInformation** and **ExtractToolVersion**: Extract tool name and version.

`ExtractToolInformation` navigates from the run element to `tool.driver`, throwing
`InvalidOperationException` if either `tool` or `driver` is absent. `ExtractToolVersion`
checks `version`, `semanticVersion`, and `dottedQuadFileVersion` in priority order,
returning the first non-null non-whitespace value or `"Unknown"`.

**ParseResults**: Iterates the `results` array, filters suppressed entries, and
constructs `SarifFinding` records.

If the `results` array is absent or not an array, returns an empty list. For each
element, `IsSuppressed` checks for a non-empty `suppressions` array; suppressed entries
are skipped.

**ParseRelatedLocations**: Collects the related locations a message can link to.

- *Parameters*: `JsonElement resultElement` — the result JSON element
- *Returns*: `List<SarifFinding.RelatedLocation>` — in file order; empty when the result has
  no `relatedLocations` array

Each `relatedLocations` entry becomes a `RelatedLocation` only if it is an object with a
non-negative integer `id` (SARIF 2.1.0 §3.11.6 forbids negative link targets, and an entry
without an `id` cannot be named by a link). When an `id` repeats, the first entry wins so a
malformed file resolves deterministically. The `Uri` and `StartLine` come from the entry's
`physicalLocation` through the same `ParseUri` and `ParseStartLine` helpers used for the
result's own location, so related locations are described exactly like result locations.

**ExtractFileCount**: Returns the length of the `artifacts` array in the run element; `0`
when the array is absent or not an array.

**Exclude**: Removes findings whose `Uri` matches a user-supplied glob pattern.

- *Parameters*: `IReadOnlyList<string>? globPatterns` — glob patterns to match against each
  finding's `Uri`
- *Returns*: `SarifResults` — a new instance with matching findings removed from every run
- *Preconditions*: None.
- *Postconditions*: Returns `this` unchanged when `globPatterns` is null or empty. Otherwise
  returns a new `SarifResults` in which each `SarifRun` retains only findings whose `Uri` is
  `null`, or whose `Uri` does not match any supplied pattern. Each new `SarifRun` preserves
  the original `ToolName`, `ToolVersion`, and `FileCount`, and the new `SarifResults` keeps
  the original `Warnings`.

`Exclude` builds a single `Microsoft.Extensions.FileSystemGlobbing.Matcher`, registering one
`AddInclude` call per supplied pattern. For each run, it filters `Results` by testing each
non-null `Uri` individually against the matcher using a fixed search root of `"/"` (chosen
because it was found to consistently match relative paths, `file://` URIs, and both Unix and
Windows absolute paths — the no-root overload instead resolves relative to the current
working directory and silently fails to match absolute paths outside it). Findings with a
`null` `Uri` are always retained and never passed to the matcher. Each filtered run is
reconstructed via the internal `SarifRun` constructor, preserving `ToolName`, `ToolVersion`,
and `FileCount` from the original run.

#### Error Handling

`Read` throws `ArgumentException` when `filePath` is null, empty, or whitespace.
`FileNotFoundException` is thrown when the file does not exist. `InvalidOperationException`
is thrown for JSON parse failures (translated from `JsonException`) and for structural
violations (missing `version`, missing or empty `runs`, missing `tool` or `driver`). A
`version` other than `2.1.0` is not an error: it adds an entry to `Warnings` and the file is
read normally.

`ToMarkdown` throws `ArgumentOutOfRangeException` when `depth` is outside `[1, 6]`.

`Exclude` does not throw for malformed glob patterns; `Matcher.AddInclude` does not validate
pattern syntax and a pattern that matches nothing simply excludes no findings.

The project file includes `<InternalsVisibleTo Include="DemaConsulting.SarifMark.Tests" />`
to allow the test assembly to construct instances directly for unit testing.

#### Dependencies

- **SarifRun** — each element of `Runs` is a `SarifRun` instance produced during `Read`.
- **SarifFinding** — each run's results contain `SarifFinding` instances.
- **System.Text.Json** — `JsonDocument.Parse` is used for all JSON parsing.
- **Microsoft.Extensions.FileSystemGlobbing** — `Matcher` is used by `Exclude` to match
  finding `Uri` values against glob patterns — see *FileSystemGlobbing Integration Design*.

#### Callers

- **Program** — calls `SarifResults.Read(context.SarifFile)`,
  `sarifResults.Exclude(context.ExcludeGlobs)` (when `ExcludeGlobs` is non-empty), and
  `sarifResults.ToMarkdown(depth, heading)` from `ProcessSarifAnalysis`.
- **Validation** — calls `SarifResults.Read` indirectly via `Program.Run` during
  self-validation tests.
