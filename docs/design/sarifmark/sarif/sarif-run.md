### SarifRun

![Sarif Structure](SarifView.svg)

#### Purpose

`SarifRun` is an immutable record that represents all results extracted from a single run
within a SARIF file. It holds the tool metadata and the parsed list of findings, and
provides the `ToMarkdown` method for generating a per-run markdown report.

#### Data Model

**ToolName**: `string` — Name of the analysis tool sourced from `tool.driver.name`; defaults
to `"Unknown"` if the property is absent.

**ToolVersion**: `string` — Version of the analysis tool; resolved in priority order from
`tool.driver.version`, then `tool.driver.semanticVersion`, then
`tool.driver.dottedQuadFileVersion`; defaults to `"Unknown"` if none of the three fields
is present.

**Results**: `IReadOnlyList<SarifFinding>` — The collection of non-suppressed analysis
findings for this run. Suppressed results (those with a non-empty `suppressions` array) are
excluded during parsing.

**ResultCount**: `int` — Derived count; equals `Results.Count`.

**FileCount**: `int` — Number of files analyzed in this run; derived from the length of the
`artifacts` array in the run element; `0` when the array is absent.

**HasIssues**: `bool` — Derived; `true` when `ResultCount` is greater than `0`.

#### Key Methods

**ToMarkdown**: Generates a markdown string for this run's results.

- *Parameters*: `int depth` — heading depth (1–6); `string? heading` — optional custom
  heading text (default: `null`, which produces `"[ToolName] Analysis"`)
- *Returns*: `string` — UTF-8 markdown content
- *Preconditions*: `depth` must be between 1 and 6 inclusive.
- *Postconditions*: Returns a non-null string containing the heading, tool attribution,
  file count, issue count summary, and one line per finding.

`ToMarkdown` calls `AppendHeader` to emit the main heading and tool/file lines, then calls
`AppendIssuesSection` to emit the issues sub-heading at `depth + 1` (capped at 6),
the count summary from `FormatFoundText`, and one formatted line per result from
`FormatLocation` and `FormatMessage`. Each result line ends with a trailing two-space markdown
hard line break.

**FormatMessage**: Renders a finding's message as Markdown that cannot contain a broken link.

- *Parameters*: `SarifFinding finding` — the finding whose `Message` and `RelatedLocations` are used
- *Returns*: `string` — the Markdown-safe message text

SARIF 2.1.0 §3.11.6 lets message text embed links written `[text](destination)`, where the
destination is a non-negative integer naming a related location of the result, or a URI.
Writing the message verbatim would leave an integer destination as a Markdown link to a
target that does not exist, which renderers show as a dead link and strict link checkers (for
example PrintMark `--strict`, PM0006) reject. `FormatMessage` scans the message once and
handles each construct as follows:

- `[text](n)` where `n` names a related location with a file: `text (location)`, where `location` is
  `FormatLocation` of that related location, for example `text (src/A.cs(142))`; plain text, never a link.
- `[text](n)` where `n` names no usable related location (unknown id, no file, or too large for an integer):
  `text` only.
- `[](n)` with a matching location: `location` only.
- `[text](URI)` with an absolute `http`, `https`, `ftp` or `mailto` URI without whitespace: a real Markdown link
  `[text](URI)`, with `(`, `)`, `<`, `>`, `[`, `]`, `\` and `"` in the URI percent-encoded so it cannot end or
  corrupt the link.
- `[text](URI)` with any other URI (relative, fragment-only, `sarif:`, or a scheme such as `javascript:`):
  `text (`, the URI in a code span, then `)`, for example ``text (`docs/notes.md`)``.
- `[text]()`: `text` only.
- `\[` or `\]` anywhere: a literal bracket, never part of a link.
- Any other `[` or `]`: a literal bracket.

