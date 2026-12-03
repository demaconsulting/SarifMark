## LintMark

LintMark (`DemaConsulting.LintMark`) is the tool that lints and auto-fixes the Markdown files of the
repository.

### Purpose

LintMark was chosen because it reads its rules from `.lintmark.yaml`, can rewrite fixable problems to the
canonical form, and runs on .NET, so Markdown linting needs no Node.js environment.

### Features Used

- **Markdown linting** against the rules in `.lintmark.yaml` (`dotnet lintmark`).
- **In-place repair** of fixable problems (`--fix`).
- **Self-validation** (`--validate`).

### Integration Pattern

LintMark is invoked as a .NET tool restored from the tool manifest:

1. `lint.ps1` runs `dotnet lintmark` and fails the lint gate on any reported problem.
2. `fix.ps1` runs `dotnet lintmark --fix` on the changed Markdown files, or on the whole repository.
3. The quality-checks job runs `dotnet lintmark --validate --results artifacts/lintmark-self-validation.trx`
   to collect self-validation evidence.

No application-level code in SarifMark references LintMark.
