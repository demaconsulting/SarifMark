---
title: Getting started
summary: Install the tool, check that it works, and write a first report.
aliases:
  - start
  - quickstart
  - examples
tags:
  - tutorial
order: 1
see-also:
  - command-line
  - sarif-input
  - reports
examples:
  - name: install-local
    kind: snippet
    language: shell
    save-as: install-local.sh
    description: Add the tool to the tool manifest of a repository.
    content: |
      dotnet new tool-manifest
      dotnet tool install --local DemaConsulting.SarifMark
  - name: run-in-ci
    kind: snippet
    language: shell
    save-as: run-in-ci.sh
    description: Restore the manifest tools in CI, then run the tool.
    content: |
      dotnet tool restore
      dotnet {{tool}} --version
  - name: version
    kind: command
    language: shell
    description: Print the version and exit.
    content: '{{tool}} --version'
  - name: report
    kind: command
    language: shell
    description: Read a SARIF file and write its findings as a Markdown report.
    content: '{{tool}} --sarif results.sarif --report report.md'
    expect: 'Report generated successfully.'
  - name: topic
    kind: command
    language: shell
    description: Print a help topic, here the list of options.
    content: '{{tool}} help command-line'
    expect: '--sarif'
---
{{tool}} reads the SARIF file that a static analysis tool, such as CodeQL, writes, and turns its findings into a
Markdown report. It can also fail a build when findings remain. The examples read results.sarif, a SARIF file of such
a tool.

1. Install it in your repository as a local tool (needs the .NET 10 SDK or later). A local tool runs as
   `dotnet {{tool}}`, as in every command below:

   ```shell
   dotnet new tool-manifest
   dotnet tool install --local DemaConsulting.SarifMark
   ```

2. Check that it works. The first command prints the version, the second runs the built-in self-tests (more in
   [[self-validation]]):

   ```shell
   dotnet {{tool}} --version
   dotnet {{tool}} --validate
   ```

3. Write a report. The tool prints the name and version of the analyzer and the number of findings, then writes the
   findings to report.md (more in [[sarif-input]] and [[reports]]):

   ```shell
   dotnet {{tool}} --sarif results.sarif --report report.md
   ```

4. Gate the build. Add --enforce to exit 1 when findings remain; the report is still written (more in
   [[quality-gates]]):

   ```shell
   dotnet {{tool}} --sarif results.sarif --report report.md --enforce
   ```

The other topics write commands as `{{tool}} ...`, the global form; with a local tool, start them with
`dotnet {{tool}}`. Print a topic with `{{tool}} help TOPIC`, find one with `{{tool}} help --search WORDS`, and add
--json to get any help answer as JSON.

## Install details

Skip `dotnet new tool-manifest` when .config/dotnet-tools.json already exists, and commit that file. In CI, set up
.NET 10 first when the runner has an older one (for example actions/setup-dotnet with `dotnet-version: 10.x`), then
restore the tools and run them with the `dotnet` prefix:

```shell
dotnet tool restore
dotnet {{tool}} --version
```

For one machine, install it globally with `dotnet tool install -g DemaConsulting.SarifMark` and run it as {{tool}},
without the `dotnet` prefix. A global {{tool}} and a local one can be different versions.
This help describes {{tool}} {{version}}.
