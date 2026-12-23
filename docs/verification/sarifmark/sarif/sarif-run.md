### SarifRun

#### Verification Approach

The `SarifRun` record is tested by constructing instances via the internal constructor (accessed through the
`InternalsVisibleTo` grant) and invoking `HasIssues` and `ToMarkdown`. No mocking is required — `SarifRun` is an
immutable record with no external dependencies; all test data is constructed inline.

#### Test Environment

Standard xUnit v3 test runner with `dotnet test`. No external files, services, or configuration are required; all
test input is constructed inline within each test method.

#### Acceptance Criteria

All `SarifRunTests` test methods pass, confirming that property access, `HasIssues` logic, `ToMarkdown` output at
various depths, and argument validation all behave correctly. No `SarifRun` unit requirement may remain without at
least one named test scenario (IEC 62304 §5.5.2).

#### Test Scenarios

**SarifRun_InternalConstructor_CreatesValidInstance**: Construct a `SarifRun` with all properties; assert each
property stores the provided value.
This scenario is tested by `SarifRun_InternalConstructor_CreatesValidInstance`.

**SarifRun_HasIssues_NoResults_ReturnsFalse**: Construct with an empty results collection; assert `HasIssues` is
`false`.
This scenario is tested by `SarifRun_HasIssues_NoResults_ReturnsFalse`.

**SarifRun_ToMarkdown_NoResults_ShowsFoundNoResults**: Construct a `SarifRun` with an empty results collection and
call `ToMarkdown(1)`; assert the output contains `Found no issues`, confirming that the zero-result count phrasing
is used when a run has no findings.
This scenario is tested by `SarifRun_ToMarkdown_NoResults_ShowsFoundNoResults`.

**SarifRun_ToMarkdown_Depth1_ProducesCorrectOutput**: Call `ToMarkdown(1)`; assert the output uses `#` headings and
contains the expected tool name and result summary.
This scenario is tested by `SarifRun_ToMarkdown_Depth1_ProducesCorrectOutput`.

**SarifRun_ToMarkdown_DepthLessThan1_ThrowsArgumentOutOfRangeException**: Call `ToMarkdown(0)`; assert
`ArgumentOutOfRangeException` is thrown.
This scenario is tested by `SarifRun_ToMarkdown_DepthLessThan1_ThrowsArgumentOutOfRangeException`.

**SarifRun_ToMarkdown_DepthGreaterThan6_ThrowsArgumentOutOfRangeException**: Call `ToMarkdown(7)`; assert
`ArgumentOutOfRangeException` is thrown.
This scenario is tested by `SarifRun_ToMarkdown_DepthGreaterThan6_ThrowsArgumentOutOfRangeException`.

**SarifRun_ToMarkdown_ResultWithoutLocation_ShowsNoLocation**: Generate output for a result with no location data;
assert the location section is absent from the output.
This scenario is tested by `SarifRun_ToMarkdown_ResultWithoutLocation_ShowsNoLocation`.

**SarifRun_HasIssues_WithResults_ReturnsTrue**: Construct a `SarifRun` with a non-empty results collection; assert
`HasIssues` is `true`, covering the path where a run contains findings.
This scenario is tested by `SarifRun_HasIssues_WithResults_ReturnsTrue`.

**SarifRun_ToMarkdown_WithResults_ShowsResults**: Call `ToMarkdown(1)` on a run containing one result with location
data; assert the output contains the result count, rule ID, message, and formatted location string.
This scenario is tested by `SarifRun_ToMarkdown_WithResults_ShowsResults`.

**SarifRun_ToMarkdown_ShowsFileCount**: Call `ToMarkdown(1)` on a run with a non-zero file count; assert the output
contains the `**Files:**` line with the correct count, confirming file count reporting is included in the report.
This scenario is tested by `SarifRun_ToMarkdown_ShowsFileCount`.

**SarifRun_ToMarkdown_NullHeading_UsesDefaultHeading**: Call `ToMarkdown(1, null)`; assert the output uses the
default heading derived from the tool name (e.g. `# MyTool Analysis`), confirming that a null heading argument
falls back to the auto-generated default.
This scenario is tested by `SarifRun_ToMarkdown_NullHeading_UsesDefaultHeading`.

**SarifRun_ToMarkdown_WhitespaceHeading_UsesDefaultHeading**: Call `ToMarkdown(1, "   ")`; assert the output uses
the default heading derived from the tool name, confirming that a whitespace-only heading argument is treated as
absent and falls back to the auto-generated default.
This scenario is tested by `SarifRun_ToMarkdown_WhitespaceHeading_UsesDefaultHeading`.

**SarifRun_ToMarkdown_OneResult_UsesSingularForm**: Generate output for a run with one result; assert the result
count uses the singular form.
This scenario is tested by `SarifRun_ToMarkdown_OneResult_UsesSingularForm`.

