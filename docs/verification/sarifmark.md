# SarifMark

## Verification Approach

The SarifMark system is verified through a combination of end-to-end integration tests and unit tests. Integration
tests reside in `test/DemaConsulting.SarifMark.Tests/IntegrationTests.cs` and invoke the compiled
`DemaConsulting.SarifMark.dll` end-to-end via the `Runner.Run` helper, which executes
`dotnet {dllPath} {args}` as a subprocess and captures exit codes and console output for assertion. No mocking is
used at the system level; the full compiled binary is exercised against real SARIF test-data files
(`sample.sarif`, `multi-result.sarif`, `multi-run.sarif`, `embedded-links.sarif`, `invalid.sarif`) stored in
`test/DemaConsulting.SarifMark.Tests/TestData/`. The `DemaConsulting.TestResults` OTS package is verified through
integration tests in `ValidationTests.cs` that exercise the package within the self-validation pipeline. Unit
tests exercise individual classes directly with console streams
redirected via `StringWriter`. The test framework is xUnit v3, executed via `dotnet test`. Three additional named
scenarios (`SarifMark_SarifReading`, `SarifMark_MarkdownReportGeneration`, `SarifMark_Enforcement`) are self-validation
tests invoked through the tool's own `--validate` flag; they are not xUnit test methods but named scenarios reported
in the self-validation output. The `--exclude` glob-filtering behavior is verified at both the system level, via the
named integration scenario `SarifMark_ExcludeFlag_FiltersMatchingFindings`, and at the unit level, via the existing
`Program_Main_ExcludeFlag_*` and `SarifResults_Exclude_*` tests (see *Program Verification Design* and *SarifResults
Verification Design*); the `Microsoft.Extensions.FileSystemGlobbing` OTS dependency it relies on is verified
separately in *FileSystemGlobbing Verification Design*.

The built-in `help` command is verified by running the compiled tool with `help` arguments. The command examples of
the help cards are verified with the example runner of `DemaConsulting.HelpCards`: it gives each card a fresh scratch
folder and calls a test delegate for each command example. The delegate copies the SARIF files that the examples read
from `test/DemaConsulting.SarifMark.Tests/TestData/HelpExamples/` into that folder, runs the compiled tool there with
`Runner.RunInDirectory`, and the runner compares the exit code and the output with the `exit` and `expect` values of
the example.

## Test Environment

Integration tests execute on Windows, Ubuntu (Linux), and macOS CI runners. Each runner tests against all supported
.NET runtime versions (10 and 11), producing a three-platform by two-runtime matrix. This matrix provides
coverage for requirements `SarifMark-Plt-Windows`, `SarifMark-Plt-Linux`, `SarifMark-Plt-MacOS`,
`SarifMark-Plt-Net10`, and `SarifMark-Plt-Net11`. No external services or network access are
required to run the test suite.

## Acceptance Criteria

- All integration tests produce the expected exit code (0 for success, 1 for expected error conditions) on all three
  CI runner platforms (Windows, Ubuntu, macOS) against both supported .NET runtime versions (10 and 11).
- All integration tests produce the expected console output and any expected output files.
- The built-in `--validate` self-test exits with code 0 on all supported platforms and runtimes.
- The `help` command lists the topics with exit code 0, and exits with code 2 for an unknown topic.
- Every command example in the help cards gives the exit code and output that its card states.
- Every system-level requirement maps to at least one named test scenario (IEC 62304 §5.7.2).

## Test Scenarios

**SarifMark_VersionFlag_OutputsVersion**: Invoking the tool with `--version` must print the version string to the
console and exit with code 0, confirming that the binary is correctly versioned and that the version flag is
recognized.
This scenario is tested by `SarifMark_VersionFlag_OutputsVersion`.

**SarifMark_HelpFlag_OutputsUsageInformation**: Invoking the tool with `--help` must print usage information listing
all supported flags and exit with code 0, confirming that the help text is complete and accessible.
This scenario is tested by `SarifMark_HelpFlag_OutputsUsageInformation`.

**SarifMark_ValidateFlag_RunsSelfValidation**: Invoking the tool with `--validate` must run the built-in
self-validation suite to completion and exit with code 0, confirming that the self-test infrastructure is functional
on the target platform and runtime.
This scenario is tested by `SarifMark_ValidateFlag_RunsSelfValidation`.

