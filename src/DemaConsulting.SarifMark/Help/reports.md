---
title: Markdown reports
summary: Write the findings as a Markdown report, and set its heading and depth.
aliases:
  - report
  - markdown
tags:
  - reference
order: 4
see-also:
  - sarif-input
  - quality-gates
examples:
  - name: report
    kind: command
    language: shell
    description: Write the findings of a SARIF file as a Markdown report.
    content: '{{tool}} --sarif results.sarif --report report.md'
    expect: 'Report generated successfully.'
  - name: heading
    kind: command
    language: shell
    description: Use your own heading instead of the tool name.
    content: '{{tool}} --sarif results.sarif --report report.md --heading "Code Quality"'
    expect: 'Report generated successfully.'
  - name: depth
    kind: command
    language: shell
    description: Start the report at heading level 2 to embed it in a larger document.
    content: '{{tool}} --sarif results.sarif --report report.md --depth 2'
    expect: 'Report generated successfully.'
  - name: bad-depth
    kind: command
    language: shell
    description: A depth outside 1 to 6 is an error. Exits 1.
    content: '{{tool}} --sarif results.sarif --report report.md --depth 7'
    exit: 1
    expect: 'requires an integer between 1 and 6'
---
--report FILE writes the findings that remain after --exclude to a Markdown file. An existing file is replaced, and a
missing folder is created. The tool prints `Report generated successfully.` when the file is written:

```shell
{{tool}} --sarif results.sarif --report report.md
```

--heading TEXT replaces the heading (example: [[#heading]]). --depth N sets the level of the first heading, 1 to 6,
so the report can be included in a larger document (example: [[#depth]]). A depth outside 1 to 6 is an error
(example: [[#bad-depth]]).

## Layout

For each run the report has:

- A heading at level --depth (default 1) with the text `TOOL Analysis`, where TOOL is the name of the analyzer, or
  the text of --heading. When the file has several runs, each heading ends with `(#1)`, `(#2)`, and so on.
- The lines `**Tool:** NAME VERSION` and `**Files:** COUNT`.
- A subheading `Issues` one level deeper, at most level 6.
- The sentence `Found no issues`, `Found 1 issue`, or `Found N issues`.
- One line per finding, `FILE(LINE): LEVEL [RULE] MESSAGE`, with the file alone when there is no line, and
  `(no location)` when the finding has no location.

## Links in messages

A SARIF message can embed links written `[text](target)`. The report never contains a link to a missing target:

- A target that is the `id` of one of the finding's `relatedLocations` becomes the text followed by that location in
  the same `FILE(LINE)` form, in parentheses. A target that matches no related location leaves only the text.
- An absolute `http`, `https`, `ftp`, or `mailto` URI stays a Markdown link.
- Any other URI, such as a relative path, becomes the text followed by the URI in code formatting, not a link.
- `\[` and `\]` in a message are literal brackets, shown as brackets that never form a link.

## Special characters

The report shows text from the SARIF file as it is written. Tool names and versions, files, levels, rules, messages,
and link text are written with a backslash before each character that has a meaning in Markdown, such as `_`, `*`,
`<`, `[`, `#`, and `@`. A renderer then shows `IReadOnlyList<Double>` and `__init__.py` unchanged, not as HTML or bold
text. The raw report therefore contains backslashes, for example `\_\_init\_\_.py(3): warning \[py/unused-import\]`.
Some renderers still change typography, such as Pandoc turning `--` into a dash, or add GitHub emoji and mention
links.

A line break in a message is written as a space, so each finding stays on one line. The text of --heading is written
as given, so it can use Markdown, for example `--heading "Results for *main*"`.

The report is meant to be read, for example in build notes or a pull request. For processing in code, read the SARIF
file itself.
