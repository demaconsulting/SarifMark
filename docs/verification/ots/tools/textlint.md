## TextLint

### Verification Approach

TextLint is verified through its built-in `--validate` self-validation mechanism. The quality-checks job runs
`dotnet textlint --validate --results artifacts/textlint-self-validation.trx` and then `lint.ps1 -All`, which runs
`dotnet textlint` against the real repository and fails the build on any reported misspelling.

### Test Environment

Tests require:

- A writable temporary directory for output files.
- No network access.

### Acceptance Criteria

The six self-validation scenarios below must pass with zero failures.

### Test Scenarios

**TextLintTool_CheckCleanFile**: Checks a correctly spelled file and confirms no findings and exit code 0.
This scenario is tested by `TextLintTool_CheckCleanFile`.

**TextLintTool_CheckMisspelling**: Checks a file with a misspelled word and confirms the word is reported.
This scenario is tested by `TextLintTool_CheckMisspelling`.

**TextLintTool_CheckSettingsFile**: Checks with a settings file and confirms its settings are applied.
This scenario is tested by `TextLintTool_CheckSettingsFile`.

**TextLintTool_CheckGlobsReplaceFiles**: Checks with configured globs and confirms they select the files that are
checked. This scenario is tested by `TextLintTool_CheckGlobsReplaceFiles`.

**TextLintTool_CheckOverrides**: Checks with per-file overrides and confirms they apply to the matching files.
This scenario is tested by `TextLintTool_CheckOverrides`.

**TextLintTool_CheckTechnicalTerms**: Checks a file that uses configured technical terms and confirms they are accepted.
This scenario is tested by `TextLintTool_CheckTechnicalTerms`.
