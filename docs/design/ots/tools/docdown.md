## DocDown

DocDown (`DemaConsulting.DocDown.Tool`) is the tool that the development agents use to read PDF and
Microsoft Office documents.

### Purpose

DocDown was chosen because it extracts the text, tables, and images of PDF, Word, Excel, PowerPoint, and
Visio documents to Markdown on .NET, so the agents need no other document libraries.

### Features Used

- **Document extraction** to Markdown and PNG, through the `docdown` skill.
- **Self-validation** (`--validate`).

### Integration Pattern

DocDown is invoked as a .NET tool restored from the tool manifest:

1. The development agents run it through the `.github/skills/docdown` skill when a task needs a reference
   document; it is not part of the build.
2. The quality-checks job runs `dotnet docdown --validate --results artifacts/docdown-self-validation.trx`
   to collect self-validation evidence.

No application-level code in SarifMark references DocDown.