**SarifRun_ToMarkdown_MultipleResults_UsesPluralForm**: Call `ToMarkdown(1)` on a run with three results; assert the
output contains `Found 3 issues` (plural) and does not contain `Found 3 issue`, confirming that the plural form
is used when more than one result is present.
This scenario is tested by `SarifRun_ToMarkdown_MultipleResults_UsesPluralForm`.

**SarifRun_ToMarkdown_Depth6_IssuesHeadingCappedAtSix**: Call `ToMarkdown(6)`; assert the output uses `######` for
both the tool heading and the Issues sub-heading, confirming that the Issues sub-heading depth is capped at 6
(i.e. `Math.Min(depth + 1, 6)`) and no seven-hash heading is generated.
This scenario is tested by `SarifRun_ToMarkdown_Depth6_IssuesHeadingCappedAtSix`.

**SarifRun_ToMarkdown_CustomHeading_UsesProvidedHeading**: Call `ToMarkdown(1, "Custom Heading")`; assert the output
uses the provided custom heading text instead of the default tool-name label, confirming that the heading parameter
is correctly applied.
This scenario is tested by `SarifRun_ToMarkdown_CustomHeading_UsesProvidedHeading`.

**SarifRun_ToMarkdown_ResultWithUriNoLine_ShowsUriOnly**: Call `ToMarkdown(1)` on a run containing a result with a
URI but no start-line number; assert the output contains only the URI without a line number suffix, confirming that
partial location information is gracefully rendered.
This scenario is tested by `SarifRun_ToMarkdown_ResultWithUriNoLine_ShowsUriOnly`.

Message rendering is verified through `ToMarkdown` using the test helper `RenderMessage`, which builds a one-finding
run, calls `ToMarkdown(1)`, and returns only the message part of the result line. Each scenario below asserts the
exact rendered message.

**SarifRun_ToMarkdown_EmbeddedLinkMatchingRelatedLocation_ShowsTextAndLocation**: Render the CodeQL
`cs/linq/missed-where` message `...[implicitly filters its target sequence](1) - ...` with related location id 1 at
line 142; assert the link text is followed by the location in `file(line)` form in parentheses, and no `](` remains.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkMatchingRelatedLocation_ShowsTextAndLocation`.

**SarifRun_ToMarkdown_EmbeddedLinkRelatedLocationWithoutLine_ShowsFileOnly**: Render a link to a related location
with a file but no line; assert only the file is shown, like a result location without a line.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkRelatedLocationWithoutLine_ShowsFileOnly`.

**SarifRun_ToMarkdown_EmbeddedLinkEmptyText_ShowsLocationOnly**: Render `[](0)` with a matching location; assert only
the location is shown, without empty parentheses.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkEmptyText_ShowsLocationOnly`.

**SarifRun_ToMarkdown_EmbeddedLinkNoMatchingRelatedLocation_KeepsOnlyText**: Render links whose integer targets match
no related location, including one too large for an `int`; assert only the link text remains.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkNoMatchingRelatedLocation_KeepsOnlyText`.

**SarifRun_ToMarkdown_EmbeddedLinkRelatedLocationWithoutUri_KeepsOnlyText**: Render a link whose related location has
no file; assert only the link text remains.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkRelatedLocationWithoutUri_KeepsOnlyText`.

**SarifRun_ToMarkdown_EmbeddedLinkMultiple_RewritesEach**: Render a message with two resolved links and one web link;
assert each is rewritten independently.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkMultiple_RewritesEach`.

**SarifRun_ToMarkdown_EmbeddedLinkAbsoluteUri_KeepsMarkdownLink**: Render links to `http`, `https`, `ftp`, and `mailto`
URIs; assert each stays a Markdown link.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkAbsoluteUri_KeepsMarkdownLink`.

**SarifRun_ToMarkdown_EmbeddedLinkAbsoluteUriWithParentheses_EncodesDestination**: Render a web link whose URI
contains balanced parentheses; assert the parentheses are percent-encoded in the link destination.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkAbsoluteUriWithParentheses_EncodesDestination`.

