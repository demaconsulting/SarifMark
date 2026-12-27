## SbomMark

This document describes the integration and usage design for the `SbomMark` OTS software item.

### Purpose

SbomMark (`DemaConsulting.SbomMark.MSBuild` and `DemaConsulting.SbomMark.Tool`) is chosen to give the
SarifMark tool package its software bill of materials (SBOM): a CycloneDX 1.6 and an SPDX 2.3 document that
describe the package, the components it contains, and the files it ships. Consumers of the package
can use them to inventory its dependencies and match them against vulnerability data.

### Features Used

- Generation of the SBOMs during `dotnet pack`, embedded in the package at
  `_manifest/cyclonedx_1.6/manifest.cdx.json` and `_manifest/spdx_2.3/manifest.spdx.json`
- Package verification (`sbommark verify`), which compares every file of the package with the files
  that the SBOM lists
- Conformance checking (`sbommark check --profile ntia-2021`), which evaluates the SBOM against the
  NTIA 2021 minimum elements; an informational check against the `bsi-tr-03183-2` profile reports the BSI
  TR-03183-2 status and never fails the build
- Extraction (`sbommark extract`), which writes the embedded SBOMs next to the package as standalone files that
  carry the SHA-512 of the package, so the release can attach them as assets
- Dependency report (`sbommark report`), which writes the shipped and the build-time components of the package
  as Markdown for the Build Notes
- Built-in self-validation suite (`--validate`)

### Integration Pattern

The MSBuild extension is a build-time package reference of the tool project (`PrivateAssets="all"`), so it never becomes
a dependency of the tool package. The tool project sets no SBOM supplier property: the package name and version come
from the nuspec of the package, and the supplier defaults to the package authors. The SBOM identity (the SPDX document
namespace and the CycloneDX serial number) is applied at pack time: it is random for every pack, under the namespace
base of the repository. It sets `SbomMarkConformance` to `ntia-2021`, so that `dotnet pack` evaluates the same
conformance profile as the CI gate, `SbomMarkRandomIdentity` to `true`, and `SbomMarkNamespaceBaseUri` to the SBOM
namespace of the repository. It also lists `SBM3046` and `SBM3049` in `WarningsNotAsErrors`, so that a stale license
review stays a visible warning instead of failing the build. The tool is multi-targeted, so the package ships one
runtime folder per target framework, and every shipped binary is recorded under the component that brought it. The
project references no sibling projects, so it needs neither bundled assets nor a list of published projects.

The `sbommark` command is also consumed as a dotnet tool restored from the tool manifest. The CI build job runs
`dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx` before the build. After `dotnet pack`
it loops over the packages in `src/DemaConsulting.SarifMark/bin/Release/*.nupkg` and, for each one, runs
`dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`, which fail the build on
any finding. A further informational step runs `dotnet sbommark check <package> --profile bsi-tr-03183-2` for each
package and never fails the job. `dotnet sbommark extract <package> --output src/DemaConsulting.SarifMark/bin/Release`
then writes the standalone SBOMs next to each package, and the job uploads them with the package so that the release
attaches them as assets. The build job also runs
`dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`, which asserts that the package contains
both SBOMs and that the extraction wrote exactly one standalone SBOM of each format, and stores the results as OTS
evidence. The build-docs job downloads the package of the Ubuntu build, which the release publishes, and runs
`dotnet sbommark report <package> --depth 1 --dependencies all --group license --build-dependencies` into
`docs/build_notes/generated/sbom.md`, which the Build Notes include. Each invocation is a single process call with no
persistent state.

The shipped third-party packages carry reviewed concluded licenses in the SBOMs: the tool project states
each review with a `SbomMarkConclude` item (package, reviewed version range, declared license, concluded
license, and reason), so a changed license or a version outside the reviewed range (the next major version, or
the next minor version for 0.x packages) surfaces as a build warning until it is reviewed again.

The tool project sets `SbomMarkDecorationFile` to `sbom-decoration.yaml`, which credits Simon Cropp as the
supplier and manufacturer of the source-only Polyfill package, whose nuspec names only the package as its author,
and records the upstream source repository and a description of the package.

The SBOMs are part of the package that the `integration-test` and `build-docs` jobs install and run, so
installing SarifMark from the package built by the same run is unaffected by them.
