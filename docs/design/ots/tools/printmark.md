## PrintMark

PrintMark (`DemaConsulting.PrintMark.Tool`) is the CI tool that compiles the Markdown source
documents of each SarifMark documentation collection directly into a tagged PDF/UA and PDF/A-3u
PDF document for inclusion in the release artifacts. It combines multiple Markdown files —
including the introduction, design sections, and generated reports — into a single numbered
document with a cover and a table of contents.

### Purpose

PrintMark was chosen because it compiles Markdown to the final PDF in one step: it needs no
intermediate HTML stage, no HTML template, and no filter, and it draws Mermaid, PlantUML,
Vega-Lite, and SVG diagrams itself. Each documentation collection is therefore delivered as a
final PDF artifact by one tool. The `DemaConsulting.PrintMark.Tool` package provides a consistent
.NET tool installation and invocation pattern aligned with the rest of the Continuous Compliance
toolchain.

### Features Used

- **Project-file driven compilation** — each documentation collection folder has a
  `printmark.yaml` project file that lists the ordered Markdown files, the cover, contents, and
  content parts, the document metadata, and the output settings.
- **Shared house theme** — every project file uses the DEMA Consulting theme
  (`docs/theme/dema.theme.yaml`).
- **Numbered headings and table of contents** — PrintMark numbers the headings and generates a
  linked table of contents from the heading structure.
- **Metadata overrides** — the version and date of the build are given on the command line
  (`--meta version` and `--meta date`).
- **Strict mode** — `--strict` fails the build on errors and on the warnings that strict mode turns into errors,
  such as a broken link, a missing or unreadable picture, or a project or theme warning; some layout and content
  warnings (for example PM0004, PM0007, and PM0011) remain non-fatal warnings under `--strict` and still exit 0.
- **PDF/A-3u output** with a tagged PDF/UA structure.
- **Native drawing of diagrams and pictures** — Mermaid diagrams, the SVG views that SysML2Tools
  renders, and the SVG and PNG pictures in `docs/images/` are drawn into the PDF. Pictures are
  found through the `resource-path` of the project file: the design project lists `generated`
  (the SysML2Tools views) and `../images`, and the user guide project lists `../images`.
- **Self-validation** — the `--validate --results` flags run PrintMark's built-in
  self-validation suite and write the results to a test-results file.

### Integration Pattern

PrintMark is invoked as a .NET tool from CI pipeline steps in the build-docs job:

1. The pipeline installs the tool via `dotnet tool restore`.
2. Before the first document is compiled, the pipeline invokes
   `dotnet printmark --validate --results artifacts/printmark-self-validation.trx` to collect
   self-validation evidence.
3. For each documentation collection (build notes, code quality, review plan, review report,
   design, verification, user guide, requirements, and trace matrix), a pipeline step invokes:

   ```bash
   dotnet printmark --project docs/{collection}/printmark.yaml --strict \
     --meta version=<version> --meta date=<yyyy-MM-dd> \
     --output "docs/generated/SarifMark {Document}.pdf"
   ```

   The output file name is given on the command line because the project files do not set
   `output`. Paths in a project file are relative to the folder of the project file. The requirements and
   trace matrix collections are compiled in two passes, because the evidence for them exists only after they
   are compiled: pass 1 compiles them from the evidence generated so far and FileAssert asserts the PDFs,
   then ReqStream `--enforce` consumes that evidence and the two collections are compiled and asserted
   again.
4. FileAssert subsequently validates each generated PDF file for existence, metadata, page
   count, and content.
5. The generated PDF files are published as release artifacts.

No application-level code in SarifMark references PrintMark directly.
