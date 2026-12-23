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

using System.Text;

namespace DemaConsulting.SarifMark;

/// <summary>
///     Represents the results from a single run within a SARIF file.
/// </summary>
public record SarifRun
{
    /// <summary>
    ///     Gets the name of the analysis tool.
    /// </summary>
    public string ToolName { get; }

    /// <summary>
    ///     Gets the version of the analysis tool.
    /// </summary>
    public string ToolVersion { get; }

    /// <summary>
    ///     Gets the collection of findings found.
    /// </summary>
    public IReadOnlyList<SarifFinding> Results { get; }

    /// <summary>
    ///     Gets the total number of results/issues found.
    /// </summary>
    public int ResultCount => Results.Count;

    /// <summary>
    ///     Gets the total number of files analyzed.
    /// </summary>
    public int FileCount { get; }

    /// <summary>
    ///     Gets a value indicating whether any results are present.
    /// </summary>
    public bool HasIssues => ResultCount > 0;

    /// <summary>
    ///     Gets the default report heading, <c>{ToolName} Analysis</c>, as Markdown.
    /// </summary>
    /// <remarks>
    ///     The tool name comes from the SARIF file, so it is escaped with <see cref="EscapeMarkdown"/> to
    ///     render as written. <see cref="SarifResults"/> uses this property to build the numbered
    ///     headings of a multi-run report, so every default heading is escaped in one place.
    /// </remarks>
    internal string DefaultHeading => $"{EscapeMarkdown(ToolName)} Analysis";

    /// <summary>
    ///     Internal constructor to enforce that instances are only created through the validated parsing pipeline.
    /// </summary>
    /// <param name="toolName">The name of the analysis tool.</param>
    /// <param name="toolVersion">The version of the analysis tool.</param>
    /// <param name="results">The collection of results/issues.</param>
    /// <param name="fileCount">The total number of files analyzed.</param>
    internal SarifRun(string toolName, string toolVersion, IReadOnlyList<SarifFinding> results, int fileCount = 0)
    {
        ToolName = toolName;
        ToolVersion = toolVersion;
        Results = results;
        FileCount = fileCount;
    }

    /// <summary>
    ///     Converts the SARIF run results to markdown format.
    /// </summary>
    /// <remarks>
    ///     All text taken from the SARIF file (tool name and version, locations, levels, rule IDs, and
    ///     messages) is escaped so that Markdown renderers show it as written; see
    ///     <see cref="EscapeMarkdown"/>. A custom heading is the caller's own text and is written as
    ///     supplied, so it may contain Markdown formatting. Stateless and thread-safe.
    /// </remarks>
    /// <param name="depth">The heading depth level (1-6) for the report title.</param>
    /// <param name="heading">
    ///     Optional custom heading, written as supplied (not escaped). If null, empty, or whitespace,
    ///     defaults to <see cref="DefaultHeading"/> ("[ToolName] Analysis" with the tool name escaped).
    /// </param>
    /// <returns>Markdown representation of the SARIF run results.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when depth is not between 1 and 6.</exception>
    public string ToMarkdown(int depth, string? heading = null)
    {
        if (depth < 1 || depth > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(depth), depth, "Depth must be between 1 and 6");
        }

        var mainHeading = new string('#', depth);
        var subHeadingDepth = Math.Min(depth + 1, 6);
        var subHeading = new string('#', subHeadingDepth);
        var sb = new StringBuilder();

        AppendHeader(sb, mainHeading, heading);
        AppendIssuesSection(sb, subHeading);

