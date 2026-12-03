## DocDown

### Verification Approach

DocDown is verified through its built-in `--validate` self-validation mechanism. The quality-checks job runs
`dotnet docdown --validate --results artifacts/docdown-self-validation.trx`. DocDown is not part of the build;
the development agents use it to read reference documents.

### Test Environment

Tests require:

- A writable temporary directory for output files.
- No network access.

### Acceptance Criteria

The six self-validation scenarios below must pass with zero failures. Page-rendering scenarios that the
environment cannot run are reported as not executed and are not required.

### Test Scenarios

**DocDownTool_Version**: Runs the tool with `--version` and confirms the version is displayed.
This scenario is tested by `DocDownTool_Version`.

**pdf.parseRoundTrip**: Extracts a generated PDF document and confirms its content round-trips.
This scenario is tested by `pdf.parseRoundTrip`.

**word.openxml.parseRoundTrip**: Extracts a generated Word document and confirms its content round-trips.
This scenario is tested by `word.openxml.parseRoundTrip`.

**excel.openxml.parseRoundTrip**: Extracts a generated Excel workbook and confirms its content round-trips.
This scenario is tested by `excel.openxml.parseRoundTrip`.

**powerpoint.openxml.parseRoundTrip**: Extracts a generated PowerPoint deck and confirms its content round-trips.
This scenario is tested by `powerpoint.openxml.parseRoundTrip`.

**visio.openxml.parseRoundTrip**: Extracts a generated Visio drawing and confirms its content round-trips.
This scenario is tested by `visio.openxml.parseRoundTrip`.
