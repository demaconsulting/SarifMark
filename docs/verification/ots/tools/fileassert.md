## FileAssert

### Verification Approach

FileAssert is verified through its built-in `--validate` self-validation mechanism. Running
`fileassert --validate` executes internal test scenarios that confirm the tool is installed and
all advertised features are functioning correctly; the seven scenarios below cover the features
SarifMark uses: version display, help display, result file generation, file existence assertion,
content assertion, PDF assertion, and zip archive assertion.

FileAssert is also used throughout the pipeline to validate build outputs and generated documents
before ReqStream runs: the package SBOMs in the build job, and the SonarCloud report and the Build
Notes, Code Quality, Review Plan, Review Report, Design, Verification, and User Guide PDFs in the
build-docs job. If FileAssert were non-functional, these validation steps would fail or produce
incorrect results, causing `reqstream --enforce` to report missing test coverage and fail the
build.

### Test Environment

Tests require:

- No network access; all scenarios operate on temporary file fixtures.
- A writable temporary directory for output files.

### Acceptance Criteria

All seven self-validation scenarios below must pass with exit code 0 and zero failures, confirming
that FileAssert is correctly installed and all advertised features are operational.

### Test Scenarios

**FileAssert_VersionDisplay**: The `FileAssert_VersionDisplay` self-validation scenario
invokes `--version` and confirms the tool outputs a valid version string and exits with
code 0.
This scenario is tested by `FileAssert_VersionDisplay`.

**FileAssert_HelpDisplay**: The `FileAssert_HelpDisplay` self-validation scenario invokes
`--help` and confirms usage information and available options are displayed.
This scenario is tested by `FileAssert_HelpDisplay`.

**FileAssert_Results**: The `FileAssert_Results` self-validation scenario runs test
assertions that produce pass and fail outcomes and writes results to a TRX file, confirming
result file generation with mixed outcomes works correctly.
This scenario is tested by `FileAssert_Results`.

**FileAssert_File**: The `FileAssert_File` self-validation scenario runs a file
existence assertion via glob pattern and confirms the assertion passes when the expected
file is present.
This scenario is tested by `FileAssert_File`.

**FileAssert_Text**: The `FileAssert_Text` self-validation scenario runs a content
assertion that checks a file contains expected text and confirms the assertion passes when
the content is present.
This scenario is tested by `FileAssert_Text`.

**FileAssert_Pdf**: The `FileAssert_Pdf` self-validation scenario runs PDF metadata,
page-count, and page-text assertions and confirms the assertions pass when the PDF carries the
expected metadata, pages, and text.
This scenario is tested by `FileAssert_Pdf`.

**FileAssert_Zip**: The `FileAssert_Zip` self-validation scenario runs assertions on the
entries of a zip archive and confirms the assertions pass when the archive contains the expected
entries with the expected content.
This scenario is tested by `FileAssert_Zip`.
