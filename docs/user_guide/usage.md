# Usage

## Getting Started

After a **global** installation (`dotnet tool install --global`) the `sarifmark` command is
available from any terminal without a path qualifier. After a **local** installation the tool
must be invoked with `dotnet tool run sarifmark` (or the equivalent `dotnet sarifmark` shorthand,
which is a standard .NET local-tool invocation available in any shell or terminal where the .NET SDK is installed).

Generate a markdown report from a SARIF file:

```shell
sarifmark --sarif analysis.sarif --report report.md
```

Display the installed version:

```shell
sarifmark --version
```

Display the short usage text:

```shell
sarifmark --help
```

The usage text ends with a pointer to the built-in help.

## Built-in Help

The `help` command prints help topics that explain each task with worked examples, for people and
for AI agents that have only the installed tool. List the topics, then print one with its examples:

```shell
sarifmark help
sarifmark help getting-started
```

Add `--search <words>` to find a topic, `--example <name>` to print one example of a topic, and
`--json` to get any help answer as JSON. `help` is a command, not an option: it must be the first
argument, and `--silent` and `--log` do not apply to it. An unknown topic or a wrong help argument
prints a hint and exits with code 2 (see *Exit Codes*).

## Command-Line Options

| Option | Description |
| --- | --- |
| `-v`, `--version` | Display version information |
| `-?`, `-h`, `--help` | Display the help message |
| `--silent` | Suppress console output |
| `--validate` | Run built-in self-validation tests |
| `--results <file>` | Write validation results to a file (`.trx` or `.xml` format) |
| `--enforce` | Return a non-zero exit code if issues are found in the SARIF file |
| `--log <file>` | Write console output to a log file |
| `--sarif <file>` | SARIF file to process (required for analysis) |
| `--exclude <glob>` | Exclude findings whose file location matches the given glob pattern; may be repeated |
| `--report <file>` | Export analysis results to a markdown file |
| `--depth <depth>` | Markdown header depth for the report (default: `1`; range: `1`–`6`, i.e. `#` to `######`) |
| `--heading <text>` | Custom heading for the report (default: `[ToolName] Analysis`) |
| `--report-depth <depth>` | Deprecated alias for `--depth` (supported for backwards compatibility) |
| `--result <file>` | Deprecated alias for `--results` (supported for backwards compatibility) |

## Common Usage Patterns

### Generate a Basic Report

```shell
sarifmark --sarif codeql-results.sarif --report quality-report.md
```

### Custom Heading

```shell
sarifmark --sarif analysis.sarif --report report.md --heading "Security Analysis Results"
```

The heading is written to the report exactly as given, so it can use Markdown formatting such as
`--heading "Results for *main*"`. The default heading, `[ToolName] Analysis`, comes from the SARIF file and is
escaped like other SARIF text (see *Special Characters*).

### Adjust Header Depth

Use `--depth` when embedding the report inside a larger document that already has top-level headings:

```shell
sarifmark --sarif analysis.sarif --report report.md --depth 2
```

### Enforce Quality Gates

Return a non-zero exit code when the SARIF file contains issues, causing the CI pipeline to fail:

```shell
sarifmark --sarif analysis.sarif --report report.md --enforce
```

### Filtering Out Generated Code

Static analysis tools such as CodeQL often analyze generated or compiled output alongside
hand-written source (for example `bin`/`obj` directories produced by a build). Use one or more
`--exclude` parameters to drop findings whose file location matches a glob pattern, before the
findings reach `--enforce` or the generated report:

```shell
sarifmark --sarif codeql-results.sarif --report quality-report.md --exclude "**/bin/**" --exclude "**/obj/**"
```

Each `--exclude` parameter accepts one glob pattern and may be repeated to supply multiple
patterns. A finding is excluded when its file location matches any of the supplied patterns.
Findings with no file location are never excluded, since they cannot be matched against a glob.

### Self-Validation

Run the built-in validation suite to confirm that SarifMark is working correctly in the current
environment. Results can be written to a `.trx` (Visual Studio Test Results) or `.xml` file for
pipeline consumption:

```shell
sarifmark --validate --results validation.trx
sarifmark --validate --results validation.xml
```

A passing validation run writes a report similar to:

```text
# DEMA Consulting SarifMark

| Information         | Value                                              |
| :------------------ | :------------------------------------------------- |
| SarifMark Version   | <version>                                          |
| Machine Name        | <machine-name>                                     |
| OS Version          | <os-version>                                       |
| DotNet Runtime      | <dotnet-runtime-version>                           |
| Timestamp           | <timestamp> UTC                                    |

✓ SarifMark_SarifReading - Passed
✓ SarifMark_MarkdownReportGeneration - Passed
✓ SarifMark_Enforcement - Passed

Total Tests: 3 / Passed: 3 / Failed: 0
```

### Silent Mode with Log File

Suppress console output and redirect all output to a log file for automated pipelines:

```shell
sarifmark --sarif analysis.sarif --report report.md --silent --log sarifmark.log
```

Argument errors are found before `--silent` and `--log` take effect, so they are always printed and never
logged. Errors found later, such as a report or results file that cannot be written, follow `--silent` and
`--log`: they are hidden from the console by `--silent`, written to the log file by `--log`, and still give
exit code 1.