*Why a relative URI is not a link.* A relative URI is resolved against the base of whatever
document later contains the report, not against the analyzed repository, so the link would
almost always point at a missing target — exactly the defect being fixed. Dropping the URI
would lose information the producer supplied; the URI in a code span keeps it, is visibly
inert, and cannot be mistaken for a working link. The same rendering is used for absolute
URIs with a scheme that must not become clickable (for example `javascript:` or `data:`),
because SARIF messages come from tools whose output is not trusted (SARIF 2.1.0 §3.11.4.2).
A `!` directly before a kept absolute link would turn it into an image, which a renderer fetches.
`EscapeTrailingBang` therefore adds a backslash before the `!` — but only when the number of
consecutive backslashes already before it is even, since an odd count (for example a message
that already contains `\!`) has escaped it already and one more backslash would cancel that.

*Markdown escaping.* The repository previously wrote message text verbatim and had no
escaping. The only Markdown construct in message text that can produce a broken link is a
square bracket, so all text outside a kept link has `[` and `]` written as `\[` and `\]`. This
renders as the same text but cannot form a link or reference, whether the bracket came from a
SARIF `\[` escape or was written bare (for example `array[i]`). Markdown reads backslashes in
pairs, so a bracket escape only works when an odd number of backslashes precedes the bracket: a
run of literal backslashes that ends at a bracket, or at the end of text that is followed by a
bracket or closing parenthesis (as when a related location is shown in parentheses), is doubled
as a whole, which keeps the count before the escaped bracket odd. Backslashes in link text
decoded from SARIF escapes are always doubled; all other characters,
including other backslashes, `*`, `_`, `<` and `{0}`, are written exactly as before. Text
containing no square brackets is therefore byte-for-byte unchanged. Raw HTML and
other Markdown syntax are not modified: SARIF producers must not emit them (§3.11.4.2) and they
cannot produce the numeric-target defect.

*Parsing rules.* Within link text, `\\`, `\[` and `\]` are escapes (§3.11.6) and an unescaped
`[` disqualifies the link, so the bracket is treated as literal and scanning resumes after it
(an inner link is then still found). Outside link text only `\[` and `\]` are escapes; a lone
backslash is a literal backslash, as §3.11.6 permits. The destination ends at the parenthesis
that balances its opening one, so URIs containing balanced parentheses are accepted. A `[`
that does not begin a well-formed link is literal text.

Related locations are searched by `id` as parsed by `SarifResults`; links to `id` values in a
result's own `locations` array, or to other parts of the SARIF log, are not resolved and are
reduced to their text like any unknown id.

**FormatLocation**: Formats the location prefix for a single finding line.

- *Parameters*: `string? uri` — file URI; `int? startLine` — start line
- *Returns*: `string` — location string for insertion into the report

When `uri` is null, empty, or whitespace, returns `"(no location)"`. When `uri` is set and
`startLine` is null, returns `uri`. When both are set, returns `"uri(startLine)"`.

**FormatFoundText**: Produces a grammatically correct issues summary.

- *Parameters*: `int count` — number of findings; `string singularNoun` — noun in singular form
- *Returns*: `string` — `"Found no {noun}s"`, `"Found 1 {noun}"`, or `"Found {count} {noun}s"`

#### Error Handling

`ToMarkdown` throws `ArgumentOutOfRangeException` when `depth` is less than 1 or greater
than 6. The internal constructor performs no validation; all field validation is the
responsibility of `SarifResults.Read`, which constructs `SarifRun` instances only after
verifying the JSON structure.

The project file includes `<InternalsVisibleTo Include="DemaConsulting.SarifMark.Tests" />`
to allow the test assembly to construct instances directly for unit testing.

#### Dependencies

- **SarifFinding** — the `Results` collection holds `SarifFinding` instances produced by
  `SarifResults.ParseResults`.

#### Callers

- **SarifResults** — constructs `SarifRun` instances inside `Read` during per-run processing,
  and delegates to `SarifRun.ToMarkdown` from `SarifResults.ToMarkdown`.
