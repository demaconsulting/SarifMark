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

**DefaultHeading**: `string` (internal) — Derived; `"{ToolName} Analysis"` with the tool name
escaped by `EscapeMarkdown`. Used by `ToMarkdown` and by `SarifResults.ToMarkdown` for the
numbered headings of a multi-run report, so every default heading is escaped in one place.

#### Key Methods

**ToMarkdown**: Generates a markdown string for this run's results.

- *Parameters*: `int depth` — heading depth (1–6); `string? heading` — optional custom
  heading text, written as supplied (default: `null`, which produces `DefaultHeading`)
- *Returns*: `string` — UTF-8 markdown content
- *Preconditions*: `depth` must be between 1 and 6 inclusive.
- *Postconditions*: Returns a non-null string containing the heading, tool attribution,
  file count, issue count summary, and one line per finding.

`ToMarkdown` calls `AppendHeader` to emit the main heading and tool/file lines, then calls
`AppendIssuesSection` to emit the issues sub-heading at `depth + 1` (capped at 6),
the count summary from `FormatFoundText`, and one formatted line per result,
`LOCATION: LEVEL \[RULE\] MESSAGE`, from `FormatLocation` (at line start), `EscapeMarkdown`
(level and rule ID), and `FormatMessage`. Each result line ends with a trailing two-space
markdown hard line break.

Every value taken from the SARIF file is escaped: the tool name and version on the
`**Tool:**` line, the tool name in `DefaultHeading`, and each part of a result line. The
brackets around the rule ID are written escaped too, so that no renderer can read `[RULE]` as
a link reference (Pandoc, for example, links `[Issues]` to a heading named Issues). A custom
`heading` is the caller's own text, not SARIF data, so it is written as supplied; this lets
users format their heading with Markdown and keeps existing custom headings unchanged.
SarifMark's own fixed text (`(no location)`, `Found N issues`, `Issues`, `**Files:** N`) is
written as is.

**FormatMessage**: Renders a finding's message as Markdown that cannot contain a broken link.

- *Parameters*: `SarifFinding finding` — the finding whose `Message` and `RelatedLocations` are used
- *Returns*: `string` — the Markdown-safe message text, on a single line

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
  `[text](URI)`, with the text escaped by `EscapeMarkdown` and `(`, `)`, `<`, `>`, `[`, `]`, `\` and `"` in the URI
  percent-encoded so it cannot end or corrupt the link. Each `&` in the URI is written as the `&amp;` entity, not
  percent-encoded: renderers decode entity references in link destinations, so the rendered target is exactly the URI
  (for example `?a=1&b=2` stays `?a=1&b=2`), while `%26` would change the meaning of the URI.
- `[text](URI)` with any other URI (relative, fragment-only, `sarif:`, or a scheme such as `javascript:`):
  `text (`, the URI in a code span, then `)`, for example ``text (`docs/notes.md`)``. The code span uses a fence
  longer than any backtick run in the URI, and its contents are not backslash-escaped, because escapes are not
  processed inside code spans and would be shown literally.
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
Because every `!` from message text is escaped, the output before a kept link can never end in
an unescaped `!`.

*Markdown escaping.* All text written outside a kept link destination or code span (the text
between links, link text, and related locations) goes through `EscapeMarkdown`, so it renders
as written, whether a bracket came from a SARIF `\[` escape or was written bare (for example
`array[i]`), and whether the text contains `IReadOnlyList<Double>`, `__init__.py`, or
`*stars*`. Because every backslash is doubled, a backslash from the SARIF text can never
combine with a following escape or link bracket, so no backslash-parity tracking is needed.

*Parsing rules.* Within link text, `\\`, `\[` and `\]` are escapes (§3.11.6) and an unescaped
`[` disqualifies the link, so the bracket is treated as literal and scanning resumes after it
(an inner link is then still found). Outside link text only `\[` and `\]` are escapes; a lone
backslash is a literal backslash, as §3.11.6 permits. The destination ends at the parenthesis
that balances its opening one, so URIs containing balanced parentheses are accepted. A `[`
that does not begin a well-formed link is literal text.

