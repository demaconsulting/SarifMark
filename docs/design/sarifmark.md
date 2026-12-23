# SarifMark

![SarifMark Structure](SarifMarkView.svg)

## Architecture

SarifMark is organized into four subsystems plus a system-level entry point:

```mermaid
flowchart TD
    Program["Program\n(Entry point / Dispatcher)"]

    subgraph Cli
        Context["Context\n(Argument parsing, output, exit code)"]
        HelpCommand["HelpCommand\n(Built-in help)"]
    end

    subgraph Sarif
        SarifResults["SarifResults\n(Read, ToMarkdown)"]
        SarifRun["SarifRun\n(ToMarkdown)"]
        SarifFinding["SarifFinding\n(Immutable result record)"]
    end

    subgraph SelfTest
        Validation["Validation\n(Self-test runner)"]
    end

    subgraph Utilities
        PathHelpers["PathHelpers\n(SafePathCombine)"]
    end

    Program -->|calls| HelpCommand
    Program -->|creates| Context
    Program -->|calls| Validation
    Program -->|calls| SarifResults
    SarifResults --> SarifRun
    SarifRun --> SarifFinding
    Validation -->|uses| PathHelpers
    Validation -->|calls| Program
    Context -->|uses| PathHelpers
    Program -->|uses| PathHelpers
```

`Program` is the system-level entry point and dispatcher. It first offers the arguments to
`HelpCommand` (in `Cli`), which answers the `help` command from the built-in help cards.
Otherwise it constructs a `Context` (via `Cli`) from the command-line arguments, selects the
execution mode based on the parsed flags, and delegates to the appropriate subsystem. The
`Sarif` subsystem reads SARIF 2.1.0 files and generates markdown reports. The `SelfTest`
subsystem exercises the tool's own capabilities to confirm it is functioning correctly. The
`Utilities` subsystem provides path-safety helpers shared across the system, including the
creation of the folder of every output file before it is written.

## External Interfaces

**CLI Arguments**: The command-line interface through which users invoke the tool.

- *Type*: CLI
- *Role*: Provider (the tool accepts arguments from the shell)
- *Contract*: Accepts the `help` command as the first argument (see *Help Command* below), or
  flags and parameters (`--sarif`, `--report`, `--depth`, `--heading`,
  `--exclude`, `--validate`, `--results`, `--enforce`, `--log`, `--silent`, `--version`, `--help`).
  `--exclude <glob>` is repeatable and removes findings whose `Uri` matches the supplied
  glob pattern before enforcement and report generation.
  `--report-depth` is a **deprecated** alias for `--depth` and `--result` is a **deprecated** alias
  for `--results`; both are accepted identically to their canonical forms but are intentionally
  omitted from the `--help` output.
  Exits with code 0 on success and 1 on any error or when `--enforce` detects issues.
- *Constraints*: Unrecognized arguments cause an `ArgumentException`, producing exit code 1
  with an error message. Value-bearing flags require a following token, which must not be
  another option of the tool.
  *Error reporting and `--silent`/`--log`*: argument errors, and a log file that cannot be
  opened, are found while the `Context` is being created, before `--silent` and `--log` take
  effect, so they are always printed to stderr and never logged. Every error found after that
  is reported through `Context.WriteError`: `--silent` hides it from the console, `--log`
  records it, and the exit code is 1 either way. An exception that escapes to `Program.Main` is
  printed to stderr like an argument error.

**Help Command**: Built-in help, answered from help cards embedded in the tool assembly.

- *Type*: CLI
- *Role*: Provider (the tool answers the `help` command from the shell)
- *Contract*: `sarifmark help` prints the topic index and `sarifmark help <topic>` prints a
  topic card with its examples; HelpCards adds `--example`, `--search`, and `--json`. Returns exit
  code 0 for success, 2 for a wrong help argument or an unknown topic, and 70 for a defective card
  catalog.
- *Constraints*: `help` must be the first argument. It is answered before the options are parsed,
  so `--silent` and `--log` do not apply and no banner is printed.

**SARIF File Input**: The SARIF 2.1.0 JSON files read by the analysis mode.

- *Type*: File
- *Role*: Consumer (the tool reads the file from disk)
- *Contract*: Expects a UTF-8 JSON file conforming to the SARIF 2.1.0 schema with a
  `version` string property and a non-empty `runs` array. Each run must contain a
  `tool.driver` object.
- *Constraints*: File must exist and must be valid JSON. Missing required SARIF properties
  produce `InvalidOperationException` with a descriptive message. A `version` other than
  `2.1.0` is not an error: the file is read, and `Warning: SARIF version 'V' is not 2.1.0; the
  report may be incomplete.` is printed to stderr through `Context.WriteWarning` without
  changing the exit code.

**Markdown Report Output**: The markdown report files written by the analysis mode.

- *Type*: File
- *Role*: Provider (the tool writes the file to disk)
- *Contract*: Writes a UTF-8 markdown file containing a heading, tool attribution, file
  count, issue count, and one line per finding in compiler-style format. Text taken from the
  SARIF file is escaped so that Markdown renderers show it as written (see *Report Format*).
