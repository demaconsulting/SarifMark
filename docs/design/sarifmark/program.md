## Program

![SarifMark Structure](SarifMarkView.svg)

### Purpose

`Program` is the top-level entry point for the SarifMark tool. It is a static internal
class that owns the `Main` method, hands the `help` command to `HelpCommand`, otherwise
constructs the `Context`, dispatches to the appropriate subsystem based on the parsed flags,
and handles top-level exception translation.

### Data Model

**Version**: `string` — The assembly informational version string; derived at runtime from
`AssemblyInformationalVersionAttribute`, falling back to `AssemblyVersion`, then to `"0.0.0"`.
This property is read-only and is recomputed on every access (no caching).

### Key Methods

**Main**: Top-level entry point invoked by the .NET runtime.

- *Parameters*: `string[] args` — command-line arguments supplied by the shell
- *Returns*: `int` — exit code; 0 for success, 1 for any error; for the `help` command, the exit
  code of `HelpCommand` (see *Help Command* in the system design)
- *Preconditions*: None.
- *Postconditions*: Returns 0 when execution completes without error; returns 1 when an
  expected failure (see **IsExpectedError**) is caught; rethrows any other exception after
  printing its message to `Console.Error` with an `"Unexpected error:"` prefix.

**IsExpectedError**: Classifies an exception that reached `Main`.

- *Parameters*: `Exception ex` — the exception; must not be null
- *Returns*: `bool` — `true` for `ArgumentException`, `InvalidOperationException`,
  `IOException` and its subclasses, `UnauthorizedAccessException`, `FormatException`,
  `InvalidDataException`, and `JsonException` (the SARIF parser); otherwise `false`
- *Preconditions*: None.
- *Postconditions*: None; the method is stateless and thread-safe.

`Main` first calls `HelpCommand.Default.TryRun(args, out exitCode)`. The `help` command is not
an option, so `Context.Create` would reject it; when the help command answers, `Main` returns
its exit code. Otherwise `Main` constructs a `Context` inside a `using` block (ensuring
disposal), calls `Run`, and returns `context.ExitCode`.

**Run**: Selects and executes the correct execution mode based on the parsed context.

- *Parameters*: `Context context` — fully initialized context
- *Returns*: `void`
- *Preconditions*: `context` is not null.
- *Postconditions*: Exactly one execution path has been invoked (version, help, validate,
  or analysis); `context.ExitCode` reflects the outcome.

`Run` evaluates conditions in priority order: version flag → print version and return;
then always print the banner; help flag → print help and return; validate flag → call
`Validation.Run` and return; default → call `ProcessSarifAnalysis`. The help text is the
usage synopsis (including `sarifmark help [topic]`) and the options table, and it ends with
`HelpCommand.Default.Footer`, the pointer to the help command.

**ProcessSarifAnalysis**: Orchestrates the primary SARIF analysis execution path.

- *Parameters*: `Context context` — context with analysis mode active
- *Returns*: `void`
- *Preconditions*: `context.Version`, `context.Help`, and `context.Validate` are all false.
- *Postconditions*: If `context.SarifFile` is a valid path to an existing SARIF file, the
  results have been reported to the context output; if `context.ExcludeGlobs` is non-empty,
  matching findings have been removed and an excluded-count summary line has been reported
  to the context output; if `context.ReportFile` is set, the markdown report has been
  written to disk.

The method validates that `context.SarifFile` is non-null and non-whitespace; calls
`SarifResults.Read`; writes each entry of `sarifResults.Warnings` as `"Warning: {warning}"`
through `context.WriteWarning`, which goes to stderr and does not change the exit code, so a
file with an unexpected SARIF version is still processed and reported; reports the tool name,
version, and result count; if
`context.ExcludeGlobs` is non-empty, calls `sarifResults.Exclude(context.ExcludeGlobs)` and
writes an `"Excluded {N} finding(s) matching --exclude patterns."` summary line where `N` is
the number of findings removed across all runs; checks `context.Enforce` against
`sarifResults.HasIssues`; and conditionally writes the markdown report using
`sarifResults.ToMarkdown`, `PathHelpers.CreateParentDirectory` (which creates a missing folder of
the report file), and `File.WriteAllText`.

### Error Handling

`Main` catches the expected failures that `IsExpectedError` classifies, writes
`Error: {message}` to `Console.Error`, and returns exit code 1. Any other exception is printed to `Console.Error`
with an `"Unexpected error:"` prefix and rethrown, allowing the .NET runtime to produce a
stack trace and terminate with a non-zero exit code.

`ProcessSarifAnalysis` catches `FileNotFoundException` and `InvalidOperationException` from
`SarifResults.Read`, routing them through `context.WriteError`. File-write failures
(`IOException`, `UnauthorizedAccessException`, `ArgumentException`, `NotSupportedException`)
are similarly caught and routed through `context.WriteError`. Reading warnings are not errors:
they are routed through `context.WriteWarning` and leave the exit code unchanged.

### Dependencies

- **HelpCommand** — answers the `help` command before the options are parsed, and supplies the
  footer that ends the usage text.
- **Context** — receives parsed arguments and provides the output channel for all tool output.
- **SarifResults** — reads SARIF files and generates markdown in analysis mode.
- **Validation** — runs self-validation tests in validate mode.
- **PathHelpers** — creates the folder of the report file before it is written.

### Callers

N/A - entry point, called by the .NET host environment via `Main`. `Program.Run` is also
called internally by `Validation` when executing the self-validation tests.
