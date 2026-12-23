## FileAssert

FileAssert (`DemaConsulting.FileAssert`) is the CI tool used to validate generated documents
and build outputs against acceptance criteria. It asserts that each expected file exists and
contains the expected content, providing independent confirmation that the document generation
and build steps succeeded.

### Purpose

FileAssert was chosen because it provides a declarative, assertion-based approach to
output validation that integrates directly with the CI pipeline. It serves as the primary
evidence mechanism for the PrintMark and SonarScanner OTS items, and adds the package evidence
for SbomMark, by independently confirming that their output files are correct and complete.
FileAssert also provides self-validation evidence for its own tool qualification.

### Features Used

- **File existence assertion** — verifies that each expected output file has been created
  by the preceding pipeline step.
- **Text content assertion** — verifies that a file contains expected text strings (the
  SonarCloud report generated from the SonarScanner analysis and the SBOM entries of the
  package).
- **PDF assertion** — verifies that each PDF document compiled by PrintMark carries the
  expected title, author, and subject metadata, contains a minimum number of pages, includes
  expected text strings, and (for the design and user guide) contains no image placeholder,
  which PrintMark writes for a diagram or picture it cannot find or read.
- **Zip archive assertion** — verifies that the tool package contains the expected SBOM entries
  with the expected content.
- **Self-validation** — FileAssert's built-in self-validation suite confirms the tool is
  operational before relying on it for output assertions.

### Integration Pattern

FileAssert is invoked as a .NET tool from CI pipeline steps that follow document
generation and build steps. The tests are defined in `.fileassert.yaml` and tagged by group;
each CI step runs one group with `dotnet fileassert --results <file>.trx <tag>`:

1. The pipeline installs the tool via `dotnet tool restore`.
2. The build job asserts the SBOM entries of the package after `dotnet pack` (`sbommark` tag).
3. The build-docs job asserts each PDF document after PrintMark compiles it (the `build-notes`,
   `code-quality`, `code-review`, `design`, `verification`, and `user-guide` tags); the
   `code-quality` group also asserts the SonarCloud report generated from the SonarScanner
   analysis.
4. The `requirements` group asserts the Requirements and Trace Matrix PDFs after ReqStream has
   run, so its results are not evidence for any requirement.
5. A non-zero exit code from FileAssert causes the CI step to fail, blocking the
   pipeline.
6. The `--validate` flag runs FileAssert's built-in self-validation suite, confirming all
   advertised features are operational. The CI pipeline invokes
   `dotnet fileassert --validate --results {path}` to collect self-validation evidence.

No application-level code in SarifMark references FileAssert directly.
