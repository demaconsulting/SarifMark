// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

namespace DemaConsulting.SarifMark.Tests;

/// <summary>
///     Unit tests for the SarifRun record.
/// </summary>
public class SarifRunTests
{
    /// <summary>
    ///     Test that the internal constructor creates a valid SarifRun instance.
    /// </summary>
    [Fact]
    public void SarifRun_InternalConstructor_CreatesValidInstance()
    {
        // Arrange
        var results = new List<SarifFinding> { new SarifFinding("R1", "warning", "msg", null, null) };

        // Act
        var run = new SarifRun("MyTool", "1.0.0", results, 3);

        // Assert
        Assert.Equal("MyTool", run.ToolName);
        Assert.Equal("1.0.0", run.ToolVersion);
        Assert.Equal(1, run.ResultCount);
        Assert.Equal(3, run.FileCount);
        Assert.NotNull(run.Results);
        Assert.True(run.HasIssues);
    }

    /// <summary>
    ///     Test that HasIssues returns false when there are no results.
    /// </summary>
    [Fact]
    public void SarifRun_HasIssues_NoResults_ReturnsFalse()
    {
        // Arrange: create a SarifRun with an empty results collection
        var run = new SarifRun("Tool", "1.0", [], 0);

        // Act & Assert: HasIssues reports false when the run has no findings
        Assert.False(run.HasIssues);
    }

    /// <summary>
    ///     Test that HasIssues returns true when results are present.
    /// </summary>
    [Fact]
    public void SarifRun_HasIssues_WithResults_ReturnsTrue()
    {
        // Arrange: create a single finding to populate the run's results collection
        var results = new List<SarifFinding> { new SarifFinding("R1", "warning", "msg", null, null) };

        // Act: construct a SarifRun containing that finding
        var run = new SarifRun("Tool", "1.0", results, 0);

        // Assert: HasIssues reports true when the run contains at least one finding
        Assert.True(run.HasIssues);
    }

    /// <summary>
    ///     Test that ToMarkdown with no results shows the correct message.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_NoResults_ShowsFoundNoResults()
    {
        // Arrange: create a SarifRun with an empty results collection
        var run = new SarifRun("Tool", "1.0", [], 0);

        // Act: generate the markdown report at heading depth 1
        var md = run.ToMarkdown(1);

        // Assert: the report uses the zero-result phrasing "Found no issues"
        Assert.Contains("Found no issues", md);
    }

    /// <summary>
    ///     Test that ToMarkdown with results shows the results correctly.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_WithResults_ShowsResults()
    {
        // Arrange
        var results = new List<SarifFinding> { new SarifFinding("RULE1", "warning", "Test message", "file:///test.cs", 5) };
        var run = new SarifRun("Tool", "1.0", results, 1);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains("Found 1 issue", md);
        Assert.Contains("RULE1", md);
        Assert.Contains("Test message", md);
        Assert.Contains("file:///test.cs(5):", md);
    }

    /// <summary>
    ///     Test that ToMarkdown with depth 1 produces the correct output structure.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_Depth1_ProducesCorrectOutput()
    {
        // Arrange
        var run = new SarifRun("TestTool", "1.0.0", [], 2);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains("# TestTool Analysis", md);
        Assert.Contains("**Tool:** TestTool 1.0.0", md);
        Assert.Contains("**Files:** 2", md);
        Assert.Contains("## Issues", md);
    }