        return sb.ToString();
    }

    /// <summary>
    ///     Appends the header section with custom or default heading and tool information.
    /// </summary>
    /// <param name="sb">The StringBuilder to append to.</param>
    /// <param name="heading">The markdown heading prefix (e.g., "#", "##", "###").</param>
    /// <param name="customHeading">Optional custom heading text, written as supplied. If null, empty, or whitespace, defaults to <see cref="DefaultHeading"/>.</param>
    private void AppendHeader(StringBuilder sb, string heading, string? customHeading)
    {
        // Use the caller's heading as supplied, or the default heading with the tool name escaped
        var headingText = string.IsNullOrWhiteSpace(customHeading) ? DefaultHeading : customHeading;
        sb.AppendLine($"{heading} {headingText}");
        sb.AppendLine();

        // Add tool info on separate line, escaped because both values come from the SARIF file
        sb.AppendLine($"**Tool:** {EscapeMarkdown(ToolName)} {EscapeMarkdown(ToolVersion)}");

        // Add file count on separate line
        sb.AppendLine($"**Files:** {FileCount}");
        sb.AppendLine();
    }

    /// <summary>
    ///     Appends the issues section with count and details.
    /// </summary>
    /// <param name="sb">The StringBuilder to append to.</param>
    /// <param name="subHeading">The markdown heading prefix for the Issues section.</param>
    private void AppendIssuesSection(StringBuilder sb, string subHeading)
    {
        sb.AppendLine($"{subHeading} Issues");
        sb.AppendLine();

        sb.AppendLine(FormatFoundText(Results.Count, "issue"));
        sb.AppendLine();

        if (Results.Count > 0)
        {
            foreach (var result in Results)
            {
                // The location starts the line, so it is also guarded against block markers such as "- ", "1. ",
                // or "a. ". The rule-ID brackets are escaped too, so that no renderer can read "[ruleId]" as a
                // link reference.
                var locationInfo = FormatLocation(result.Uri, result.StartLine, atLineStart: true);
                sb.AppendLine(
                    $"{locationInfo}: {EscapeMarkdown(result.Level)} \\[{EscapeMarkdown(result.RuleId)}\\] {FormatMessage(result)}  ");
            }

            sb.AppendLine();
        }
    }

    /// <summary>
    ///     Formats a count with proper pluralization and "Found" prefix.
    /// </summary>
    /// <param name="count">The count value.</param>
    /// <param name="singularNoun">The singular form of the noun.</param>
    /// <returns>Formatted text like "Found no issues", "Found 1 issue", or "Found 5 issues".</returns>
    private static string FormatFoundText(int count, string singularNoun)
    {
        return count switch
        {
            0 => $"Found no {singularNoun}s",
            1 => $"Found 1 {singularNoun}",
            _ => $"Found {count} {singularNoun}s"
        };
    }

    /// <summary>
    ///     Formats the location of a result or related location as Markdown, <c>uri(line)</c> or <c>uri</c>.
    /// </summary>
    /// <remarks>
    ///     The URI comes from the SARIF file, so it is escaped with <see cref="EscapeMarkdown"/>; for example
    ///     <c>__init__.py</c> is written <c>\_\_init\_\_.py</c> so that it is not rendered as bold text.
    /// </remarks>
    /// <param name="uri">The file URI; null, empty, or whitespace means there is no location.</param>
    /// <param name="startLine">The starting line number, or null when unknown.</param>
    /// <param name="atLineStart">True when the location begins a line of the report (see <see cref="EscapeMarkdown"/>).</param>
    /// <returns>The escaped location, or <c>(no location)</c> when <paramref name="uri"/> is blank.</returns>
    private static string FormatLocation(string? uri, int? startLine, bool atLineStart = false)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return "(no location)";
        }

        var escapedUri = EscapeMarkdown(uri, atLineStart);
        return startLine.HasValue ? $"{escapedUri}({startLine})" : escapedUri;
    }

    /// <summary>
    ///     Renders a finding's message as Markdown that can never contain a broken link.
    /// </summary>
    /// <remarks>
    ///     SARIF 2.1.0 §3.11.6 lets a message embed links written <c>[text](destination)</c>, where the
    ///     destination is either a non-negative integer naming a related location of the result or a URI.
    ///     Copying the message verbatim would leave an integer destination as a Markdown link to a target
    ///     that does not exist. Each embedded link is therefore rewritten: an integer that names a related
    ///     location becomes the link text followed by that location in the report's own location format
    ///     (plain text); an integer that names nothing keeps only the link text; an absolute
    ///     <c>http</c>, <c>https</c>, <c>ftp</c> or <c>mailto</c> URI stays a real Markdown link; any other
    ///     URI (relative, or a scheme such as <c>javascript:</c> that must not become clickable) becomes the
    ///     link text followed by the URI in a code span. The SARIF escapes <c>\[</c> and <c>\]</c> are
    ///     decoded to literal brackets, and all remaining text (and all link text) is then escaped with
    ///     <see cref="EscapeMarkdown"/> so that it renders as written and can never form links,
    ///     images, emphasis, or HTML.
    /// </remarks>
    /// <param name="finding">The finding whose message is rendered.</param>
    /// <returns>The Markdown-safe message text, on a single line.</returns>
    private static string FormatMessage(SarifFinding finding)
    {
        var message = finding.Message;
        var sb = new StringBuilder(message.Length);
        var pending = new StringBuilder();
        var i = 0;

        while (i < message.Length)
        {
            // A backslash escape marks a literal bracket, so it can never start or end a link
            if (message[i] == '\\' && i + 1 < message.Length && message[i + 1] is '[' or ']')
            {
                pending.Append(message[i + 1]);
                i += 2;
                continue;
            }

            // A well-formed embedded link is rewritten; anything else starting with '[' is literal text
            if (message[i] == '[' && TryParseEmbeddedLink(message, i, out var text, out var destination, out var end))
            {
                AppendEscaped(sb, pending.ToString());
                pending.Clear();
                AppendEmbeddedLink(sb, text, destination, finding);
                i = end;
                continue;
            }

            pending.Append(message[i]);
            i++;
        }

        AppendEscaped(sb, pending.ToString());
        return sb.ToString();
    }

    /// <summary>
    ///     Tries to parse an embedded link <c>[text](destination)</c> that starts at the given index.
    /// </summary>
    /// <remarks>
    ///     Within the link text <c>\\</c>, <c>\[</c> and <c>\]</c> are escapes and an unescaped <c>[</c>
    ///     disqualifies the link (SARIF requires it to be escaped). The destination ends at the parenthesis
    ///     that balances the opening one, so URIs containing balanced parentheses are accepted.
    /// </remarks>
    /// <param name="message">The raw message text.</param>
    /// <param name="start">The index of the opening <c>[</c>.</param>
    /// <param name="text">The decoded link text when a link is found.</param>
    /// <param name="destination">The trimmed link destination when a link is found.</param>
    /// <param name="end">The index just after the closing <c>)</c> when a link is found.</param>
    /// <returns><see langword="true"/> when a well-formed link starts at <paramref name="start"/>.</returns>
    private static bool TryParseEmbeddedLink(
        string message,
        int start,
        out string text,
        out string destination,
        out int end)
    {
        text = string.Empty;
        destination = string.Empty;
        end = start;

        // Read the link text up to the first unescaped closing bracket
        var linkText = new StringBuilder();
        var i = start + 1;
        while (i < message.Length && message[i] != ']')
        {
            if (message[i] == '\\' && i + 1 < message.Length && message[i + 1] is '\\' or '[' or ']')
            {
                linkText.Append(message[i + 1]);
                i += 2;
            }
            else if (message[i] == '[')
            {
                return false;
            }
            else
            {
                linkText.Append(message[i]);
                i++;
            }
        }

        // The closing bracket must be followed immediately by the opening parenthesis of the destination
        if (i + 1 >= message.Length || message[i + 1] != '(')
        {
            return false;
        }

        // Read the destination up to the parenthesis that balances the opening one
        var destinationStart = i + 2;
        var depth = 1;
        i = destinationStart;
        while (i < message.Length)
        {
            if (message[i] == '(')
            {
                depth++;
            }
            else if (message[i] == ')' && --depth == 0)
            {
                break;
            }

            i++;
        }

        if (i >= message.Length)
        {
            return false;
        }

        text = linkText.ToString();
        destination = message[destinationStart..i].Trim();
        end = i + 1;
        return true;
    }

    /// <summary>
    ///     Appends the Markdown rendering of one embedded link.
    /// </summary>
    /// <param name="sb">The StringBuilder to append to.</param>
    /// <param name="text">The decoded link text.</param>
    /// <param name="destination">The link destination: a related-location id or a URI.</param>
    /// <param name="finding">The finding whose related locations resolve integer destinations.</param>
    private static void AppendEmbeddedLink(StringBuilder sb, string text, string destination, SarifFinding finding)
    {
        // Integer destination: resolve against the related locations; never emit it as a link target
        if (destination.Length > 0 && destination.All(char.IsAsciiDigit))
        {
            var related = int.TryParse(destination, out var id)
                ? finding.RelatedLocations.FirstOrDefault(r => r.Id == id && !string.IsNullOrWhiteSpace(r.Uri))
                : null;
            AppendTextWithDetail(sb, text, related == null ? null : FormatLocation(related.Uri, related.StartLine));
            return;
        }

        // An empty destination links nowhere, so only the text remains
        if (destination.Length == 0)
        {
            AppendTextWithDetail(sb, text, null);
            return;
        }

        // Absolute web-style URI: keep a real link, with the destination made safe for Markdown. Any '!'
        // written before it is escaped, so the link can never become an image that is fetched when rendered.
        if (IsLinkableUri(destination))
        {
            var linkText = text.Length > 0 ? text : destination;
            sb.Append('[');
            AppendEscaped(sb, linkText);
            sb.Append("](").Append(EncodeDestination(destination)).Append(')');
            return;
        }

        // Relative or non-web URI: show it as inert code next to the text rather than as a link
        AppendTextWithDetail(sb, text, CodeSpan(destination));
    }

    /// <summary>
    ///     Appends link text followed by an optional detail in parentheses.
    /// </summary>
    /// <param name="sb">The StringBuilder to append to.</param>
    /// <param name="text">The decoded link text, which is escaped here.</param>
    /// <param name="detail">The already Markdown-safe detail, or null when there is none.</param>
    private static void AppendTextWithDetail(StringBuilder sb, string text, string? detail)
    {
        AppendEscaped(sb, text);

        if (detail == null)
        {
            return;
        }

        // Avoid a leading space and empty parentheses when the link has no text
        sb.Append(text.Length > 0 ? $" ({detail})" : detail);
    }

    /// <summary>
    ///     Determines whether a URI may be rendered as a clickable Markdown link.
    /// </summary>
    /// <param name="destination">The link destination.</param>
    /// <returns>
    ///     <see langword="true"/> for an absolute <c>http</c>, <c>https</c>, <c>ftp</c> or <c>mailto</c> URI
    ///     without whitespace or control characters; otherwise <see langword="false"/>.
    /// </returns>
    private static bool IsLinkableUri(string destination)
    {
        return !destination.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)) &&
               Uri.TryCreate(destination, UriKind.Absolute, out var uri) &&
               uri.Scheme is "http" or "https" or "ftp" or "mailto";
    }

    /// <summary>
    ///     Encodes a URI as an inline Markdown link destination whose rendered target is exactly that URI.
    /// </summary>
    /// <remarks>
    ///     The characters that would end or corrupt the destination are percent-encoded. Each <c>&amp;</c> is
    ///     written as the <c>&amp;amp;</c> entity instead, because renderers decode entity references in link
    ///     destinations (so <c>?a=1&amp;amp;b=2</c> would otherwise become <c>?a=1&amp;b=2</c>), and
    ///     percent-encoding it as <c>%26</c> would change the meaning of the URI.
    /// </remarks>
    /// <param name="destination">The link destination.</param>
    /// <returns>
    ///     The destination safe to place between the parentheses of a Markdown link, which renders as the
    ///     original URI.
    /// </returns>
    private static string EncodeDestination(string destination)
    {
        var sb = new StringBuilder(destination.Length);
        foreach (var c in destination)
        {
            if (c is '(' or ')' or '<' or '>' or '[' or ']' or '\\' or '"')
            {
                sb.Append('%').Append(((int)c).ToString("X2"));
            }
            else if (c == '&')
            {
                // Renderers decode entities in destinations, so the entity restores exactly one literal '&'
                sb.Append("&amp;");
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    ///     Formats text as a Markdown code span, using a fence longer than any backtick run in the text.
    /// </summary>
    /// <param name="text">The text to show literally.</param>
    /// <returns>The code span; line breaks in the text are replaced by spaces.</returns>
    private static string CodeSpan(string text)
    {
        text = ReplaceLineBreaks(text);

        // Find the longest backtick run so that the fence cannot be closed early
        var longest = 0;
        var run = 0;
        foreach (var c in text)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var fence = new string('`', longest + 1);
        var padding = text.StartsWith('`') || text.EndsWith('`') ? " " : string.Empty;
        return $"{fence}{padding}{text}{padding}{fence}";
    }


    /// <summary>
    ///     Escapes text taken from a SARIF file so that Markdown renderers display it as written.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         SARIF text (tool names, versions, locations, levels, rule IDs, and messages) is plain text, but
    ///         the report is Markdown, so characters such as <c>_</c>, <c>*</c>, <c>&lt;</c>, and <c>[</c>
    ///         would otherwise be rendered as emphasis, HTML, or links, and text such as
    ///         <c>IReadOnlyList&lt;Double&gt;</c> or <c>__init__.py</c> would be changed or hidden. This is the
    ///         single routine that makes SARIF text literal; the escaping uses Markdown backslash escapes,
    ///         which CommonMark, GitHub, and Pandoc all accept for ASCII punctuation. The text is processed
    ///         in three steps:
    ///     </para>
    ///     <list type="number">
    ///         <item>
    ///             <description>
    ///                 Each line break (<c>\r\n</c>, <c>\r</c>, or <c>\n</c>) becomes a single space, so each
    ///                 finding stays on one line of the report and no SARIF text can start a new block.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 When <paramref name="atLineStart"/> is true, leading whitespace is removed (four or more
    ///                 spaces would start a code block), the <c>.</c> or <c>)</c> after leading digits is
    ///                 escaped (an ordered-list marker such as <c>1.</c>), the <c>.</c> or <c>)</c> after
    ///                 leading ASCII letters is escaped when a space or tab follows it (a Pandoc letter or
    ///                 Roman-numeral list marker such as <c>a. </c>, <c>B. </c>, or <c>iv) </c>; file names
    ///                 such as <c>README.md</c> are left as is), and otherwise a leading ASCII punctuation
    ///                 character is escaped (block markers such as <c>-</c>, <c>+</c>, <c>&gt;</c>, <c>#</c>,
    ///                 <c>=</c>, or <c>(a)</c>).
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 Every occurrence of <c>\ ` * _ { } [ ] &lt; &gt; # | ~ ^ $ &amp; ! @</c> is preceded by
    ///                 a backslash. These start code spans, emphasis, links, images, HTML, entities, headings,
    ///                 tables, strikethrough, Pandoc citations, and Pandoc superscripts, subscripts, math, and
    ///                 attributes. Other punctuation (such as <c>( ) - + . / : = ' " % ? , ;</c>) is kept as is
    ///                 so that paths, rule IDs, and versions stay readable; it cannot start links, emphasis,
    ///                 code, HTML, or blocks in the middle of a line, and its line-start meanings are handled
    ///                 by step 2.
    ///             </description>
    ///         </item>
    ///     </list>
    ///     <para>
    ///         Known limitations: some renderer features are not prevented, so the rendered text can differ
    ///         from the SARIF text. These are Pandoc smart punctuation (<c>--</c> to an en dash, <c>...</c> to
    ///         an ellipsis, and straight to curly quotes) and GitHub features applied after Markdown parsing:
    ///         emoji codes such as <c>:warning:</c> replaced by an emoji, and mentions, issue references such
    ///         as <c>#12</c>, and bare URLs or e-mail addresses turned into links. The characters are still
    ///         backslash-escaped where they are in the escape set, but GitHub may still apply these features.
    ///         Stateless and thread-safe.
    ///     </para>
    /// </remarks>
    /// <param name="text">The plain text to escape. Must not be null; may be empty.</param>
    /// <param name="atLineStart">True when the text begins a line of the report.</param>
    /// <returns>The escaped Markdown text, without line breaks.</returns>
    internal static string EscapeMarkdown(string text, bool atLineStart = false)
    {
        var sb = new StringBuilder(text.Length + 8);
        AppendEscaped(sb, text, atLineStart);
        return sb.ToString();
    }

    /// <summary>
    ///     Appends text escaped by the rules of <see cref="EscapeMarkdown"/>.
    /// </summary>
    /// <remarks>
    ///     Shared worker for <see cref="EscapeMarkdown"/> and the message formatter, which builds its output
    ///     in a single <see cref="StringBuilder"/>.
    /// </remarks>
    /// <param name="sb">The StringBuilder to append to.</param>
    /// <param name="text">The plain text to escape. Must not be null; may be empty.</param>
    /// <param name="atLineStart">True when the text begins a line of the report.</param>
    private static void AppendEscaped(StringBuilder sb, string text, bool atLineStart = false)
    {
        // Step 1: keep the finding on one line by turning each line break into a single space
        text = ReplaceLineBreaks(text);
        var start = 0;

        // Step 2: at the start of a line, stop the text from forming a code block, list, quote, or heading
        if (atLineStart)
        {
            text = text.TrimStart();

            var digits = 0;
            while (digits < text.Length && char.IsAsciiDigit(text[digits]))
            {
                digits++;
            }

            if (digits > 0 && digits < text.Length && text[digits] is '.' or ')')
            {
                // Ordered-list marker such as "1." or "2)": escape the delimiter after the digits
                sb.Append(text, 0, digits).Append('\\').Append(text[digits]);
                start = digits + 1;
            }
            else if (IsLetterListMarker(text, out var letters))
            {
                // Pandoc letter or Roman-numeral list marker such as "a. ", "B.  ", or "iv) ": escape the delimiter
                sb.Append(text, 0, letters).Append('\\').Append(text[letters]);
                start = letters + 1;
            }
            else if (text.Length > 0 && IsAsciiPunctuation(text[0]))
            {
                // Any other block marker starts with ASCII punctuation, which may always be escaped
                sb.Append('\\').Append(text[0]);
                start = 1;
            }
        }

        // Step 3: escape every character that has an inline meaning anywhere in a line
        for (var i = start; i < text.Length; i++)
        {
            if (AlwaysEscaped.Contains(text[i]))
            {
                sb.Append('\\');
            }

            sb.Append(text[i]);
        }
    }

    /// <summary>
    ///     The characters that <see cref="EscapeMarkdown"/> escapes wherever they appear.
    /// </summary>
    /// <remarks>
    ///     All are ASCII punctuation, so a preceding backslash is a valid escape in CommonMark, GitHub, and
    ///     Pandoc Markdown. Escaping every backslash means a backslash from the SARIF text can never combine
    ///     with a following character (or a following link bracket) to form an escape of its own. The
    ///     <c>@</c> is escaped because Pandoc reads <c>@key</c>, <c>[@key]</c>, and <c>-@key</c> as citations.
    /// </remarks>
    private const string AlwaysEscaped = "\\`*_{}[]<>#|~^$&!@";

    /// <summary>
    ///     Determines whether text starts with ASCII letters followed by <c>.</c> or <c>)</c> and then a space or
    ///     tab, which Pandoc can read as a letter or Roman-numeral list marker.
    /// </summary>
    /// <remarks>
    ///     This matches every Pandoc letter and Roman-numeral marker and some text that is not a marker (such
    ///     as <c>xyz. </c>); escaping that text is harmless because it renders the same. Without the following
    ///     space or tab no renderer reads a list marker, so file names such as <c>a.py</c> are not matched.
    /// </remarks>
    /// <param name="text">The text, with line breaks already replaced and leading whitespace removed.</param>
    /// <param name="letters">The number of leading ASCII letters, which is the index of the delimiter.</param>
    /// <returns><see langword="true"/> when the text starts with such a marker; otherwise <see langword="false"/>.</returns>
    private static bool IsLetterListMarker(string text, out int letters)
    {
        letters = 0;
        while (letters < text.Length && char.IsAsciiLetter(text[letters]))
        {
            letters++;
        }

        return letters > 0 &&
               letters + 1 < text.Length &&
               text[letters] is '.' or ')' &&
               text[letters + 1] is ' ' or '\t';
    }

    /// <summary>
    ///     Determines whether a character is ASCII punctuation, which Markdown allows to be backslash-escaped.
    /// </summary>
    /// <param name="c">The character to test.</param>
    /// <returns><see langword="true"/> for a printable ASCII character that is not a letter or digit.</returns>
    private static bool IsAsciiPunctuation(char c)
    {
        return c > ' ' && c < '\u007F' && !char.IsAsciiLetterOrDigit(c);
    }

    /// <summary>
    ///     Replaces each line break with a single space.
    /// </summary>
    /// <param name="text">The text to process.</param>
    /// <returns>The text with each <c>\r\n</c>, <c>\r</c>, and <c>\n</c> replaced by one space.</returns>
    private static string ReplaceLineBreaks(string text)
    {
        return text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
    }
}