**SarifRun_ToMarkdown_EmbeddedLinkAbsoluteUriWithAmpersand_WritesAmpersandAsEntity**: Render web links whose URIs
contain `&b=2` and `&amp;b=2`; assert each `&` is written as the `&amp;` entity in the link destination, so the
rendered target is exactly the original URI.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkAbsoluteUriWithAmpersand_WritesAmpersandAsEntity`.

**SarifRun_ToMarkdown_EmbeddedLinkAfterBang_DoesNotBecomeImage**: Render `![logo](https://...)`; assert the `!` is
escaped so the result is a link, not an image.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkAfterBang_DoesNotBecomeImage`.

**SarifRun_ToMarkdown_EmbeddedLinkAfterBackslashBang_DoesNotBecomeImage**: Render `\![logo](https://...)` and
`\\![logo](https://...)`; assert every message backslash is doubled and the `!` is escaped, so an odd number of
backslashes precedes the `!` and the link cannot become an image.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkAfterBackslashBang_DoesNotBecomeImage`.

**SarifRun_ToMarkdown_EmbeddedLinkRelativeUri_ShowsTextAndCodeSpan**: Render links to a relative path and a fragment;
assert each is the link text followed by the URI in a code span, not a link.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkRelativeUri_ShowsTextAndCodeSpan`.

**SarifRun_ToMarkdown_EmbeddedLinkUnsafeScheme_ShowsTextAndCodeSpan**: Render a `javascript:` link; assert it is
shown inertly as text plus a code span.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkUnsafeScheme_ShowsTextAndCodeSpan`.

**SarifRun_ToMarkdown_EmbeddedLinkRelativeUriWithBacktick_UsesLongerFence**: Render a link whose URI contains a
backtick; assert the code span uses a longer fence.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkRelativeUriWithBacktick_UsesLongerFence`.

**SarifRun_ToMarkdown_EmbeddedLinkEmptyDestination_KeepsOnlyText**: Render `[nothing]()`; assert only the link text
remains.
This scenario is tested by `SarifRun_ToMarkdown_EmbeddedLinkEmptyDestination_KeepsOnlyText`.

**SarifRun_ToMarkdown_EscapedBrackets_AreLiteralAndNotALink**: Render a message with `\[0\]` and `\[x\](1)`; assert
the brackets are literal (written as Markdown-escaped brackets), no location is substituted, and no link is formed.
This scenario is tested by `SarifRun_ToMarkdown_EscapedBrackets_AreLiteralAndNotALink`.

**SarifRun_ToMarkdown_EscapedBracketsInLinkText_AreDecodedThenEscaped**: Render the SARIF 2.1.0 §3.11.6 example
`[para\[0\]\\spans\[2\]](1)`; assert the link text is decoded to `para[0]\spans[2]` and re-escaped for Markdown.
This scenario is tested by `SarifRun_ToMarkdown_EscapedBracketsInLinkText_AreDecodedThenEscaped`.

**SarifRun_ToMarkdown_StrayBrackets_AreEscaped**: Render bare brackets (`array[i]`, `[a][b]`, an unclosed `[`, and a
nested `[` that disqualifies the outer link while the inner link is still rewritten); assert every bracket that is not
part of a rewritten link is escaped.
This scenario is tested by `SarifRun_ToMarkdown_StrayBrackets_AreEscaped`.

**SarifRun_ToMarkdown_Backslashes_AreAllDoubled**: Render a message with a backslash directly before a literal
bracket and a trailing backslash; assert every backslash is doubled and the brackets are escaped.
This scenario is tested by `SarifRun_ToMarkdown_Backslashes_AreAllDoubled`.

**SarifRun_ToMarkdown_BackslashRunBeforeBracket_KeepsOddParity**: Render a message with two literal backslashes before
a literal bracket, and a link to a related location whose file path ends in a backslash; assert the whole run is doubled
so an odd number of backslashes precedes the escaped bracket, and that every backslash of the related location is
doubled so the closing parenthesis is not escaped.
This scenario is tested by `SarifRun_ToMarkdown_BackslashRunBeforeBracket_KeepsOddParity`.

**SarifRun_ToMarkdown_PlainMessage_IsUnchanged**: Render a message containing only quotes, parentheses, hyphens,
slashes, periods, `%`, `+`, `=`, and `;`; assert it is written unchanged, confirming that punctuation without Markdown
meaning in mid-line is not escaped.
This scenario is tested by `SarifRun_ToMarkdown_PlainMessage_IsUnchanged`.

**SarifRun_ToMarkdown_AngleBracketsInLinkText_AreEscaped**: Render the CodeQL `cs/useless-upcast` message
`There is no need to upcast from [null](1) to [IReadOnlyList<Double>](2) - ...` with related locations 1 and 2; assert
both locations are resolved and the type name is written `IReadOnlyList\<Double\>`.
This scenario is tested by `SarifRun_ToMarkdown_AngleBracketsInLinkText_AreEscaped`.

**SarifRun_ToMarkdown_UnderscoreLocation_IsEscaped**: Render a finding located in `__init__.py` at line 3; assert the
result line starts with `\_\_init\_\_.py(3): ` so the file name is not rendered in bold.
This scenario is tested by `SarifRun_ToMarkdown_UnderscoreLocation_IsEscaped`.

**SarifRun_ToMarkdown_RuleIdAndLevelWithMarkdownCharacters_AreEscaped**: Render a finding whose rule ID contains
`< > * _ | # ~ [ ]` and whose level contains `*`; assert every such character is escaped and the rule-ID brackets are
written `\[` and `\]`.
This scenario is tested by `SarifRun_ToMarkdown_RuleIdAndLevelWithMarkdownCharacters_AreEscaped`.

**SarifRun_ToMarkdown_EmphasisCharactersInMessage_AreEscaped**: Render a message with `*stars*`, `_under_`, `**bold**`,
`~~strike~~`, and a backtick code span; assert every emphasis, strikethrough, and backtick character is escaped.
This scenario is tested by `SarifRun_ToMarkdown_EmphasisCharactersInMessage_AreEscaped`.

**SarifRun_ToMarkdown_OtherMarkdownCharactersInMessage_AreEscaped**: Render a message with an entity, an autolink, an
HTML tag, `|`, `#`, `!`, Pandoc superscript, math, and attribute syntax; assert each significant character is escaped.
This scenario is tested by `SarifRun_ToMarkdown_OtherMarkdownCharactersInMessage_AreEscaped`.

**SarifRun_ToMarkdown_AtSignInMessage_IsEscaped**: Render a message with the Pandoc citations `@doe99`, `[@doe99]`,
and `-@doe99` and the e-mail address `a@b.com`; assert every `@` is escaped so that no citation can form.
This scenario is tested by `SarifRun_ToMarkdown_AtSignInMessage_IsEscaped`.

**SarifRun_ToMarkdown_LocationStartingWithBlockMarker_IsEscaped**: Render findings whose locations start with `- `,
`+ `, `> `, `1. `, `12) `, and leading spaces before `#`; assert each result line starts with the marker escaped and
without the leading spaces, so it cannot become a list, quote, heading, or code block.
This scenario is tested by `SarifRun_ToMarkdown_LocationStartingWithBlockMarker_IsEscaped`.

**SarifRun_ToMarkdown_LocationStartingWithLetterListMarker_IsEscaped**: Render findings whose locations start with
the Pandoc letter or Roman-numeral list markers `a. `, `B.  `, `iv) `, and `x.` followed by a tab, the parenthesized
marker `(a)`, and the citation `@x.cs`; assert each result line starts with the delimiter, parenthesis, or `@`
escaped, so it cannot become a list or citation.
This scenario is tested by `SarifRun_ToMarkdown_LocationStartingWithLetterListMarker_IsEscaped`.

**SarifRun_ToMarkdown_LocationWithLettersAndDotWithoutSpace_IsNotEscaped**: Render findings whose locations are
`README.md`, `a.py`, and `ab.c d.cs`, where the dot after the leading letters is not followed by whitespace; assert
each result line starts with the location unchanged.
This scenario is tested by `SarifRun_ToMarkdown_LocationWithLettersAndDotWithoutSpace_IsNotEscaped`.

**SarifRun_ToMarkdown_RelatedLocationWithMarkdownCharacters_IsEscaped**: Render a link to a related location in
`src/__init__.py`; assert the location is escaped like a result location.
This scenario is tested by `SarifRun_ToMarkdown_RelatedLocationWithMarkdownCharacters_IsEscaped`.

**SarifRun_ToMarkdown_LinkTextWithMarkdownCharacters_IsEscaped**: Render a kept web link whose text contains `*` and
`<`; assert the text is escaped and the destination is unchanged.
This scenario is tested by `SarifRun_ToMarkdown_LinkTextWithMarkdownCharacters_IsEscaped`.

**SarifRun_ToMarkdown_CodeSpanDestination_IsNotBackslashEscaped**: Render a link to the relative URI `a_b*c.md`;
assert the URI appears in a code span without backslashes, since escapes are not processed in code spans.
This scenario is tested by `SarifRun_ToMarkdown_CodeSpanDestination_IsNotBackslashEscaped`.

**SarifRun_ToMarkdown_ToolNameWithMarkdownCharacters_IsEscaped**: Call `ToMarkdown(1)` on a run whose tool name and
version contain `_`, `<`, `>`, and `*`; assert they are escaped in the default heading and on the `**Tool:**` line.
This scenario is tested by `SarifRun_ToMarkdown_ToolNameWithMarkdownCharacters_IsEscaped`.

**SarifRun_ToMarkdown_MultiLineMessage_StaysOnOneLine**: Render a message containing CRLF, LF, and CR line breaks;
assert the whole message is on the result line with each break written as one space.
This scenario is tested by `SarifRun_ToMarkdown_MultiLineMessage_StaysOnOneLine`.

**SarifRun_ToMarkdown_CustomHeadingWithMarkdown_WrittenAsSupplied**: Call `ToMarkdown(1, "Results for *main*")`;
assert the heading is written exactly as supplied, without escapes.
This scenario is tested by `SarifRun_ToMarkdown_CustomHeadingWithMarkdown_WrittenAsSupplied`.
