# FAQ

## Frequently Asked Questions

### What is SARIF?

SARIF (Static Analysis Results Interchange Format) is an open standard for the output of static
analysis tools. It provides a common schema so that results from different tools can be consumed
by a single reader. See the [SARIF website](https://sarifweb.azurewebsites.net/) for the full
specification.

### Which tools produce SARIF output?

Many popular analysis tools support SARIF output, including CodeQL, SonarQube, ESLint, Pylint,
Semgrep, Checkmarx, and Trivy.

### Can I process multiple SARIF files in one run?

SarifMark processes one SARIF file per invocation. To report on multiple files, run the command
once for each file. If a single SARIF file contains results from multiple runs, SarifMark handles
them automatically and distinguishes each run with indexed headings.

### How do I use SarifMark in a CI/CD pipeline?

Refer to *Integration Examples* in the Usage section for a complete GitHub Actions workflow example.

### What does `--enforce` do?

The `--enforce` flag processes the SARIF file normally and generates the report, but returns a
non-zero exit code if any issues are found. This allows pipelines to fail automatically when
analysis detects problems.

### Why do I see findings for generated code (bin/obj) even though CodeQL has `paths-ignore` configured?

CodeQL's `paths-ignore` configuration controls which files are *extracted and analyzed* during the
build, not which findings are later reported in the SARIF output. If your analysis (or a tool
upstream of SarifMark) still analyzes generated or vendored code — for example a `bin` or `obj`
directory produced by a previous build step — those findings will appear in the SARIF file
regardless of `paths-ignore`. Use one or more `--exclude` parameters to drop findings whose file
location matches a glob pattern (such as `**/bin/**` or `**/obj/**`) before they reach `--enforce`
or the generated report, without needing an extra build step or reconfiguring the upstream
analysis tool. See *Filtering Out Generated Code* in the Usage section for an example.

### Can I customize the report output?

Yes. Use `--heading` to specify a custom top-level heading and `--depth` to set the markdown header
depth, which is useful when embedding the report inside a larger document.

### Which .NET versions are supported?

SarifMark supports .NET SDK 10.0 and 11.0.

### How do I update SarifMark?

Refer to *Updating* in the Installation section for global and local update commands.

## Troubleshooting

### SARIF File Not Found

Verify the path passed to `--sarif` is correct and that the file exists. Use an absolute path if
you are unsure of the current working directory.

### Invalid SARIF Format

Ensure the SARIF file conforms to the SARIF 2.1.0 specification. Run the file through the SARIF
validator at the SARIF website before passing it to SarifMark.

### SARIF Version Warning

`Warning: SARIF version '...' is not 2.1.0; the report may be incomplete.` means the file declares a SARIF version
other than 2.1.0. SarifMark reads the file anyway and the exit code is not changed, but parts that SarifMark expects
in SARIF 2.1.0 may be missing from the report. Configure the analysis tool to write SARIF 2.1.0 if it can.

### Backslashes in the Report

The report escapes Markdown characters in SARIF text with backslashes, such as `\_\_init\_\_.py` or `\[rule\]`, so
that a Markdown renderer shows the text exactly as written. View the report rendered, or read the SARIF file itself
when processing results in code.

### Missing `--sarif` Parameter

Analysis mode requires `--sarif`. Provide a valid SARIF file path or use `--validate` to run
self-validation without a SARIF file.

## Support

- **GitHub Issues**: <https://github.com/demaconsulting/SarifMark/issues>
- **GitHub Discussions**: <https://github.com/demaconsulting/SarifMark/discussions>
- **Documentation**: <https://github.com/demaconsulting/SarifMark>
