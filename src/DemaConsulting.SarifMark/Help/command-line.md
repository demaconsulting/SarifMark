---
title: Command-line options
summary: Every option of the tool, and the order in which a run handles them.
aliases:
  - options
  - flags
tags:
  - reference
order: 2
see-also:
  - quality-gates
  - troubleshooting
examples:
  - name: usage
    kind: command
    language: shell
    description: Print the short usage text. It ends with a pointer to this help.
    content: '{{tool}} --help'
    expect: "Run '{{tool}} help' for topics and examples."
  - name: silent-log
    kind: command
    language: shell
    description: Hide the console output and keep it in a log file.
    content: '{{tool}} --silent --log sarifmark.log --sarif results.sarif'
  - name: missing-value
    kind: command
    language: shell
    description: An option without its value is an error. Exits 1.
    content: '{{tool}} --sarif'
    exit: 1
    expect: '--sarif requires a filename argument'
---
Every operation is an option, and options may come in any order. The only command is `{{tool}} help`, which must be
the first argument and takes topic names. Common runs:

```shell
{{tool}} --sarif results.sarif --report report.md
{{tool}} --sarif results.sarif --exclude "**/obj/**" --enforce
{{tool}} --validate --results validation.trx
```

## Options

- -v, --version: Print only the version.
- -?, -h, --help: Print the short usage text.
- --silent: Hide console output. Errors still exit 1.
- --log FILE: Also write the output to a file, replacing it. A missing folder is created.
- --sarif FILE: The SARIF file to read ([[sarif-input]]).
- --report FILE: Write the findings as a Markdown report ([[reports]]).
- --heading TEXT: Heading of the report, written as given, so it can use Markdown. The default is `TOOL Analysis`,
  where TOOL is the name of the analyzer.
- --depth N: First heading level of a report, 1 to 6. The default is 1. --report-depth is an older name that still
  works.
- --exclude GLOB: Leave out findings in matching files. Repeatable ([[quality-gates]]).
- --enforce: Exit 1 when findings remain ([[quality-gates]]).
- --validate: Run the self-tests ([[self-validation]]).
- --results FILE: Write the self-test results as .trx or .xml. --result is an older name that still works.

## Order

--version, when all arguments are valid, prints only the version and skips everything else. Otherwise the tool prints
a banner, then handles the first of --help, --validate, and --sarif. A run with --silent and --log writes its output
to the log file only (example: [[#silent-log]]).

## Errors

An unknown argument, an option without its value, or a depth outside 1 to 6 prints `Error: ...` and exits 1 (example:
[[#missing-value]]). Another option of the tool is never taken as a value, so --exclude --enforce is a missing value.
These errors are found before --silent and --log take effect, so they are always printed and never logged. Errors
found later, such as a report that cannot be written, follow --silent and --log, and also exit 1.

The help command is not an option and must be the first argument. --silent and --log do not apply to it, and an
unknown topic exits 2.
