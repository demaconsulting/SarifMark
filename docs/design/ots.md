# OTS Dependencies

SarifMark uses three runtime OTS items and sixteen OTS tools.

## Runtime OTS Items

Runtime OTS items are linked into the tool and ship with it. They are parts of the system in
`docs/sysml2/model/ots.sysml`, each unit that uses one declares a dependency on it, and their design
documents are in `ots/`:

- DemaConsulting.HelpCards (*help-cards.md*) — built-in help library, used by `HelpCommand`
- DemaConsulting.TestResults (*test-results.md*) — test-result serialization library, used by `Validation`
- Microsoft.Extensions.FileSystemGlobbing (*filesystem-globbing.md*) — glob-matching library, used by
  `SarifResults`

## OTS Tools

OTS tools build, test, and document the tool but never ship. They are parts of the `Toolchain` in
`docs/sysml2/model/tools.sysml`, and their design documents are in `ots/tools/`:

![OTS Tools](ToolchainView.svg)

- BuildMark (*buildmark.md*) — build-notes documentation tool
- CanvasNet (*canvasnet.md*) — diagram and image rendering tool
- FileAssert (*fileassert.md*) — document assertion tool
- LintMark (*lintmark.md*) — Markdown lint and auto-fix tool
- Pandoc (*pandoc.md*) — Markdown-to-HTML conversion tool
- ReqStream (*reqstream.md*) — requirements traceability tool
- ReviewMark (*reviewmark.md*) — file review enforcement tool
- SbomMark (*sbommark.md*) — package SBOM generation and checking tool
- SonarMark (*sonarmark.md*) — SonarCloud quality report tool
- SonarScanner (*sonarscanner.md*) — SonarCloud analysis scanner
- SysML2Tools (*sysml2tools.md*) — architecture model validation and diagram rendering tool
- TextLint (*textlint.md*) — spell-check tool
- VersionMark (*versionmark.md*) — tool-version documentation tool
- WeasyPrint (*weasyprint.md*) — HTML-to-PDF conversion tool
- xUnit v3 (*xunit-v3.md*) — unit-testing framework
- YamlLint (*yamllint.md*) — YAML lint and auto-fix tool

The repository's own CodeQL results are converted by the SarifMark built in the same CI run, after its tests and
self-validation pass, so SarifMark is not an OTS tool or dependency of itself. DocDown, in the tool manifest for the
development agents' `docdown` skill, is never run by the build or CI and is not modeled as an OTS tool.

## Selection Criteria

OTS items are selected according to the following criteria:

All OTS packages must carry an OSI-approved open-source license that is compatible with
the MIT License under which SarifMark is distributed. Each package must demonstrate
active maintenance through regular releases and publicly available source code.

DEMA Consulting pipeline tools (BuildMark, CanvasNet, DemaConsulting.TestResults, FileAssert, LintMark, Pandoc,
ReqStream, ReviewMark, SbomMark, SonarMark, SysML2Tools, TextLint, VersionMark, WeasyPrint, YamlLint) are preferred
because they are designed specifically for the Continuous Compliance workflow and provide documented compliance evidence
that integrates directly with the project's traceability pipeline.

Testing framework selection (xUnit v3) is based on native TRX output support, compatibility
with the VSTest adapter required by ReqStream, and the established ecosystem around xUnit
in the .NET community.

Microsoft.Extensions.FileSystemGlobbing is selected because it is the Microsoft-owned
globbing engine already used throughout the .NET ecosystem, giving users glob semantics
they are already familiar with and avoiding hand-rolled glob parsing logic within
SarifMark.

DemaConsulting.HelpCards is selected because it serves the built-in `help` command from
Markdown cards embedded in the tool assembly, and ships the test helpers that validate the
cards and run their command examples against the built tool.

## Version Management Policy

OTS package versions are managed through Dependabot pull requests for NuGet
packages. The local tool manifest (`.config/dotnet-tools.json`) pins all .NET tool
versions; upgrades are applied by updating the manifest entry and re-running
`dotnet tool restore`.

Version numbers are not recorded in design documentation; version information is captured
in the project SBOM produced by the CI pipeline. Major version upgrades trigger a design
review to assess whether the integration pattern documented in `ots/{item}.md` or
`ots/tools/{tool}.md` remains accurate. .NET tool versions are pinned in the local tool manifest.

## General Integration Approach

All OTS items are consumed as CLI tools invoked from CI/CD pipeline scripts, as a NuGet
package referenced directly by the main project (DemaConsulting.TestResults, used by the
SelfTest subsystem to collect and serialize self-validation results; Microsoft.Extensions.FileSystemGlobbing,
used by `SarifResults.Exclude` to filter findings by glob pattern; DemaConsulting.HelpCards, used by
`HelpCommand` to serve the built-in help), or as a NuGet package
referenced by the test project (xUnit v3). No wrapper classes are introduced at the
application level; tools are invoked directly via `dotnet tool run` or their shell
command, and packages are referenced through standard NuGet project references.

Each tool reads its configuration from a dedicated file (e.g., `.reviewmark.yaml` for
ReviewMark, `requirements.yaml` for ReqStream) or receives all parameters from the
pipeline script. Errors are propagated through non-zero exit codes and surfaced as
CI pipeline step failures.

## Qualification Strategy

Runtime OTS items are qualified by the integration and unit tests in the
`test/DemaConsulting.SarifMark.Tests/` project that exercise the features SarifMark uses; these tests
are linked to requirements via ReqStream and must pass in every CI run.

OTS tools are qualified by the evidence they produce in CI: their own self-validation results
(`--validate --results`), FileAssert assertions on the documents they produce, or, for the xUnit v3
test framework, the test run itself.

A passing CI build is itself evidence that all OTS items executed correctly within the
pipeline for the built version.