- *Constraints*: The folder of the file is created when it does not exist. A folder that
  cannot be created, or a file that cannot be written, is reported through `Context.WriteError`
  and causes exit code 1.

**Validation Results Output**: TRX or JUnit XML results files written by the validation mode.

- *Type*: File
- *Role*: Provider (the tool writes the file to disk)
- *Contract*: Writes a TRX (VSTest) file when the extension is `.trx`; writes JUnit XML
  when the extension is `.xml`.
- *Constraints*: File extension must be `.trx` or `.xml`; other extensions produce an
  error message. The folder of the file is created when it does not exist. A folder that
  cannot be created, or a file that cannot be written, is reported through `Context.WriteError`
  and causes exit code 1.

**Log File Output**: The optional log file written when `--log` is specified.

- *Type*: File
- *Role*: Provider (the tool writes the file to disk)
- *Contract*: When `--log <file>` is supplied, every message normally written to the
  console (including error messages) is additionally written as a line to the log file.
  Console output is still written unless `--silent` is also specified, but log file
  output is unaffected by `--silent`.
- *Constraints*: The log file is opened for writing (truncating any existing content)
  before any other processing begins, and its folder is created when it does not exist. If
  the folder cannot be created or the file cannot be opened, an `InvalidOperationException` is
  thrown, reported as an error with exit code 1. The log file is flushed after every write and
  closed when the tool exits.

## Dependencies

The system depends on the runtime OTS items below. The OTS tools that build, test, and document
it never ship and are not system dependencies; they are listed in *OTS Dependencies*. The CI
pipeline converts this repository's own CodeQL results with the SarifMark built by the same run,
after its unit tests and self-validation pass, never a pinned earlier release.

- **DemaConsulting.TestResults**: the OTS package used by the self-validation subsystem to collect, format, and
  serialize test results — see *TestResults Integration Design*
- **Microsoft.Extensions.FileSystemGlobbing**: the OTS package used by `SarifResults.Exclude` to match finding
  `Uri` values against user-supplied `--exclude` glob patterns — see *FileSystemGlobbing Integration Design*
- **DemaConsulting.HelpCards**: the OTS package used by `HelpCommand` to load, validate, and serve the built-in
  help cards for the `help` command — see *HelpCards Integration Design*

## Risk Control Measures

N/A - not a safety-classified software item.

## Data Flow

The primary analysis data flow from SARIF input to markdown output:

1. The shell invokes `Program.Main` with command-line arguments.
2. `Program.Main` offers the arguments to `HelpCommand.TryRun`. When the first argument is
   `help`, the help command builds the card catalog, writes its answer to the console, and
   `Program.Main` returns its exit code. Any other first argument returns at once without
   building the catalog.
3. `Context.Create` parses the arguments, setting mode flags and file paths.
4. `Program.Run` evaluates flags in priority order (version → help → validate → analysis).
5. In analysis mode, `SarifResults.Read` validates the file path, parses the JSON, validates
   the SARIF structure, and constructs an immutable graph of `SarifRun` and `SarifFinding`
   records. Warnings found while reading, such as a SARIF version other than 2.1.0, are
   returned in `SarifResults.Warnings`, and `Program` prints each through
   `Context.WriteWarning` without changing the exit code.
6. If `--exclude` glob patterns were supplied, `SarifResults.Exclude` removes findings whose
   `Uri` matches any of the patterns before enforcement or report generation.
7. `SarifResults.ToMarkdown` traverses the record graph and produces a UTF-8 markdown string.
8. If `--report` was supplied, the folder of the report file is created with
   `PathHelpers.CreateParentDirectory` and the markdown string is written to the file with
   `File.WriteAllText`.
9. If `--enforce` is set and issues were found, `Context.WriteError` sets the exit code to 1.
10. `Program.Main` returns `Context.ExitCode` to the shell.

The self-validation flow is a separate path in step 4 where `Validation.Run` exercises the
analysis flow end-to-end using a mock SARIF file and verifies the output.

## Design Constraints

- Platform: targets .NET 10 and 11 on Windows, Linux, and macOS.
- Input format: SARIF 2.1.0 JSON. A file declaring another SARIF version is read with a warning.
- Output format: UTF-8 Markdown for reports; TRX or JUnit XML for validation results.
- No external process invocations at runtime.
- No network access at runtime.
- Heading depth parameter must be an integer between 1 and 6 inclusive.
- All path-combination operations on externally supplied paths use `PathHelpers.SafePathCombine`
  to prevent path-traversal vulnerabilities.
- Output folders: every output file path (log, results, report) is passed to
  `PathHelpers.CreateParentDirectory` before the file is written, so a missing folder is created
  the same way for every output.

## Error Handling

Errors are handled at three levels:

1. **Argument errors** (`ArgumentException`): thrown by `Context.Create` when the command-line
   arguments are invalid (unrecognized flags, missing values, an option of the tool given as a
   value, non-integer depth). Caught in `Program.Main` and written to stderr as `Error: {message}`
   with exit code 1.

