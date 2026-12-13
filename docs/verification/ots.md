# OTS Verification

## Verification Strategy

Each OTS item is verified according to its category. Runtime OTS items (DemaConsulting.HelpCards,
DemaConsulting.TestResults, and Microsoft.Extensions.FileSystemGlobbing) ship with the tool, have their
artifacts in `ots/`, and are verified through SarifMark's integration and unit tests. OTS tools never ship,
have their artifacts in `ots/tools/`, and are verified by the evidence they produce in CI, in one of three
categories:

1. **Self-validation output**: Tools that expose a `--validate` flag (BuildMark, CanvasNet, FileAssert, LintMark,
   ReqStream, ReviewMark, SbomMark, SonarMark, SysML2Tools, TextLint, VersionMark, YamlLint) are exercised through their
   own `--validate --results` self-validation as separate CI pipeline steps; the passing results confirm the tool is
   installed and the features the repository uses are operational.
2. **FileAssert assertions on produced documents**: Pandoc and WeasyPrint are verified via FileAssert
   assertions on the generated HTML and PDF files, and SonarScanner, which has no self-validation, via a
   FileAssert assertion on the SonarCloud report generated from the analysis it published.
3. **Framework operation**: xUnit v3 (the test framework) is verified implicitly — the test suite runs and produces
   passing results, confirming the framework discovers and executes tests correctly.

All verification evidence is collected from the official CI pipeline run. Local runs may not reproduce all evidence
due to environment dependencies (SonarCloud credentials, GitHub API tokens, etc.).

## Qualification Evidence

For each OTS item, the following evidence is collected during CI pipeline execution:

- **FileAssert**: The self-validation pipeline step invokes `fileassert --version` and `fileassert --help`; passing
  output confirms the tool is installed. Subsequent pipeline steps assert generated HTML and PDF output files meet
  structural and content requirements.
- **ReqStream**: The `--enforce` pipeline step completes with exit code 0, confirming that all requirements map to
  at least one passing test in the TRX result files.
- **Pandoc**: FileAssert assertions confirm that each generated HTML file exists, is non-trivial in size, contains
  a valid `<title>` element, and includes expected document content.
- **WeasyPrint**: FileAssert assertions confirm that each generated PDF file exists, is non-trivial in size,
  contains at least one page, and includes expected rendered text.
- **BuildMark**: The build-notes markdown file is present in the pipeline artifacts, confirming successful execution.
- **VersionMark**: The tool-versions markdown file is present, confirming all configured tool versions were captured.
- **SonarMark**: The code-quality markdown file is present, confirming successful SonarCloud connection and report
  generation.
- **ReviewMark**: Both the review plan and review report markdown files are present, confirming successful execution
  of both pipeline steps.
- **SysML2Tools**: The `dotnet sysml2tools --validate` self-validation step produces a TRX file confirming the
  tool's own lint and SVG-render self-tests pass; the build-docs job's `dotnet sysml2tools lint` and
  `dotnet sysml2tools render` steps against the real SarifMark model confirm the architecture model is free of
  syntax/reference errors and that every declared view is rendered to an SVG file consumed by the compiled
  Design document.
- **CanvasNet**: The `dotnet canvasnet --validate` step produces a TRX file confirming the Pandoc filter, SVG
  rendering, and image comparison self-tests pass; every compiled document then runs the CanvasNet Pandoc filter.
- **LintMark**: The `dotnet lintmark --validate` step produces a TRX file confirming the lint and fix self-tests
  pass; `lint.ps1 -All` then lints every Markdown file of the repository.
- **SonarScanner**: The FileAssert `SonarScanner_AnalysisPublished` assertion confirms the SonarCloud report
  generated from the published analysis contains the project analysis and its quality-gate status.
- **SbomMark**: The `dotnet sbommark --validate` step produces a TRX file confirming the SBOM generation and
  package verification self-tests pass; after `dotnet pack`, `sbommark verify` and `sbommark check --profile
  ntia-2021` pass for the package built by CI, and the FileAssert `SbomMark_PackageSboms` assertion confirms the
  package carries both the CycloneDX and the SPDX SBOM.
- **TextLint**: The `dotnet textlint --validate` step produces a TRX file confirming the spell-check self-tests
  pass; `lint.ps1 -All` then spell-checks the repository.
- **YamlLint**: The `dotnet yamllint --validate` step produces a TRX file confirming the lint and fix self-tests
  pass; `lint.ps1 -All` then lints every YAML file of the repository.
- **xUnit v3**: The test suite produces passing results across all test classes, and TRX result files are generated
  by `dotnet test --results-directory`, confirming test discovery, execution, and result serialization.
- **Microsoft.Extensions.FileSystemGlobbing**: Unit tests exercising `SarifResults.Exclude` construct real `Matcher`
  instances with real glob patterns and real candidate `Uri` values; passing results confirm the package matches,
  retains, and case-insensitively compares findings as documented in `docs/design/ots/filesystem-globbing.md`.
- **DemaConsulting.HelpCards**: Unit tests of `HelpCommand` drive the package with the cards embedded in the tool
  and validate the shipped catalog with warnings treated as errors; integration tests run the compiled tool with
  `help` arguments and run every command example of the cards, confirming the package serves, validates, and
  embeds the cards as documented in `docs/design/ots/help-cards.md`.

## Regression Approach

On any OTS item version upgrade, the CI pipeline is run in full. All three evidence categories are re-evaluated:

- Self-validation tests must pass.
- All CI pipeline steps that produce artifacts must complete without error.
- All FileAssert output assertions on generated HTML and PDF files must continue to hold.

If a tool upgrade changes its output format, API, or CLI interface in a way that affects verification evidence,
the corresponding verification evidence document (`docs/verification/ots[/tools]/{ots-name}.md`) is reviewed and updated
before the upgrade is accepted into the main branch.