Related locations are searched by `id` as parsed by `SarifResults`; links to `id` values in a
result's own `locations` array, or to other parts of the SARIF log, are not resolved and are
reduced to their text like any unknown id.

**FormatLocation**: Formats the location of a finding or related location as Markdown.

- *Parameters*: `string? uri` — file URI; `int? startLine` — start line; `bool atLineStart` —
  true when the location begins a result line (default `false`)
- *Returns*: `string` — escaped location string for insertion into the report

When `uri` is null, empty, or whitespace, returns `"(no location)"`. Otherwise the URI is
escaped by `EscapeMarkdown` (with `atLineStart`), and `"(startLine)"` is appended when the
start line is known, for example `\_\_init\_\_.py(3)`.

**EscapeMarkdown**: Escapes SARIF text so that Markdown renderers display it as written (see *Known limitations*).

- *Parameters*: `string text` — plain text; `bool atLineStart` — true when the text begins a
  line of the report (default `false`)
- *Returns*: `string` — escaped Markdown text without line breaks

This is the single escape routine for all SARIF-derived text; `AppendEscaped` is its shared
worker, used by `FormatMessage` to append into one `StringBuilder`. It uses Markdown backslash
escapes, which CommonMark, GitHub, and Pandoc all accept before any ASCII punctuation
character. The text is processed in three steps:

1. *Line breaks.* Each `\r\n`, `\r`, or `\n` becomes a single space (`\r\n` counts as one
   break), so each finding stays on one line and no SARIF text can start a new Markdown block.
   `CodeSpan` uses the same replacement.
2. *Line start.* When `atLineStart` is true (only for the result location), leading whitespace
   is removed, since four spaces would start a code block. Then, if the text starts with ASCII
   digits followed by `.` or `)`, that delimiter is escaped (an ordered-list marker such as
   `1.`); if it starts with ASCII letters followed by `.` or `)` and then a space or tab, that
   delimiter is escaped (a Pandoc letter or Roman-numeral list marker such as `a.`, `B.`, or
   `iv)`; file names such as `README.md` have no following whitespace and are left as is);
   otherwise a leading ASCII punctuation character is escaped, which covers the block markers
   `-`, `+`, `*`, `>`, `#`, `=`, parenthesized list markers such as `(a)`, and others.
3. *Always escaped.* A backslash is written before every occurrence of
   ``\ ` * _ { } [ ] < > # | ~ ^ $ & ! @``. These start code spans (`` ` ``), emphasis
   (`*`, `_`), links and references (`[`, `]`), raw HTML, automatic links, and block quotes (`<`,
   `>`), entities (`&`), headings (`#`), tables (`|`), strikethrough and Pandoc subscripts (`~`),
   Pandoc superscripts (`^`), Pandoc math (`$`), Pandoc attributes (`{`, `}`), images (`!`), and
   Pandoc citations (`@`, as in `@key`, `[@key]`, or `-@key`); every backslash is escaped too.

Other punctuation, such as `( ) - + . / : = ' " % ? , ;`, is not escaped in the middle of a
line, so paths, rule IDs, and versions stay readable in the raw report. These characters
cannot start links, emphasis, code, HTML, or blocks in the middle of a line, and their
line-start meanings are handled by step 2.

*Known limitations.* Some renderer features are not prevented, so the rendered text can
differ from the SARIF text: Pandoc smart punctuation (`--` to an en dash, `...` to an
ellipsis, straight to curly quotes), and GitHub features applied after Markdown parsing:
emoji codes such as `:warning:` replaced by an emoji, and `@mentions`, issue references
such as `#12`, and bare URLs or e-mail addresses turned into links. The characters are
still backslash-escaped where they are in the escape set, but GitHub may still apply these
features.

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
