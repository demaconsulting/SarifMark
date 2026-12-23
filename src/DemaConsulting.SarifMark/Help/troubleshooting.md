---
title: Errors and exit codes
summary: What the exit codes mean, and how to fix the common error messages.
aliases:
  - errors
  - exit-codes
tags:
  - troubleshooting
order: 7
see-also:
  - command-line
  - sarif-input
  - quality-gates
examples:
  - name: no-sarif
    kind: command
    language: shell
    description: A report without a SARIF file to read. Exits 1.
    content: '{{tool}} --report report.md'
    exit: 1
    expect: 'Error: --sarif parameter is required'
  - name: missing-file
    kind: command
    language: shell
    description: A SARIF file that does not exist. Exits 1.
    content: '{{tool}} --sarif missing.sarif'
    exit: 1
    expect: 'SARIF file not found'
  - name: broken
    kind: command
    language: shell
    description: A file that is not valid JSON. Exits 1.
    content: '{{tool}} --sarif broken.sarif'
    exit: 1
    expect: 'Invalid JSON in SARIF file'
  - name: unknown-option
    kind: command
    language: shell
    description: An unknown argument. Exits 1.
    content: '{{tool}} --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: silent-error
    kind: command
    language: shell
    description: An argument error is printed even with --silent. Exits 1.
    content: '{{tool}} --silent --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: unknown-topic
    kind: command
    language: shell
    description: A help topic that does not exist. Exits 2.
    content: '{{tool}} help no-such-topic'
    exit: 2
    expect: "Unknown help card 'no-such-topic'"
---
Read the exit code first, then find the message you see below and apply the fix after it.

- 0: Success.
- 1: An error, a failed self-test, or findings with --enforce.
- 2: A wrong help argument or an unknown help topic.

## Messages

- `--sarif parameter is required`: Every run other than --help, --version, and --validate reads a SARIF file. Add
  --sarif FILE (example: [[#no-sarif]]).
- `SARIF file not found`: The path is wrong. A relative path is relative to the current folder (example:
  [[#missing-file]]).
- `Invalid JSON in SARIF file`: The file is not JSON, often because the analyzer stopped early. Run the analyzer again
  (example: [[#broken]]).
- `Invalid SARIF file: ...`: The JSON lacks `version`, a non-empty `runs` array, or `tool.driver` ([[sarif-input]]).
- `Warning: SARIF version '...' is not 2.1.0`: The file declares another SARIF version. The tool reads it anyway and
  the exit code is not changed, but parts of what the tool expects in 2.1.0 may be missing from the report. Produce
  SARIF 2.1.0 if the analyzer can ([[sarif-input]]).
- `Issues found in SARIF file`: --enforce found findings ([[quality-gates]]).
- `Failed to write report`: The folder of --report cannot be created (a file has its name) or the file is locked.
- `Failed to open log file`: The folder of --log cannot be created (a file has its name) or the file is locked.
- `Unsupported argument`: A misspelled option, a stray value, or a help command that is not the first argument. Check
  the spelling (all options: [[command-line]]; example: [[#unknown-option]]).
- `requires a filename argument` and similar: The option needs a value, and the next argument is missing or is another
  option of the tool.
- `requires an integer between 1 and 6`: --depth takes a heading level from 1 to 6.
- `Unknown help card`: The topic does not exist. The message lists the topics (example: [[#unknown-topic]]).

## Silent runs and the log file

Errors are printed to standard error as `Error: ...` and set the exit code. Warnings are printed to standard error as
`Warning: ...` and do not change the exit code. Errors and warnings found during a run, such as a missing SARIF file,
are hidden by --silent and kept in the --log file. Errors in the arguments, and a log file that
cannot be opened, are found before the run starts: they are always printed and never reach the log file (example:
[[#silent-error]]).
