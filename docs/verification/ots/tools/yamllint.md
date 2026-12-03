## YamlLint

### Verification Approach

YamlLint is verified through its built-in `--validate` self-validation mechanism. The quality-checks job runs
`dotnet yamllint --validate --results artifacts/yamllint-self-validation.trx` and then `lint.ps1 -All`, which runs
`dotnet yamllint .` against the real repository and fails the build on any reported problem.

### Test Environment

Tests require:

- A writable temporary directory for output files.
- No network access.

### Acceptance Criteria

The four self-validation scenarios below must pass with zero failures.

### Test Scenarios

**YamlLintTool_LintDetectsProblems**: Lints a file with trailing spaces and an over-long line and confirms both problems
are reported with exit code 1. This scenario is tested by `YamlLintTool_LintDetectsProblems`.

**YamlLintTool_LintAcceptsCleanFile**: Lints a clean file and confirms no output and exit code 0.
This scenario is tested by `YamlLintTool_LintAcceptsCleanFile`.

**YamlLintTool_LintHonorsConfiguration**: Lints with a configuration that makes one rule a warning and disables another
and confirms the configured levels apply. This scenario is tested by `YamlLintTool_LintHonorsConfiguration`.

**YamlLintTool_FixRepairsProblems**: Runs `--fix` on a copy of a file with two problems and confirms both are repaired
and the file then lints clean. This scenario is tested by `YamlLintTool_FixRepairsProblems`.