    /// <summary>
    ///     Test that ToMarkdown with depth less than 1 throws ArgumentOutOfRangeException.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_DepthLessThan1_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var run = new SarifRun("Tool", "1.0", [], 0);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => run.ToMarkdown(0));
    }

    /// <summary>
    ///     Test that ToMarkdown with depth greater than 6 throws ArgumentOutOfRangeException.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_DepthGreaterThan6_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var run = new SarifRun("Tool", "1.0", [], 0);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => run.ToMarkdown(7));
    }

    /// <summary>
    ///     Test that ToMarkdown uses the provided custom heading.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_CustomHeading_UsesProvidedHeading()
    {
        // Arrange
        var run = new SarifRun("Tool", "1.0", [], 0);

        // Act
        var md = run.ToMarkdown(1, "My Custom Heading");

        // Assert
        Assert.Contains("# My Custom Heading", md);
    }

    /// <summary>
    ///     Test that ToMarkdown with null heading uses the default heading.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_NullHeading_UsesDefaultHeading()
    {
        // Arrange
        var run = new SarifRun("MyTool", "1.0", [], 0);

        // Act
        var md = run.ToMarkdown(1, null);

        // Assert
        Assert.Contains("# MyTool Analysis", md);
    }

    /// <summary>
    ///     Test that ToMarkdown with whitespace heading uses the default heading.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_WhitespaceHeading_UsesDefaultHeading()
    {
        // Arrange
        var run = new SarifRun("MyTool", "1.0", [], 0);

        // Act
        var md = run.ToMarkdown(1, "   ");

        // Assert
        Assert.Contains("# MyTool Analysis", md);
    }

    /// <summary>
    ///     Test that ToMarkdown shows the file count.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_ShowsFileCount()
    {
        // Arrange
        var run = new SarifRun("TestTool", "1.0.0", [], 5);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains("**Files:** 5", md);
    }

    /// <summary>
    ///     Test that ToMarkdown formats results without location correctly.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_ResultWithoutLocation_ShowsNoLocation()
    {
        // Arrange
        var results = new List<SarifFinding> { new("RULE001", "error", "Error without location", null, null) };
        var run = new SarifRun("TestTool", "1.0.0", results, 0);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains(@"(no location): error \[RULE001\] Error without location", md);
    }

    /// <summary>
    ///     Test that ToMarkdown formats results with URI but no line number correctly.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_ResultWithUriNoLine_ShowsUriOnly()
    {
        // Arrange
        var results = new List<SarifFinding> { new("RULE002", "warning", "Warning with URI only", "src/File.cs", null) };
        var run = new SarifRun("TestTool", "1.0.0", results, 0);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains(@"src/File.cs: warning \[RULE002\] Warning with URI only", md);
        Assert.DoesNotContain("src/File.cs(", md);
    }

    /// <summary>
    ///     Test that ToMarkdown uses singular form for one result.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_OneResult_UsesSingularForm()
    {
        // Arrange
        var results = new List<SarifFinding> { new("CA1001", "warning", "Test warning", "src/Test.cs", 10) };
        var run = new SarifRun("TestTool", "1.0.0", results, 0);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains("Found 1 issue", md);
        Assert.DoesNotContain("Found 1 issues", md);
    }

    /// <summary>
    ///     Test that ToMarkdown uses plural form for multiple results.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_MultipleResults_UsesPluralForm()
    {
        // Arrange
        var results = new List<SarifFinding>
        {
            new("CA1001", "warning", "First issue", "src/A.cs", 1),
            new("CA1002", "error", "Second issue", "src/B.cs", 2),
            new("CA1003", "note", "Third issue", "src/C.cs", 3)
        };
        var run = new SarifRun("TestTool", "1.0.0", results, 0);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains("Found 3 issues", md);
        Assert.DoesNotContain("Found 3 issue ", md);
    }

    /// <summary>
    ///     Test that ToMarkdown at depth 6 caps the Issues sub-heading at 6 hashes.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_Depth6_IssuesHeadingCappedAtSix()
    {
        // Arrange
        var run = new SarifRun("Tool", "1.0", [], 0);

        // Act
        var md = run.ToMarkdown(6);

        // Assert - depth + 1 = 7 is capped at 6 by Math.Min(depth + 1, 6)
        Assert.Contains("###### Tool Analysis", md);
        Assert.Contains("###### Issues", md);
        Assert.DoesNotContain("####### Issues", md);
    }

    /// <summary>
    ///     Renders one finding's message through <see cref="SarifRun.ToMarkdown"/> and returns just the
    ///     message part of its report line.
    /// </summary>
    /// <param name="message">The raw SARIF message text.</param>
    /// <param name="related">The related locations of the finding.</param>
    /// <returns>The rendered message without the location, level, rule, and trailing line break.</returns>
    private static string RenderMessage(string message, params SarifFinding.RelatedLocation[] related)
    {
        // Build a single-finding run so the message goes through the real report formatter
        var finding = new SarifFinding("R1", "warning", message, "src/A.cs", 10, related);
        var md = new SarifRun("Tool", "1.0", [finding], 1).ToMarkdown(1);

        // Strip the fixed prefix and the two-space hard line break to leave only the message
        const string prefix = @"src/A.cs(10): warning \[R1\] ";
        var line = md.Split('\n').Single(l => l.StartsWith(prefix, StringComparison.Ordinal));
        return line[prefix.Length..].TrimEnd('\r', ' ');
    }

    /// <summary>
    ///     Test that an integer link target matching a related location becomes the link text followed by
    ///     that location in the report's location format, as plain text rather than a Markdown link.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkMatchingRelatedLocation_ShowsTextAndLocation()
    {
        // Arrange: the CodeQL cs/linq/missed-where message from issue 194
        const string message =
            "This foreach loop [implicitly filters its target sequence](1) - consider filtering the sequence explicitly using '.Where(...)'.";
        var related = new SarifFinding.RelatedLocation(1, "test/Utilities/UtilitiesSubsystemTests.cs", 142);

        // Act
        var rendered = RenderMessage(message, related);

        // Assert: link text, then the location formatted like a result location, with no link syntax left
        Assert.Equal(
            "This foreach loop implicitly filters its target sequence (test/Utilities/UtilitiesSubsystemTests.cs(142)) - consider filtering the sequence explicitly using '.Where(...)'.",
            rendered);
        Assert.DoesNotContain("](", rendered);
    }

    /// <summary>
    ///     Test that a matching related location without a line number is shown as the file alone,
    ///     exactly as a result location without a line is.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkRelatedLocationWithoutLine_ShowsFileOnly()
    {
        // Arrange
        var related = new SarifFinding.RelatedLocation(2, "src/B.cs", null);

        // Act
        var rendered = RenderMessage("See [here](2).", related);

        // Assert
        Assert.Equal("See here (src/B.cs).", rendered);
    }

    /// <summary>
    ///     Test that an empty link text with a matching related location shows only the location.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkEmptyText_ShowsLocationOnly()
    {
        // Arrange
        var related = new SarifFinding.RelatedLocation(0, "src/B.cs", 7);

        // Act
        var rendered = RenderMessage("Defined at [](0).", related);

        // Assert
        Assert.Equal("Defined at src/B.cs(7).", rendered);
    }

    /// <summary>
    ///     Test that an integer link target with no matching related location keeps only the link text.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkNoMatchingRelatedLocation_KeepsOnlyText()
    {
        // Arrange
        var related = new SarifFinding.RelatedLocation(1, "src/B.cs", 7);

        // Act
        var rendered = RenderMessage("See [there](5) and [far away](99999999999999999999).", related);

        // Assert: the unmatched id and an id too large for an integer both drop the target
        Assert.Equal("See there and far away.", rendered);
    }

    /// <summary>
    ///     Test that an integer link target matching a related location that has no file keeps only the
    ///     link text, because there is no location to show.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkRelatedLocationWithoutUri_KeepsOnlyText()
    {
        // Arrange
        var related = new SarifFinding.RelatedLocation(1, null, null);

        // Act
        var rendered = RenderMessage("See [here](1).", related);

        // Assert
        Assert.Equal("See here.", rendered);
    }

    /// <summary>
    ///     Test that several embedded links in one message are each rewritten.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkMultiple_RewritesEach()
    {
        // Arrange
        var first = new SarifFinding.RelatedLocation(1, "a.cs", 1);
        var second = new SarifFinding.RelatedLocation(2, "b.cs", 2);

        // Act
        var rendered = RenderMessage("From [one](1) to [two](2) via [web](https://example.com/x).", first, second);

        // Assert
        Assert.Equal("From one (a.cs(1)) to two (b.cs(2)) via [web](https://example.com/x).", rendered);
    }

    /// <summary>
    ///     Test that an absolute http or https URI target stays a real Markdown link.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkAbsoluteUri_KeepsMarkdownLink()
    {
        // Arrange
        string[] uris =
        [
            "http://example.com/a",
            "https://example.com/a?b=c#d",
            "ftp://example.com/a",
            "mailto:team@example.com"
        ];

        foreach (var uri in uris)
        {
            // Act
            var rendered = RenderMessage($"Read [the docs]({uri}) first.");

            // Assert
            Assert.Equal($"Read [the docs]({uri}) first.", rendered);
        }
    }

    /// <summary>
    ///     Test that characters which would end or corrupt a Markdown link destination are percent-encoded
    ///     in an absolute URI that stays a link.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkAbsoluteUriWithParentheses_EncodesDestination()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("See [wiki](https://example.com/Topic_(thing)).");

        // Assert
        Assert.Equal("See [wiki](https://example.com/Topic_%28thing%29).", rendered);
    }

    /// <summary>
    ///     Test that each ampersand in an absolute URI that stays a link is written as the <c>&amp;amp;</c>
    ///     entity, so renderers that decode entities in link destinations show the original URI.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkAbsoluteUriWithAmpersand_WritesAmpersandAsEntity()
    {
        // Arrange - No special setup needed

        // Act
        var plain = RenderMessage("See [q](https://example.com/?a=1&b=2).");
        var entity = RenderMessage("See [q](https://example.com/?a=1&amp;b=2).");

        // Assert
        Assert.Equal("See [q](https://example.com/?a=1&amp;b=2).", plain);
        Assert.Equal("See [q](https://example.com/?a=1&amp;amp;b=2).", entity);
    }

    /// <summary>
    ///     Test that an image marker in front of an absolute link is escaped so the link cannot become an image.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkAfterBang_DoesNotBecomeImage()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("Look ![logo](https://example.com/logo.png) here.");

        // Assert
        Assert.Equal("Look \\![logo](https://example.com/logo.png) here.", rendered);
    }

    /// <summary>
    ///     Test that backslashes written before a <c>!</c> are shown literally and the <c>!</c> itself is
    ///     escaped, so a following absolute link can never become an image.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkAfterBackslashBang_DoesNotBecomeImage()
    {
        // Arrange - No special setup needed

        // Act
        var oneBackslash = RenderMessage(@"Look \![logo](https://example.com/logo.png) here.");
        var twoBackslashes = RenderMessage(@"Look \\![logo](https://example.com/logo.png) here.");

        // Assert: every backslash is doubled and the '!' gains its own escape, so the run before '!' is always odd
        Assert.Equal(@"Look \\\![logo](https://example.com/logo.png) here.", oneBackslash);
        Assert.Equal(@"Look \\\\\![logo](https://example.com/logo.png) here.", twoBackslashes);
    }

    /// <summary>
    ///     Test that a run of backslashes before a literal bracket is doubled as a whole, so the number of
    ///     backslashes before the escaped bracket stays odd, and that a related location ending in a
    ///     backslash cannot escape the closing parenthesis.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_BackslashRunBeforeBracket_KeepsOddParity()
    {
        // Arrange
        var related = new SarifFinding.RelatedLocation(1, @"C:\dir\", null);

        // Act: decoded text is a,\,\,[ ; the related location ends in a backslash before the closing parenthesis
        var bracket = RenderMessage(@"a\\\[x]");
        var location = RenderMessage("See [here](1).", related);

        // Assert
        Assert.Equal(@"a\\\\\[x\]", bracket);
        Assert.Equal(@"See here (C:\\dir\\).", location);
    }

    /// <summary>
    ///     Test that a relative URI target is shown as the link text followed by the URI in a code span,
    ///     so it never becomes a link that could point at a missing document.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkRelativeUri_ShowsTextAndCodeSpan()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("Read [the notes](docs/notes.md) or [top](#top).");

        // Assert
        Assert.Equal("Read the notes (`docs/notes.md`) or top (`#top`).", rendered);
    }

    /// <summary>
    ///     Test that a URI whose scheme must not become clickable (for example <c>javascript:</c>) is
    ///     rendered inertly as a code span, not as a link.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkUnsafeScheme_ShowsTextAndCodeSpan()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("Click [here](javascript:alert(1)) now.");

        // Assert
        Assert.Equal("Click here (`javascript:alert(1)`) now.", rendered);
    }

    /// <summary>
    ///     Test that a destination containing backticks is fenced with a longer backtick run.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkRelativeUriWithBacktick_UsesLongerFence()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("See [x](a`b).");

        // Assert
        Assert.Equal("See x (``a`b``).", rendered);
    }

    /// <summary>
    ///     Test that an empty link destination keeps only the link text.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmbeddedLinkEmptyDestination_KeepsOnlyText()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("See [nothing]() here.");

        // Assert
        Assert.Equal("See nothing here.", rendered);
    }

    /// <summary>
    ///     Test that backslash-escaped brackets are literal brackets: they are not treated as a link and
    ///     are written as Markdown-escaped brackets that render as literal brackets.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EscapedBrackets_AreLiteralAndNotALink()
    {
        // Arrange - No special setup needed
        var related = new SarifFinding.RelatedLocation(1, "src/B.cs", 7);

        // Act
        var rendered = RenderMessage(@"Index \[0\] and not a link \[x\](1) here.", related);

        // Assert: no location was substituted and the brackets stay escaped
        Assert.Equal(@"Index \[0\] and not a link \[x\](1) here.", rendered);
    }

    /// <summary>
    ///     Test that escapes inside link text are decoded using the SARIF 2.1.0 section 3.11.6 example,
    ///     then re-escaped for Markdown.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EscapedBracketsInLinkText_AreDecodedThenEscaped()
    {
        // Arrange: the specification example, after JSON decoding: [para\[0\]\\spans\[2\]](1)
        var message = @"Prohibited term used in [para\[0\]\\spans\[2\]](1).";

        // Act
        var rendered = RenderMessage(message);

        // Assert: the text reads para[0]\spans[2]; Markdown needs every bracket and backslash escaped
        Assert.Equal(@"Prohibited term used in para\[0\]\\spans\[2\].", rendered);
    }

    /// <summary>
    ///     Test that brackets that do not form an embedded link are escaped so they cannot create links
    ///     or references.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_StrayBrackets_AreEscaped()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("Value array[i] and [a][b] and [unclosed(1) and [nested [x](1)](2)");

        // Assert: a nested bracket disqualifies the outer link; the inner link is still rewritten
        Assert.Equal(@"Value array\[i\] and \[a\]\[b\] and \[unclosed(1) and \[nested x\](2)", rendered);
    }

    /// <summary>
    ///     Test that every backslash in a message is doubled, so backslashes are shown literally and can
    ///     never consume the escape of a following bracket.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_Backslashes_AreAllDoubled()
    {
        // Arrange - No special setup needed

        // Act: the SARIF escape "\[" before x is decoded to a literal bracket first
        var rendered = RenderMessage(@"Path C:\dir\\[x] and C:\dir\");

        // Assert: each literal backslash becomes "\\" and each literal bracket "\[" or "\]"
        Assert.Equal(@"Path C:\\dir\\\[x\] and C:\\dir\\", rendered);
    }

    /// <summary>
    ///     Test that a message containing only punctuation without Markdown meaning in mid-line is
    ///     written unchanged, so paths, quotes, and percentages stay readable in the raw report.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_PlainMessage_IsUnchanged()
    {
        // Arrange
        const string message = @"Use 'x' (not ""y"") 50% of the time; see a-b/c.d(12), e+f=g.";

        // Act
        var rendered = RenderMessage(message);

        // Assert
        Assert.Equal(message, rendered);
    }

    /// <summary>
    ///     Test that angle brackets in embedded link text survive as escaped text and that the related
    ///     locations of the links are resolved, using a CodeQL cs/useless-upcast message.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_AngleBracketsInLinkText_AreEscaped()
    {
        // Arrange
        const string message =
            "There is no need to upcast from [null](1) to [IReadOnlyList<Double>](2) - the conversion can be done implicitly.";
        var first = new SarifFinding.RelatedLocation(1, "src/A.cs", 3);
        var second = new SarifFinding.RelatedLocation(2, "src/B.cs", 9);

        // Act
        var rendered = RenderMessage(message, first, second);

        // Assert: the type name keeps its angle brackets (escaped, so they are not read as HTML)
        Assert.Equal(
            @"There is no need to upcast from null (src/A.cs(3)) to IReadOnlyList\<Double\> (src/B.cs(9)) - the conversion can be done implicitly.",
            rendered);
    }

    /// <summary>
    ///     Test that underscores in a result location are escaped so that the file name is not rendered
    ///     as bold text.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_UnderscoreLocation_IsEscaped()
    {
        // Arrange
        var finding = new SarifFinding("py/unused-import", "note", "Unused import.", "__init__.py", 3);
        var run = new SarifRun("CodeQL", "2.0", [finding], 1);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains(@"\_\_init\_\_.py(3): note \[py/unused-import\] Unused import.  ", md);
    }

    /// <summary>
    ///     Test that Markdown punctuation in a rule ID and level is escaped.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_RuleIdAndLevelWithMarkdownCharacters_AreEscaped()
    {
        // Arrange
        var finding = new SarifFinding("py/<x>*_|#~[y]", "*w*", "Message.", "a.py", 1);
        var run = new SarifRun("Tool", "1.0", [finding], 1);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains(@"a.py(1): \*w\* \[py/\<x\>\*\_\|\#\~\[y\]\] Message.  ", md);
    }

    /// <summary>
    ///     Test that emphasis, strikethrough, and code-span characters in a message are escaped so the
    ///     message renders as written.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_EmphasisCharactersInMessage_AreEscaped()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("Use *stars*, _under_, **bold**, ~~strike~~ and `code`.");

        // Assert
        Assert.Equal(@"Use \*stars\*, \_under\_, \*\*bold\*\*, \~\~strike\~\~ and \`code\`.", rendered);
    }

    /// <summary>
    ///     Test that HTML, entity, table, heading, image, and Pandoc extension characters in a message are
    ///     escaped so the message renders as written.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_OtherMarkdownCharactersInMessage_AreEscaped()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("Write &amp; <http://example.com> <b> a|b #1 ! 2^10^ $x$ {.cls}");

        // Assert
        Assert.Equal(
            @"Write \&amp; \<http://example.com\> \<b\> a\|b \#1 \! 2\^10\^ \$x\$ \{.cls\}",
            rendered);
    }

    /// <summary>
    ///     Test that every at sign in a message is escaped so that Pandoc cannot read it as a citation.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_AtSignInMessage_IsEscaped()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("See @doe99, [@doe99] and -@doe99; mail a@b.com.");

        // Assert
        Assert.Equal(@"See \@doe99, \[\@doe99\] and -\@doe99; mail a\@b.com.", rendered);
    }

    /// <summary>
    ///     Test that a location starting with a block marker (list item, quote, ordered list, or heading)
    ///     is escaped so the result line cannot become a list, quote, or heading, and that leading spaces
    ///     are removed so the line cannot become a code block.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_LocationStartingWithBlockMarker_IsEscaped()
    {
        // Arrange
        (string Uri, string Expected)[] cases =
        [
            ("- a.cs", @"\- a.cs(1): "),
            ("+ a.cs", @"\+ a.cs(1): "),
            ("> a.cs", @"\> a.cs(1): "),
            ("1. a.cs", @"1\. a.cs(1): "),
            ("12) a.cs", @"12\) a.cs(1): "),
            ("  # a.cs", @"\# a.cs(1): ")
        ];

        foreach (var (uri, expected) in cases)
        {
            var run = new SarifRun("Tool", "1.0", [new SarifFinding("R1", "warning", "m", uri, 1)], 1);

            // Act
            var md = run.ToMarkdown(1);

            // Assert: a line of the report starts with the escaped location
            Assert.Contains("\n" + expected, md, StringComparison.Ordinal);
        }
    }

    /// <summary>
    ///     Test that a location starting with a Pandoc letter or Roman-numeral list marker, a parenthesized
    ///     marker, or a citation is escaped so the result line cannot become a list or citation.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_LocationStartingWithLetterListMarker_IsEscaped()
    {
        // Arrange
        (string Uri, string Expected)[] cases =
        [
            ("a. a.cs", @"a\. a.cs(1): "),
            ("B.  a.cs", @"B\.  a.cs(1): "),
            ("iv) a.cs", @"iv\) a.cs(1): "),
            ("x.\ta.cs", "x\\.\ta.cs(1): "),
            ("(a) a.cs", @"\(a) a.cs(1): "),
            ("@x.cs", @"\@x.cs(1): ")
        ];

        foreach (var (uri, expected) in cases)
        {
            var run = new SarifRun("Tool", "1.0", [new SarifFinding("R1", "warning", "m", uri, 1)], 1);

            // Act
            var md = run.ToMarkdown(1);

            // Assert: a line of the report starts with the escaped location
            Assert.Contains("\n" + expected, md, StringComparison.Ordinal);
        }
    }

    /// <summary>
    ///     Test that a location starting with letters and a dot that is not followed by whitespace, such as
    ///     an ordinary file name, is not escaped because no renderer reads it as a list marker.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_LocationWithLettersAndDotWithoutSpace_IsNotEscaped()
    {
        // Arrange
        (string Uri, string Expected)[] cases =
        [
            ("README.md", "README.md(1): "),
            ("a.py", "a.py(1): "),
            ("ab.c d.cs", "ab.c d.cs(1): ")
        ];

        foreach (var (uri, expected) in cases)
        {
            var run = new SarifRun("Tool", "1.0", [new SarifFinding("R1", "warning", "m", uri, 1)], 1);

            // Act
            var md = run.ToMarkdown(1);

            // Assert: a line of the report starts with the unchanged location
            Assert.Contains("\n" + expected, md, StringComparison.Ordinal);
        }
    }

    /// <summary>
    ///     Test that a related location shown in a message is escaped like a result location.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_RelatedLocationWithMarkdownCharacters_IsEscaped()
    {
        // Arrange
        var related = new SarifFinding.RelatedLocation(1, "src/__init__.py", 4);

        // Act
        var rendered = RenderMessage("Imported [here](1).", related);

        // Assert
        Assert.Equal(@"Imported here (src/\_\_init\_\_.py(4)).", rendered);
    }

    /// <summary>
    ///     Test that the text of an embedded link that stays a link is escaped, while its destination is
    ///     unchanged.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_LinkTextWithMarkdownCharacters_IsEscaped()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("See [*b* <x>](https://example.com).");

        // Assert
        Assert.Equal(@"See [\*b\* \<x\>](https://example.com).", rendered);
    }

    /// <summary>
    ///     Test that a destination shown in a code span is not backslash-escaped, because escapes are not
    ///     processed inside code spans and would be shown literally.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_CodeSpanDestination_IsNotBackslashEscaped()
    {
        // Arrange - No special setup needed

        // Act
        var rendered = RenderMessage("See [x](a_b*c.md).");

        // Assert
        Assert.Equal("See x (`a_b*c.md`).", rendered);
    }

    /// <summary>
    ///     Test that Markdown characters in the tool name and version are escaped in the default heading
    ///     and on the Tool line.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_ToolNameWithMarkdownCharacters_IsEscaped()
    {
        // Arrange
        var run = new SarifRun("My_Tool <x>", "1.0*", [], 0);

        // Act
        var md = run.ToMarkdown(1);

        // Assert
        Assert.Contains(@"# My\_Tool \<x\> Analysis", md);
        Assert.Contains(@"**Tool:** My\_Tool \<x\> 1.0\*", md);
    }

    /// <summary>
    ///     Test that each line break in a message (CRLF, LF, or CR) becomes a single space, so the finding
    ///     stays on exactly one line of the report.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_MultiLineMessage_StaysOnOneLine()
    {
        // Arrange
        var finding = new SarifFinding("R1", "warning", "a\r\nb\nc\rd", "src/A.cs", 10);
        var run = new SarifRun("Tool", "1.0", [finding], 1);

        // Act
        var md = run.ToMarkdown(1);

        // Assert: one line holds the whole message, with no line break inside it
        var lines = md.Split('\n').Where(l => l.Contains("src/A.cs(10)", StringComparison.Ordinal)).ToList();
        Assert.Single(lines);
        Assert.Equal(@"src/A.cs(10): warning \[R1\] a b c d", lines[0].TrimEnd('\r', ' '));
    }

    /// <summary>
    ///     Test that a custom heading is written exactly as supplied, so it may contain Markdown.
    /// </summary>
    [Fact]
    public void SarifRun_ToMarkdown_CustomHeadingWithMarkdown_WrittenAsSupplied()
    {
        // Arrange
        var run = new SarifRun("Tool", "1.0", [], 0);

        // Act
        var md = run.ToMarkdown(1, "Results for *main*");

        // Assert
        Assert.Contains("# Results for *main*", md);
        Assert.DoesNotContain(@"\*main\*", md);
    }
}