2. **Expected failures** (see `Program.IsExpectedError`): operation errors
   (`InvalidOperationException`, e.g., the log file cannot be opened or the SARIF file is
   structurally invalid), file-system errors (`IOException` and its subclasses,
   `UnauthorizedAccessException`), bad-data errors (`FormatException`, `InvalidDataException`),
   and SARIF parser errors (`JsonException`). Caught in `Program.Main` and written to stderr as
   `Error: {message}` with exit code 1.

3. **Unexpected exceptions**: any other exception is written to stderr as
   `Unexpected error: {message}` and re-thrown from `Program.Main`, causing the .NET runtime to
   write a crash report and return a non-zero exit code, so it surfaces as an unhandled error and
   aids debugging.

Warnings are not errors: a condition that may make the report incomplete but does not stop the
run, such as a SARIF version other than 2.1.0, is written to stderr as `Warning: {message}`
through `Context.WriteWarning` (hidden by `--silent`, kept in the `--log` file) and leaves the
exit code unchanged.

Only the expected failures above represent user-facing error conditions. All other exception types indicate programming
errors that should not be silently swallowed. See the unit-level Error Handling sections in the *Program*, *Context*,
*SarifResults*, and *Validation* unit design documents for per-subsystem error-handling detail.

## Report Format

The report format is the system's primary output contract. It defines the structure
and content of the UTF-8 markdown file written when `--report` is specified.

A generated report consists of one or more run sections. For a single-run SARIF file
the output is the run section directly. For a multi-run SARIF file, run sections are
concatenated in order without an extra blank line between them (each run section
already ends with a trailing newline).

Each run section contains the following elements in order:

**Heading line**: A markdown heading at the configured depth (`#` × `depth`),
followed by either the custom heading text (when `--heading` is supplied, written as
given) or the default `"[ToolName] Analysis"` label (tool name escaped). For multi-run SARIF
files each heading is suffixed with `" (#N)"` where `N` is the 1-based run index.

**Tool attribution line**: `"**Tool:** ToolName ToolVersion"` on its own line,
where `ToolName` and `ToolVersion` are taken from the SARIF `tool.driver` object.

**File count line**: `"**Files:** N"` where `N` is the count of entries in the SARIF
`artifacts` array for that run. `N` is `0` when the array is absent.

**Issues sub-heading**: A markdown heading at `depth + 1` (capped at `6`) titled
`"Issues"`.

**Issues count summary**: `"Found no issues"`, `"Found 1 issue"`, or
`"Found N issues"` reflecting the number of non-suppressed results in that run.

**Result lines**: One line per non-suppressed finding in the form
`"location: severity \[ruleId\] message  "` (two trailing spaces as a markdown hard
line break), which renders as `location: severity [ruleId] message`. The location prefix
follows these rules:

- `"(no location)"` — when the result URI is null, empty, or whitespace
- `"uri"` — when the URI is set but no start line is present
- `"uri(startLine)"` — when both URI and start line are present

The `message` part of a result line is the SARIF message text with embedded links rewritten
(`SarifRun.FormatMessage`): `[text](n)` with an integer `n` naming one of the result's related
locations becomes `text (location)` using the same location format as above (for example
`implicitly filters its target sequence (test/Tests.cs(142))`); an integer naming no related
location keeps only `text`; an absolute `http`, `https`, `ftp` or `mailto` URI stays a Markdown
link; any other URI is shown as `text (` followed by the URI in a code span and `)`. Literal
square brackets (including SARIF `\[` and `\]` escapes) are written as `\[` and `\]`. The report
therefore never contains a Markdown link whose target does not exist.

**Literal text**: All text taken from the SARIF file (tool name and version, location,
severity, rule ID, message, link text, and related locations) is written by
`SarifRun.EscapeMarkdown` with a backslash before each Markdown-significant character
(``\ ` * _ { } [ ] < > # | ~ ^ $ & ! @``, and a list, quote, or heading marker, including
Pandoc letter and Roman-numeral list markers, at the start of a line), so that CommonMark,
GitHub, and Pandoc renderers show it as written, apart from the known limitations listed for
`EscapeMarkdown` (Pandoc smart punctuation and GitHub emoji, mention, issue-reference, and
bare-URL links); for example
`IReadOnlyList<Double>` is written `IReadOnlyList\<Double\>` and `__init__.py` is written
`\_\_init\_\_.py`. Each line break in SARIF text is written as a space, so every finding stays
on one line. Link destinations and code spans are not backslash-escaped; an `&` in a kept link
destination is written as the `&amp;` entity so that the rendered target is exactly the URI. The
custom heading is the user's own text and is written as given.

Suppressed results — those whose SARIF `suppressions` array is non-empty — are
excluded from the count and do not appear as result lines.

The heading depth parameter must be an integer in `[1, 6]`; values outside this
range cause an `ArgumentOutOfRangeException` reported as an argument error with
exit code 1. The optional custom heading replaces the default
`"[ToolName] Analysis"` label when supplied.

The report format contract is implemented by `SarifResults` (entry point; depth
validation; single-run delegation; multi-run iteration with indexed headings) and
`SarifRun` (per-run formatter; heading, tool attribution, file count, issues
sub-heading, count summary, and one result line per non-suppressed finding) in the
Sarif subsystem.
