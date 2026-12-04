---
title: Quality gates and exclusions
summary: Fail a build when findings remain, and leave out findings by file.
aliases:
  - enforce
  - exclude
  - gate
tags:
  - reference
order: 5
see-also:
  - reports
  - troubleshooting
examples:
  - name: enforce
    kind: command
    language: shell
    description: Exit 1 because the SARIF file has findings.
    content: '{{tool}} --sarif results.sarif --enforce'
    exit: 1
    expect: 'Error: Issues found in SARIF file'
  - name: clean
    kind: command
    language: shell
    description: A SARIF file without findings passes the gate.
    content: '{{tool}} --sarif clean.sarif --enforce'
    expect: 'Results: 0'
  - name: exclude
    kind: command
    language: shell
    description: Leave out the findings in generated files below any obj folder.
    content: '{{tool}} --sarif results.sarif --exclude "**/obj/**"'
    expect: 'Excluded 1 finding(s) matching --exclude patterns.'
  - name: ci-step
    kind: snippet
    language: yaml
    save-as: sarifmark-step.yaml
    description: A GitHub Actions step that writes the report and fails the job on findings.
    content: |
      - name: Report and gate static analysis findings
        run: >-
          dotnet sarifmark --sarif results.sarif --report analysis.md
          --exclude "**/obj/**" --enforce
---
--enforce makes a run exit 1 when findings remain, and --exclude leaves out the findings in files that you do not
want to gate, such as generated code:

```shell
{{tool}} --sarif results.sarif --report report.md --exclude "**/obj/**" --enforce
```

## Enforce

With --enforce, a run with any finding left after exclusions prints `Error: Issues found in SARIF file` and exits 1
(example: [[#enforce]]). Suppressed results never count. The report of --report is still written, so a failed build
keeps the list of findings. A file without findings exits 0 (example: [[#clean]]).

## Exclude

--exclude GLOB leaves out the findings whose file matches the pattern (example: [[#exclude]]). The rules:

- The pattern is matched against the file URI of the finding's first location, without regard to case.
- `*` matches within one folder and `**` matches any number of folders.
- The option can be given several times; a finding is left out when it matches any pattern.
- A finding without a location is never left out.
- Exclusions apply before --enforce and before the report, and the tool prints how many findings were left out.

Quote a pattern in the shell (`"**/obj/**"`) so that the shell does not expand it.

## In a pipeline

Run the analyzer first, then {{tool}} on its SARIF file. A GitHub Actions step can write the report and fail the job
when findings remain (full step: [[#ci-step]]). Publish the report as a build artifact or in the job summary.
