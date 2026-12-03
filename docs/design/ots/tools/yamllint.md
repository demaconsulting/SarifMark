## YamlLint

YamlLint (`DemaConsulting.YamlLint.Tool`) is the tool that lints and auto-fixes the YAML files of the
repository (workflows, requirements, review, and tool configuration).

### Purpose

YamlLint was chosen because it reads the existing `.yamllint.yaml` unchanged and runs on .NET, so the
toolchain needs no Python environment.

### Features Used

- **YAML linting** against the rules in `.yamllint.yaml` (`dotnet yamllint .`).
- **In-place repair** of fixable problems with LF line endings (`--fix`).
- **Self-validation** (`--validate`).

### Integration Pattern

YamlLint is invoked as a .NET tool restored from the tool manifest:

1. `lint.ps1` runs `dotnet yamllint .` and fails the lint gate on any reported problem.
2. `fix.ps1` runs `dotnet yamllint --fix` on the changed YAML files, or on the whole repository.
3. The `ignore` globs of `.yamllint.yaml` exclude vendored and generated YAML in both cases.
4. The quality-checks job runs `dotnet yamllint --validate --results artifacts/yamllint-self-validation.trx`
   to collect self-validation evidence.

No application-level code in SarifMark references YamlLint.
