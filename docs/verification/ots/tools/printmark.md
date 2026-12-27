## PrintMark

### Verification Approach

PrintMark is used in the SarifMark CI pipeline to compile each Markdown document collection directly to a PDF
document, carrying the document metadata and content, and to draw the diagrams and pictures referenced by the
Markdown into the PDF. It is verified by two layers of evidence from the CI build-docs job.

First, before the first document is compiled, the job runs
`dotnet printmark --validate --results artifacts/printmark-self-validation.trx`, which exercises PrintMark's
built-in self-validation suite and records the results for ReqStream.

Second, each document collection is compiled with `--strict`, which fails the build on errors and on the warnings that
strict mode turns into errors, such as a broken link, a missing or unreadable picture, or a project or theme warning,
and writes no PDF; some layout and content warnings (for example PM0004, PM0007, and PM0011) remain non-fatal warnings
under `--strict` and still exit 0. FileAssert assertions then confirm that each PDF output file exists, carries the
expected title, author, and subject metadata, has the minimum page count, and includes expected document content. For
the design and user guide PDFs they also confirm that the text contains no `[Image:` placeholder, which PrintMark writes
for a diagram or picture it cannot find or read.

The requirements and trace matrix PDF documents are compiled in two passes: pass 1 compiles them from the
evidence generated so far and FileAssert asserts them, ReqStream `--enforce` then consumes that result together with
the other evidence, and pass 2 compiles and asserts the final documents again.

### Test Environment

Tests require:

- No network access; the self-validation compiles a built-in sample and the documents are compiled from the
  repository sources.
- A writable output directory for the generated PDF files.

### Acceptance Criteria

The `PrintMark_CompileSample` self-validation scenario must pass, and every FileAssert scenario below must pass with
exit code 0 and zero failures.

### Test Scenarios

**PrintMark_CompileSample**: PrintMark self-validation compiles a built-in Markdown sample into a PDF file and
confirms the file starts with the PDF signature, has at least one page, and raised no warning.
This scenario is tested by `PrintMark_CompileSample`.

**PrintMark_BuildNotesPdf**: PrintMark compiles the build-notes Markdown collection to a PDF file; FileAssert
assertions confirm the output file exists, carries the expected metadata, contains at least one page, and includes
expected build content, including the SBOM section ("Dependency Report", "Shipped Components", and a shipped component).
This scenario is verified by FileAssert assertions in the CI pipeline.

**PrintMark_CodeQualityPdf**: PrintMark compiles the code-quality report Markdown collection to a PDF file;
FileAssert assertions confirm the output file exists, carries the expected metadata, contains at least one page, and
includes expected code-quality content. This scenario is verified by FileAssert assertions in the CI pipeline.

**PrintMark_ReviewPlanPdf**: PrintMark compiles the review-plan Markdown collection to a PDF file; FileAssert
assertions confirm the output file exists, carries the expected metadata, contains at least one page, and includes
expected review-plan content. This scenario is verified by FileAssert assertions in the CI pipeline.

**PrintMark_ReviewReportPdf**: PrintMark compiles the review-report Markdown collection to a PDF file; FileAssert
assertions confirm the output file exists, carries the expected metadata, contains at least one page, and includes
expected review-report content. This scenario is verified by FileAssert assertions in the CI pipeline.

**PrintMark_DesignPdf**: PrintMark compiles the design document Markdown collection, including the SysML2 views and
the architecture picture, to a PDF file; FileAssert assertions confirm the output file exists, carries the expected
metadata, contains at least three pages, includes expected design content, and contains no placeholder for a
diagram or picture that PrintMark could not find or read. This scenario is verified by FileAssert assertions in the
CI pipeline.

**PrintMark_VerificationPdf**: PrintMark compiles the verification document Markdown collection to a PDF file;
FileAssert assertions confirm the output file exists, carries the expected metadata, contains at least three pages,
and includes expected verification content. This scenario is verified by FileAssert assertions in the CI pipeline.

**PrintMark_UserGuidePdf**: PrintMark compiles the user-guide Markdown collection, including the workflow picture,
to a PDF file; FileAssert assertions confirm the output file exists, carries the expected metadata, contains at
least three pages, includes expected user-guide content, and contains no placeholder for a picture that PrintMark
could not find or read. This scenario is verified by FileAssert assertions in the CI pipeline.

**PrintMark_RequirementsPdf**: PrintMark compiles the generated requirements document into a PDF file with the
expected metadata, at least one page, and the expected content. This scenario is verified by FileAssert assertions
in the CI pipeline.

**PrintMark_TraceMatrixPdf**: PrintMark compiles the generated trace matrix into a PDF file with the expected
metadata, at least one page, and the expected content. This scenario is verified by FileAssert assertions in the
CI pipeline.
