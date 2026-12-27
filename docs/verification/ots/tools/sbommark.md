## SbomMark

### Verification Approach

SbomMark is verified by three complementary layers of evidence. First, the CI build job runs
`dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`, exercising
SbomMark's built-in self-validation suite and recording the results for ReqStream.

Second, after `dotnet pack` the CI build job loops over the packages in
`src/DemaConsulting.SarifMark/bin/Release/*.nupkg` and, for each package it just built, runs
`dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`. Either
command exits with an error on any finding, so a package whose SBOMs do not match its files, or that
lacks an NTIA 2021 minimum element, fails the build. An informational step also runs
`dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package; it reports the BSI
TR-03183-2 status and never fails the job. A further step runs `dotnet sbommark extract <package> --output
src/DemaConsulting.SarifMark/bin/Release`, which writes the standalone SBOMs of each package.

Third, the CI build job runs `dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`,
which asserts that the package contains exactly one CycloneDX 1.6 and one SPDX 2.3 SBOM at their
standard paths and that the extraction wrote exactly one standalone CycloneDX and one SPDX SBOM named after the
package. The CI build-docs job runs `dotnet sbommark report` on the package, and FileAssert asserts that the
dependency report with its shipped and build-time sections reached `docs/build_notes/generated/sbom.md` and the
Build Notes PDF.

### Test Environment

Tests run in the CI build job on every operating system of the build matrix, after `dotnet pack`.

### Acceptance Criteria

All scenarios below must pass with zero failures.

### Test Scenarios

**SbomMarkTool_GenerateBothFormats**: SbomMark self-validation generates the SBOMs of a package and writes both
a CycloneDX and an SPDX document. This scenario is tested by `SbomMarkTool_GenerateBothFormats`.

**SbomMarkTool_VerifyPackage**: SbomMark self-validation verifies a package against its embedded SBOMs and reports
that the package matches them. This scenario is tested by `SbomMarkTool_VerifyPackage`.

**SbomMark_PackageSboms**: After `dotnet pack`, FileAssert checks the entries of the tool package: it contains one
`_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names CycloneDX and one
`_manifest/spdx_2.3/manifest.spdx.json` entry that names SPDX-2.3. This scenario is tested by
`SbomMark_PackageSboms`.

**SbomMarkTool_ExtractSidecars** and **SbomMarkTool_ExtractRoundTrip**: SbomMark self-validation extracts the SBOMs
of a package as standalone files and proves that they round-trip. These scenarios are tested by
`SbomMarkTool_ExtractSidecars` and `SbomMarkTool_ExtractRoundTrip`.

**SbomMark_ExtractedSboms**: After `sbommark extract`, FileAssert checks that exactly one standalone
`DemaConsulting.SarifMark.<version>.cdx.json` and one `.spdx.json` file exist beside the package and name
CycloneDX and SPDX-2.3. This scenario is tested by `SbomMark_ExtractedSboms`.

**SbomMarkTool_ReportDependencies**: SbomMark self-validation writes the dependency report of a package. This
scenario is tested by `SbomMarkTool_ReportDependencies`.

**SbomMark_ReportBuildDependencies**: FileAssert checks that the dependency report of the package built by CI has the
Dependency Report, Shipped Components, and Build-Time and Development Dependencies sections. This scenario is tested
by `SbomMark_ReportBuildDependencies`.
