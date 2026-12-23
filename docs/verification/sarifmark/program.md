## Program

### Verification Approach

`Program` is the top-level entry point with no injectable dependencies. Tests call `Program.Main(string[])` directly
with console streams redirected via `StringWriter` to capture output. The compiled assembly is exercised as-is; no
mocking framework is required.

### Test Environment

Standard xUnit v3 test runner with `dotnet test`. Test data SARIF files (`sample.sarif`, `multi-result.sarif`) in
`test/DemaConsulting.SarifMark.Tests/TestData/` are used for file-dependent tests. No external services or
configuration are required.

### Acceptance Criteria

All `ProgramTests` test methods pass, confirming that every execution path — argument parsing, operation dispatch,
version display, help display, SARIF processing, error handling, report generation, and enforcement — produces the
expected exit code and console output. `Program.Main` answers the `help` command before the options are parsed, and
the usage information ends with the pointer to the help command.
No `Program` unit requirement may remain without at least one named test scenario (IEC 62304 §5.5.2).

### Test Scenarios

**Program_Main_NoArguments_ReturnsError**: Invoke `Program.Main` with no arguments; assert exit code is 1 and an
error message is written to stderr (`Console.Error`).
This scenario is tested by `Program_Main_NoArguments_ReturnsError`.

**Program_Main_VersionFlag_DisplaysVersionOnly**: Invoke with `--version`; assert the version string is the only
output and exit code is 0.
This scenario is tested by `Program_Main_VersionFlag_DisplaysVersionOnly`.

**Program_Main_HelpVerb_PrintsHelpIndex**: Invoke with `help`, which is not an option; assert exit code is 0, the
output contains the help topic index, and no banner is printed, confirming the help command is answered before the
options are parsed.
This scenario is tested by `Program_Main_HelpVerb_PrintsHelpIndex`.

**Program_Main_HelpFlag_DisplaysHelp**: Invoke with `--help`; assert usage text includes the tool version, copyright
banner, all supported flags, and the `sarifmark help [topic]` usage line, and ends with the pointer to the help
command; assert exit code is 0.
This scenario is tested by `Program_Main_HelpFlag_DisplaysHelp`.

**Program_Main_UnknownArgument_ReturnsError**: Invoke with an unrecognized argument; assert exit code is 1.
This scenario is tested by `Program_Main_UnknownArgument_ReturnsError`.

**Program_Main_ValidateFlag_RunsValidation**: Invoke with `--validate`; assert self-validation runs and exits with
code 0, and the TRX results file is created and contains a `<TestRun` element, confirming that the validation
pipeline executed to completion.
This scenario is tested by `Program_Main_ValidateFlag_RunsValidation`.

**Program_Main_ValidSarifFile_ProcessesSuccessfully**: Invoke with `--sarif {valid path}`; assert analysis output
contains tool name and finding summary; assert exit code is 0.
This scenario is tested by `Program_Main_ValidSarifFile_ProcessesSuccessfully`.
**Program_Main_NonStandardSarifVersion_WritesWarningAndReturnsZero**: Invoke with `--sarif old-version.sarif`, which
declares SARIF version `2.0.0`; assert stderr contains `Warning: SARIF version '2.0.0' is not 2.1.0`, the `Tool:` line
is still written, and exit code is 0.
This scenario is tested by `Program_Main_NonStandardSarifVersion_WritesWarningAndReturnsZero`.

**Program_Main_SarifVersion210_WritesNoWarning**: Invoke with a SARIF 2.1.0 file; assert neither stdout nor stderr
contains `Warning:` and exit code is 0.
This scenario is tested by `Program_Main_SarifVersion210_WritesNoWarning`.

**Program_Main_EnforceFlagWithIssues_ReturnsError**: Invoke with `--enforce` and a SARIF file containing findings;
assert exit code is 1.
This scenario is tested by `Program_Main_EnforceFlagWithIssues_ReturnsError`.

**Program_Main_ReportFile_CreatesReport**: Invoke with `--sarif` and `--report {path}`; assert the report file is
created on disk.
This scenario is tested by `Program_Main_ReportFile_CreatesReport`.

**Program_Main_ExcludeFlag_FiltersMatchingFindingsFromReport**: Invoke with `--sarif`, `--report {path}`, and
`--exclude {glob}` matching the sample finding's `Uri`; assert the generated report does not contain the excluded
finding.
This scenario is tested by `Program_Main_ExcludeFlag_FiltersMatchingFindingsFromReport`.

**Program_Main_ExcludeAndEnforce_ExcludedFindingsDoNotTriggerEnforcement**: Invoke with `--enforce` and
`--exclude {glob}` that matches every finding in the SARIF file; assert exit code is 0, confirming excluded
findings do not trigger enforcement failure.
This scenario is tested by `Program_Main_ExcludeAndEnforce_ExcludedFindingsDoNotTriggerEnforcement`.

**Program_Main_ExcludeFlag_PrintsExcludedCountSummary**: Invoke with `--sarif` and `--exclude {glob}` matching one
or more findings; assert the console output contains the excluded-count summary line.
This scenario is tested by `Program_Main_ExcludeFlag_PrintsExcludedCountSummary`.

**Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName**: Invoke with an unrecognized argument;
assert exit code 1 and that stderr is exactly `Error: Unsupported argument '--invalid-argument'`, with no
`(Parameter 'args')` suffix.
This scenario is tested by `Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName`.

**Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne**: Invoke with `--log` below an existing file;
assert exit code 1 and a single stderr line starting with `Error: Failed to open log file`.
This scenario is tested by `Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne`.

**Program_Main_ReportFileInMissingFolder_CreatesReport**: Invoke with `--sarif` and `--report` below a folder
that does not exist; assert exit code 0 and that the report file was written into the new folder.
This scenario is tested by `Program_Main_ReportFileInMissingFolder_CreatesReport`.

**Program_IsExpectedError_ExpectedFailure_ReturnsTrue**: Classify one exception of every expected kind
(argument, operation, IO and its subclasses, access, format, invalid data, and JSON); assert each is an
expected error.
This scenario is tested by `Program_IsExpectedError_ExpectedFailure_ReturnsTrue`.

**Program_IsExpectedError_UnexpectedFailure_ReturnsFalse**: Classify a `NullReferenceException`; assert it
is not an expected error, so it stays on the unexpected-error path.
This scenario is tested by `Program_IsExpectedError_UnexpectedFailure_ReturnsFalse`.