**SarifMark_MissingSarifParameter_ShowsError**: Invoking the tool without providing the `--sarif` argument must print
an error message and exit with code 1, confirming that the required parameter is enforced and the error is reported
clearly.
This scenario is tested by `SarifMark_MissingSarifParameter_ShowsError`.

**SarifMark_ValidSarifFile_ProcessesSuccessfully**: Invoking the tool with a valid SARIF file via `--sarif` must
produce analysis output and exit with code 0, confirming that well-formed SARIF input is parsed and processed without
error.
This scenario is tested by `SarifMark_ValidSarifFile_ProcessesSuccessfully`.

**SarifMark_NonExistentSarifFile_ShowsError**: Invoking the tool with a path to a non-existent SARIF file must print
an error message and exit with code 1, confirming that missing-file conditions are detected and reported gracefully.
This scenario is tested by `SarifMark_NonExistentSarifFile_ShowsError`.

**SarifMark_GenerateReport_CreatesReportFile**: Invoking the tool with `--sarif` and `--report {path}` must create
the markdown report file at the specified path, confirming that report generation writes output to disk correctly.
This scenario is tested by `SarifMark_GenerateReport_CreatesReportFile`.

**SarifMark_EnforceFlagWithIssues_ReturnsError**: Invoking the tool with `--enforce` against a SARIF file containing
findings must exit with code 1, confirming that enforcement mode correctly signals a non-zero exit when issues are
present.
This scenario is tested by `SarifMark_EnforceFlagWithIssues_ReturnsError`.

**SarifMark_SilentFlag_SuppressesOutput**: Invoking the tool with `--silent` must produce no output on the console,
confirming that the silent mode suppresses all standard output as required.
This scenario is tested by `SarifMark_SilentFlag_SuppressesOutput`.

**SarifMark_LogFile_WritesOutputToFile**: Invoking the tool with `--log {path}` must create the log file at the
specified path and write the expected output content to it, confirming that log-file redirection works correctly.
This scenario is tested by `SarifMark_LogFile_WritesOutputToFile`.

**SarifMark_UnknownArgument_ShowsError**: Invoking the tool with an unrecognized argument must print an error message
and exit with code 1, confirming that invalid command-line input is rejected with a clear diagnostic.
This scenario is tested by `SarifMark_UnknownArgument_ShowsError`.

**SarifMark_ReportDepth_IsConfigurable**: Invoking the tool with `--depth {n}` must produce a generated report whose
top-level headings use the specified heading depth, confirming that report heading depth is configurable.
This scenario is tested by `SarifMark_ReportDepth_IsConfigurable`.

**SarifMark_LegacyReportDepth_IsAccepted**: Invoking the tool with the deprecated `--report-depth {n}` alias must be
accepted and behave identically to `--depth`, confirming backward compatibility with older invocations.
This scenario is tested by `SarifMark_LegacyReportDepth_IsAccepted`.

**SarifMark_SarifReading**: This is a self-validation scenario (invoked via `--validate`) that reads a known SARIF
fixture and asserts that the parsed content matches the expected values, confirming that the SARIF reader produces
correct data structures.
This scenario is tested by `SarifMark_SarifReading`.

**SarifMark_MarkdownReportGeneration**: This is a self-validation scenario (invoked via `--validate`) that generates a
markdown report from a known SARIF fixture and asserts that the output content matches the expected report text,
confirming end-to-end report generation fidelity.
This scenario is tested by `SarifMark_MarkdownReportGeneration`.

**SarifMark_Enforcement**: This is a self-validation scenario (invoked via `--validate`) that runs the tool in
enforcement mode against a SARIF file containing findings and asserts that a non-zero exit code is returned,
confirming that the enforcement logic is correctly exercised from within the self-validation framework.
This scenario is tested by `SarifMark_Enforcement`.

**SarifMark_CustomHeading_AppearsInReport**: Invoke the tool with
`--sarif sample.sarif --report {path} --heading "Custom Analysis"` and assert that the generated report contains
`# Custom Analysis`, confirming that the custom heading parameter controls the report section title.
This scenario is tested by `SarifMark_CustomHeading_AppearsInReport`.

**SarifMark_MultiRunSarifFile_CreatesReport**: Invoke the tool with `--sarif multi-run.sarif --report {path}` and
assert the report file is created and contains sections for both runs (Tool1 and Tool2), confirming that
multi-run SARIF files produce a combined report.
This scenario is tested by `SarifMark_MultiRunSarifFile_CreatesReport`.

