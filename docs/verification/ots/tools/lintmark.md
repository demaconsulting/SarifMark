## LintMark

### Verification Approach

LintMark is verified through its built-in `--validate` self-validation mechanism. The quality-checks job runs
`dotnet lintmark --validate --results artifacts/lintmark-self-validation.trx` and then `lint.ps1 -All`, which runs
`dotnet lintmark` against the real repository and fails the build on any reported problem.

### Test Environment

Tests require:

- A writable temporary directory for output files.
- No network access.

### Acceptance Criteria

The four self-validation scenarios below must pass with zero failures.

### Test Scenarios

**LintMark_CleanFileNoFindings**: Lints a clean Markdown file and confirms no findings.
This scenario is tested by `LintMark_CleanFileNoFindings`.

**LintMark_ViolationsReported**: Lints a file with rule violations and confirms they are reported.
This scenario is tested by `LintMark_ViolationsReported`.

**LintMark_ConfigurationHonored**: Lints with a configuration file and confirms the configured rules apply.
This scenario is tested by `LintMark_ConfigurationHonored`.

**LintMark_FixRewritesToCanonicalForm**: Runs `--fix` on a file with fixable problems and confirms it is rewritten to
the canonical form. This scenario is tested by `LintMark_FixRewritesToCanonicalForm`.
