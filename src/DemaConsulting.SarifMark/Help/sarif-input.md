---
title: SARIF input
summary: Which SARIF files the tool reads, and which parts of them it uses.
aliases:
  - sarif
  - input
  - suppression
  - suppressions
tags:
  - reference
order: 3
see-also:
  - reports
  - troubleshooting
examples:
  - name: summary
    kind: command
    language: shell
    description: Read a SARIF file and print the tool and the number of findings of each run.
    content: '{{tool}} --sarif results.sarif'
    expect: |
      Tool: CodeQL 2.20.0
      Results: 2
  - name: old-version
    kind: command
    language: shell
    description: A file that declares a SARIF version other than 2.1.0 is read with a warning. Exits 0.
    content: '{{tool}} --sarif old-version.sarif'
    expect: "Warning: SARIF version '2.0.0' is not 2.1.0"
---
--sarif FILE names the SARIF file to read; the tool reads one file each time it runs. SARIF (Static Analysis Results
Interchange Format) is the JSON format in which static analysis tools such as CodeQL, SonarQube, and the .NET
analyzers write their findings. {{tool}} reads the file that such a tool produced; it does not write SARIF. For each
run in the file it prints a `Tool:` and a `Results:` line (example: [[#summary]]):

```shell
{{tool}} --sarif results.sarif
```

## Required structure

The file is SARIF 2.1.0 JSON with a `version` property and a non-empty `runs` array. Each run needs `tool.driver`. A
file that is not JSON, or lacks one of these, is an error ([[troubleshooting]]).

A file whose `version` is not `2.1.0` is still read, but the tool prints `Warning: SARIF version 'VERSION' is not
2.1.0; the report may be incomplete.` to standard error. Control characters in VERSION are shown as `\uXXXX`. The
warning does not change the exit code (example: [[#old-version]]).

## What is read

For each run:

- Tool: The name (`tool.driver.name`) and version (`version`, else `semanticVersion`, else `dottedQuadFileVersion`).
  A missing value reads as `Unknown`.
- Files: The number of entries of `artifacts`.
- Findings: For each result, `ruleId`, `level` (default `warning`), `message.text`, and the `uri` and `startLine` of
  the first location. The `id`, `uri`, and `startLine` of each entry of `relatedLocations` are also read, to resolve
  links embedded in the message ([[reports]]).

A file with several runs, for example from several analyzers, is reported run by run.

## What is left out

A result with a non-empty `suppressions` array is suppressed in the source and is not counted or reported. --exclude
leaves out more findings by file ([[quality-gates]]).