**Utilities_SafePathHandling_PathTraversal_ThrowsException**: Call `PathHelpers.SafePathCombine` with a relative path
containing path-traversal segments (e.g. `../etc/passwd`); assert that `ArgumentException` is thrown, confirming
that path-traversal attempts are rejected before any file-system access occurs, satisfying the safe-path-handling
system requirement.
This scenario is tested by `Utilities_SafePathHandling_PathTraversal_ThrowsException`.

**Utilities_SafePathHandling_AbsolutePath_ThrowsException**: Call `PathHelpers.SafePathCombine` with an absolute path
as the relative argument (e.g. `/etc/passwd`); assert that `ArgumentException` is thrown, confirming that
absolute-path escape attempts are rejected by the centralized safe-path logic.
This scenario is tested by `Utilities_SafePathHandling_AbsolutePath_ThrowsException`.

**Sarif_GenerateReport_DefaultDepth_ProducesMarkdownContent**: Read `sample.sarif` and
call `ToMarkdown(1)`; assert the returned string is non-empty and contains
`"# TestTool Analysis"`, confirming that the tool generates a markdown report from a
valid SARIF file at the default heading depth.
This scenario is tested by `Sarif_GenerateReport_DefaultDepth_ProducesMarkdownContent`.

**Sarif_GenerateReport_ReportDepth_IsConfigurable**: Read `sample.sarif` and call
`ToMarkdown(3)`; assert the output contains `"### TestTool Analysis"`, confirming
that the heading depth parameter controls the depth of the generated report heading.
This scenario is tested by `Sarif_GenerateReport_ReportDepth_IsConfigurable`.

**Sarif_GenerateReport_ResultCount_ContainsResultCount**: Read `sample.sarif` and call
`ToMarkdown(1)`; assert the output contains `"Found 1 issue"`, confirming that the
result count is included in the generated report and that singular grammar is applied
for a count of one.
This scenario is tested by `Sarif_GenerateReport_ResultCount_ContainsResultCount`.

**Sarif_GenerateReport_LocationInfo_ContainsLocationInfo**: Read `sample.sarif` and
call `ToMarkdown(1)`; assert the output contains `"file:///path/to/file.cs"`,
confirming that location information from SARIF results is included in the generated
report.
This scenario is tested by `Sarif_GenerateReport_LocationInfo_ContainsLocationInfo`.

**Sarif_GenerateReport_CustomHeading_UsesCustomHeading**: Read `sample.sarif` and call
`ToMarkdown(1, "Custom Analysis Heading")`; assert the output contains the custom
heading text, confirming that the optional heading parameter replaces the default
tool-name label.
This scenario is tested by `Sarif_GenerateReport_CustomHeading_UsesCustomHeading`.

**Sarif_GenerateReport_MultipleResults_FormatsWithLineBreaks**: Read
`multi-result.sarif` and call `ToMarkdown(1)`; assert the output contains
`"Found 2 issues"` and that result lines for `first.cs` and `second.cs` each end
with two trailing spaces (markdown hard line break), confirming that multiple results
are formatted with proper line breaks.
This scenario is tested by `Sarif_GenerateReport_MultipleResults_FormatsWithLineBreaks`.

**Sarif_GenerateReport_FileCount_ContainsFileCount**: Read `sample.sarif` and call
`ToMarkdown(1)`; assert the output contains `"**Files:** 2"`, confirming that the
file count from the SARIF `artifacts` array is included in the generated report.
This scenario is tested by `Sarif_GenerateReport_FileCount_ContainsFileCount`.

**SarifMark_ValidSarif_NoIssues_GeneratesReport**: Invoke the tool with `--sarif` pointing to a SARIF file with no
results and `--report {path}`; assert exit code is 0, the report file is created, and the report contains the tool
attribution line (`**Tool:**`), confirming the tool generates a valid report for a clean SARIF file with no findings.
This scenario is tested by `SarifMark_ValidSarif_NoIssues_GeneratesReport`.

