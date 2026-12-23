## Sarif

![Sarif Structure](SarifView.svg)

The `Sarif` subsystem is responsible for reading SARIF 2.1.0 files and generating
markdown reports from the extracted results. It provides the core analysis capability
of SarifMark through a three-record immutable pipeline.

### Overview

The `Sarif` subsystem processes a SARIF file through a validated JSON parsing pipeline
and produces an immutable record graph from which a markdown report can be generated.
It has no dependency on the `Cli` subsystem and contains no mutable state. The subsystem
contains three units:

- **SarifFinding**: an immutable record representing a single analysis finding (rule ID,
  severity, message, optional location, and the related locations that embedded message links
  refer to).
- **SarifRun**: an immutable record representing all results from a single tool run,
  plus a `ToMarkdown` method for generating a per-run report.
- **SarifResults**: the root record holding all runs from a SARIF file, providing
  the `Read` static factory method and the `ToMarkdown` method for multi-run aggregation.

### Interfaces

**SarifResults.Read**: Parses a SARIF 2.1.0 file and returns an immutable record graph.

- *Type*: In-process .NET static method
- *Role*: Provider
- *Contract*: Accepts `string filePath`; validates the path, reads and parses the JSON,
  validates SARIF structure, and returns a `SarifResults` record containing one or more
  `SarifRun` records, each containing zero or more `SarifFinding` records.
- *Constraints*: `filePath` must be non-null, non-empty, and refer to an existing file.
  The file must be valid JSON with a `version` property, a non-empty `runs` array, and a
  `tool.driver` in each run. Violations produce `ArgumentException`, `FileNotFoundException`,
  or `InvalidOperationException`. A `version` other than `2.1.0` is read normally and
  reported in `SarifResults.Warnings`.

**SarifResults.Warnings**: Warnings found while reading the file.

- *Type*: In-process .NET instance property
- *Role*: Provider
- *Contract*: Returns the warnings in the order they were found, each a complete sentence
  without a `Warning:` prefix; empty when there are none. Kept by `Exclude`.
- *Constraints*: None. The subsystem does not print warnings; the caller decides how to show
  them, which keeps the subsystem free of any dependency on `Cli`.

**SarifResults.ToMarkdown**: Generates a markdown string from the loaded results.

- *Type*: In-process .NET instance method
- *Role*: Provider
- *Contract*: Accepts `int depth` (1–6) and optional `string? heading`; returns a
  UTF-8 markdown string. For single-run files, delegates to `SarifRun.ToMarkdown`.
  For multi-run files, concatenates indexed run reports. All text taken from the SARIF
  file is escaped so that it renders as written; the custom heading is written as supplied.
- *Constraints*: `depth` must be between 1 and 6 inclusive; violations throw
  `ArgumentOutOfRangeException`.

**SarifResults.HasIssues**: Aggregated indicator of whether any findings were found.

- *Type*: In-process .NET instance property
- *Role*: Provider
- *Contract*: Returns `true` if any run contains at least one result.
- *Constraints*: None.

**SarifResults.Exclude**: Removes findings whose `Uri` matches a user-supplied glob pattern.

- *Type*: In-process .NET instance method
- *Role*: Provider
- *Contract*: Accepts `IReadOnlyList<string>? globPatterns`; returns a new `SarifResults`
  with matching findings removed from every run. Findings with a `null` `Uri` are always
  retained. Returns the same instance unchanged when `globPatterns` is null or empty.
- *Constraints*: None; malformed patterns simply match nothing.

### Design

The SARIF reading and reporting pipeline flows through the three units in sequence:

1. `Program.ProcessSarifAnalysis` calls `SarifResults.Read(context.SarifFile)`.
2. `SarifResults.Read` validates the file path, reads the file content, and delegates
   to `JsonDocument.Parse` for JSON parsing (any `JsonException` is translated to
   `InvalidOperationException`).
3. `ValidateSarifStructure` verifies the presence of `version` and a non-empty `runs`
   array, returning the runs JSON element. `CheckVersion` then adds a warning to
   `Warnings` when `version` is not the string `2.1.0`; the file is still read.
4. For each run element, `ExtractToolInformation`, `ParseResults`, and `ExtractFileCount`
   produce a `SarifRun` record. `ParseResults` uses `IsSuppressed` to filter suppressed
   results before constructing `SarifFinding` records, each carrying the identifiable
   `relatedLocations` of its result.
5. The completed `SarifResults` record is returned to `Program`.
6. If `--exclude` glob patterns were supplied, `Program` calls `SarifResults.Exclude` to
   remove matching findings from every run before enforcement or report generation.
7. `Program` calls `SarifResults.ToMarkdown` when `--report` is specified; the markdown
   string is written to disk with `File.WriteAllText`. While the report is generated,
   `SarifRun.FormatMessage` rewrites links embedded in message text (`[text](n)`, SARIF 2.1.0
   §3.11.6) so the report never contains a Markdown link to a nonexistent target: an integer
   target is resolved to the related location it names (shown as plain text in the report's own
   location format), and URI targets are kept as links only when absolute and web-style. All
   text taken from the SARIF file (tool name and version, locations, levels, rule IDs, messages,
   and link text) is escaped by `SarifRun.EscapeMarkdown` so that it renders as written, with
   each line break written as a space — see *SarifRun* design.
