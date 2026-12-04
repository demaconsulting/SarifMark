---
title: Self-validation
summary: Prove that the installed tool works, and save the evidence as test results.
aliases:
  - validate
tags:
  - reference
order: 6
see-also:
  - command-line
examples:
  - name: run
    kind: command
    language: shell
    description: Run the self-tests. Prints one line per test and exits 0 when all pass.
    content: '{{tool}} --validate'
    expect: 'Failed: 0'
  - name: trx
    kind: command
    language: shell
    description: Also write the results as a TRX file.
    content: '{{tool}} --validate --results validation.trx'
  - name: junit
    kind: command
    language: shell
    description: Write the results as JUnit XML instead.
    content: '{{tool}} --validate --results validation.xml'
  - name: depth
    kind: command
    language: shell
    description: Run the report self-test with report headings at level 2.
    content: '{{tool}} --validate --depth 2'
    expect: 'Report heading: ## MockTool Analysis'
  - name: bad-extension
    kind: command
    language: shell
    description: Any other extension is an error. Exits 1.
    content: '{{tool}} --validate --results validation.txt'
    exit: 1
    expect: 'Unsupported results file format'
---
--validate runs a short set of tests of the tool itself in a temporary folder, with SARIF files it writes there, so a
regulated project can show that the installed version works on its build machine. Add --results to save the outcome:

```shell
{{tool}} --validate
{{tool}} --validate --results validation.trx
```

Each test prints one line with `Passed` or `Failed`, and the output ends with `Total Tests`, `Passed`, and `Failed`
lines. The exit code is 0 when every test passed and, with --results, the file was written; otherwise it is 1.

## Output

The output is Markdown. It starts with a heading and a table of the tool version, machine name, operating system,
.NET runtime, and time stamp. --depth N sets the heading level of the report that the report self-test writes, and the
line `Report heading:` shows the heading it got (example: [[#depth]]).

## Results files

The extension of --results FILE chooses the format: .trx writes a Visual Studio TRX file and .xml writes JUnit XML,
both readable by CI test-report tasks. Any other extension is an error after the tests ran (example:
[[#bad-extension]]). A missing folder of the file is created.

## Evidence

The tests have stable names, `SarifMark_SarifReading`, `SarifMark_MarkdownReportGeneration`, and
`SarifMark_Enforcement`, so a requirements file can list them as the tests that prove the tool works in its
environment.