**SarifMark_EmbeddedLinks_ResolvedToRelatedLocationInReport**: Invoke the tool with `--sarif embedded-links.sarif
--report {path}`, where the SARIF file is CodeQL-style and its `cs/linq/missed-where` message embeds `[text](1)` with
a matching related location; assert exit code is 0, the report line contains the link text followed by the related
location in `file(line)` form, and the report contains no `](1)`, confirming the defect reported in issue 194 is fixed
end-to-end through the compiled binary.
This scenario is tested by `SarifMark_EmbeddedLinks_ResolvedToRelatedLocationInReport`.
**SarifMark_MarkdownCharacters_RenderLiterallyInReport**: Invoke the tool with `--sarif markdown-characters.sarif
--report {path}`; assert exit code is 0 and the report contains `IReadOnlyList\<Double\>` with the related location
resolved, the escaped `\_\_init\_\_.py` location, the escaped rule ID and message, and the multi-line message on one
line, confirming that SARIF text renders as written end-to-end through the compiled binary.
This scenario is tested by `SarifMark_MarkdownCharacters_RenderLiterallyInReport`.

**SarifMark_NonStandardSarifVersion_WarnsAndGeneratesReport**: Invoke the tool with `--sarif old-version.sarif
--report {path}`, where the file declares SARIF version `2.0.0`; assert exit code is 0, the output contains
`Warning: SARIF version '2.0.0' is not 2.1.0; the report may be incomplete.`, and the report is written with the
finding, confirming that another SARIF version is read with a warning and without failing.
This scenario is tested by `SarifMark_NonStandardSarifVersion_WarnsAndGeneratesReport`.

**SarifMark_ValidateResultsParameter_WritesResultsFile**: Invoke the tool with `--validate --results {path.trx}`;
assert exit code is 0 and the TRX results file is created and contains a `<TestRun` element, confirming that the
`--results` parameter causes self-validation results to be written to the specified file.
This scenario is tested by `SarifMark_ValidateResultsParameter_WritesResultsFile`.

**SarifMark_ExcludeFlag_FiltersMatchingFindings**: Invoke the tool with `--sarif multi-result.sarif --exclude
"**/first.cs" --report {path}`; assert exit code is 0 and the generated report no longer contains the excluded
`first.cs` finding while still containing the non-excluded `second.cs` finding and a result count of one,
confirming that `--exclude` glob-filtering is exercised end-to-end through the compiled binary as a named
system-level scenario.
This scenario is tested by `SarifMark_ExcludeFlag_FiltersMatchingFindings`.

**SarifMark_HelpTopics_HelpVerb_ListsTopics**: Invoke the tool with `help` as the sole argument; assert exit code is
0, the output lists every topic with its command, and no banner is printed.
This scenario is tested by `SarifMark_HelpTopics_HelpVerb_ListsTopics`.

**SarifMark_HelpTopics_UnknownTopic_ReturnsUsageError**: Invoke the tool with `help no-such-topic`; assert exit code
is 2 and the output names the topic.
This scenario is tested by `SarifMark_HelpTopics_UnknownTopic_ReturnsUsageError`.

**SarifMark_HelpExamples_AllCommandExamples_GiveStatedResults**: Build the catalog that the tool ships and run every
command example of every card against the compiled tool in a scratch folder that holds the example SARIF files;
assert at least one command example exists and each gives the exit code and output fragment that its card states.
This scenario is tested by `SarifMark_HelpExamples_AllCommandExamples_GiveStatedResults`.

**SarifMark_OutputFiles_MissingFolder_CreatesFolders**: Invoke the tool with `--validate --log {path}
--results {path}`, then with `--sarif sample.sarif --report {path}`, each path below a folder that does not
exist; assert both runs exit with code 0 and the log, results, and report files are written into the new
folders.
This scenario is tested by `SarifMark_OutputFiles_MissingFolder_CreatesFolders`.

**SarifMark_LogFlag_FolderCannotBeCreated_ReportsError**: Invoke the tool with `--log` below an existing file,
so the folder cannot be created; assert exit code 1, a single `Error: Failed to open log file` line, and no
`Unexpected error`.
This scenario is tested by `SarifMark_LogFlag_FolderCannotBeCreated_ReportsError`.

**SarifMark_ResultsFlag_FolderCannotBeCreated_ReportsError**: Invoke the tool with `--validate --results`
below an existing file; assert the tests ran, `Error: Failed to write results file:` is reported, exit code
is 1, and no `Unexpected error`.
This scenario is tested by `SarifMark_ResultsFlag_FolderCannotBeCreated_ReportsError`.

**SarifMark_LogFlag_FollowedByOption_ReportsMissingValue**: Invoke the tool in an empty folder with
`--log --silent`; assert exit code 1, the exact message `Error: --log requires a filename argument`, and
that no file was created.
This scenario is tested by `SarifMark_LogFlag_FollowedByOption_ReportsMissingValue`.