The folders of the `--log`, `--report`, and `--results` files are created when they do not exist, for example
with `--report artifacts/reports/codeql.md`.

## Integration Examples

### GitHub Actions CI/CD

The following workflow runs CodeQL analysis and then generates a markdown report with SarifMark:

```yaml
- name: Initialize CodeQL
  uses: github/codeql-action/init@v3
  with:
    languages: csharp

- name: Perform CodeQL Analysis
  uses: github/codeql-action/analyze@v3
  with:
    output: codeql-results.sarif

- name: Install SarifMark
  run: dotnet tool install --global DemaConsulting.SarifMark

- name: Generate Report
  run: sarifmark --sarif codeql-results.sarif --report codeql-report.md --enforce
```

### Multiple SARIF Files

SarifMark processes one SARIF file per invocation. To report on results from multiple tools, run
the command once for each file:

```shell
sarifmark --sarif codeql.sarif   --report codeql-report.md
sarifmark --sarif sonarqube.sarif --report sonarqube-report.md
```

When a SARIF file contains results from multiple runs (multiple tools in a single file), SarifMark
generates indexed headings such as `Analysis (#1)` and `Analysis (#2)` to distinguish each run.

## Report Format

Generated markdown reports include the following sections for each run in the SARIF file:

- **Tool Information**: The name and version of the analysis tool that produced the results.
- **File Count**: The total number of files analyzed.
- **Summary**: A total count of issues found.
- **Issue Details**: For each finding — file location, line number, severity, rule ID, and message.

### Special Characters

SarifMark shows text from the SARIF file as it is written. Tool names and versions, file locations,
severities, rule IDs, messages, and link text are written with a backslash before each character that has a meaning
in Markdown: ``\ ` * _ { } [ ] < > # | ~ ^ $ & ! @``, plus a list or heading marker at the start of a line (including
Pandoc letter list markers such as `a.` or `iv)`). A renderer such as GitHub or Pandoc then shows
`IReadOnlyList<Double>` and `__init__.py` unchanged, instead of dropping the `<Double>` as HTML or showing `init` in
bold, and does not read `@name` as a Pandoc citation. The raw Markdown therefore contains backslashes, for example:

```markdown
src/pkg/\_\_init\_\_.py(3): warning \[py/unused-import\] Import of 'os' is not used.
```

A line break in a SARIF message is written as a space, so each finding stays on one line. Other punctuation, such as
`-`, `.`, `/`, `(`, and `)`, is left as is so that paths and rule IDs stay readable.

Known limitations: some renderer features are not prevented, so the rendered text can differ from the SARIF text.
Pandoc's smart punctuation shows `--` as a dash, `...` as an ellipsis, and straight quotes as curly quotes. GitHub
replaces emoji codes such as `:warning:` with an emoji and turns `@mentions`, issue references such as `#12`, and bare
URLs or e-mail addresses into links. The characters are still written with a backslash where they are in the list
above, but GitHub may still apply these features.

### Links in Messages

SARIF messages can embed links written `[text](target)`. The target is either the `id` of one of the result's
`relatedLocations` or a URI. SarifMark rewrites them so the report never contains a link to a target that does not
exist (a link checker such as PrintMark `--strict` would reject it):

- `[text](1)` when `relatedLocations` has `id` 1 becomes `text (src/File.cs(142))`: the location, in the same format
  as the finding's own location.
- `[text](1)` when there is no such related location becomes `text`.
- `[text](https://example.com/page)` (also `http`, `ftp`, `mailto`) stays a real link to the same URI. An `&` in the
  URI is written as `&amp;` in the Markdown, which renderers show as `&`.
- `[text](docs/page.md)` or any other URI becomes ``text (`docs/page.md`)``: the URI is shown as code, not a link.
- `\[` or `\]` is a literal bracket.

Square brackets in message text are written with a backslash (`\[`, `\]`) in the Markdown, which displays them
unchanged but stops them from being read as links, and link text is escaped like other text. A URI shown as code is
not escaped, because code is always displayed as written. A relative URI is not turned into a link because it would
point into whatever document the report is later included in, where its target does not exist.

## SARIF Versions

SarifMark is written for SARIF 2.1.0. A file that declares another version is still read, because most versions
share the parts SarifMark uses, but SarifMark prints a warning to standard error:

```text
Warning: SARIF version '2.0.0' is not 2.1.0; the report may be incomplete.
```

The warning does not change the exit code. Like errors, it is hidden by `--silent` and kept in the `--log` file. A
file without a `version` property, without a non-empty `runs` array, or without `tool.driver` in a run is still an
error. Control characters in the declared version, such as an escape character, are shown in the warning as a
`\uXXXX` code, for example `\u001B`, so that they cannot change the terminal display.

## Exit Codes

| Code | Meaning |
| --- | --- |
| `0` | Success — processing completed without errors |
| `1` | Error — invalid arguments, file not found, or processing error |
| `2` | Unknown help topic or wrong `help` argument |
| Non-zero (with `--enforce`) | Issues found in the SARIF file |
