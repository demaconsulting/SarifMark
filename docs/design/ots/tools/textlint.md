## TextLint

TextLint (`DemaConsulting.TextLint.Tool`) is the tool that spell-checks the text files of the repository.

### Purpose

TextLint was chosen because it reads its file globs, overrides, and dictionary of technical terms from
`.textlint.yaml` and runs on .NET, so spell checking needs no Node.js environment.

### Features Used

- **Spell checking** of the configured files (`dotnet textlint`).
- **Configuration** of globs, overrides, and technical terms in `.textlint.yaml`.
- **Self-validation** (`--validate`).

### Integration Pattern

TextLint is invoked as a .NET tool restored from the tool manifest:

1. `lint.ps1` runs `dotnet textlint` and fails the lint gate on any reported misspelling.
2. The quality-checks job runs `dotnet textlint --validate --results artifacts/textlint-self-validation.trx`
   to collect self-validation evidence.

No application-level code in SarifMark references TextLint.
