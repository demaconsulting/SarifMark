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
    /// <param name="depth">The heading depth level (1-6) for the report title.</param>
    /// <param name="heading">Optional custom heading. If null, empty, or whitespace, defaults to "[ToolName] Analysis".</param>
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
    /// <param name="customHeading">Optional custom heading text. If null, empty, or whitespace, defaults to "[ToolName] Analysis".</param>
    private void AppendHeader(StringBuilder sb, string heading, string? customHeading)
    {
        // Use custom heading or default to "[ToolName] Analysis"
        var headingText = string.IsNullOrWhiteSpace(customHeading) ? $"{ToolName} Analysis" : customHeading;
        sb.AppendLine($"{heading} {headingText}");
        sb.AppendLine();

        // Add tool info on separate line
        sb.AppendLine($"**Tool:** {ToolName} {ToolVersion}");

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
                var locationInfo = FormatLocation(result.Uri, result.StartLine);
                sb.AppendLine($"{locationInfo}: {result.Level} [{result.RuleId}] {FormatMessage(result)}  ");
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
    ///     Formats the location information for a result.
    /// </summary>
    /// <param name="uri">The file URI.</param>
    /// <param name="startLine">The starting line number.</param>
    /// <returns>Formatted location string.</returns>
    private static string FormatLocation(string? uri, int? startLine)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return "(no location)";
        }

        return startLine.HasValue ? $"{uri}({startLine})" : uri;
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
    ///     link text followed by the URI in a code span. All remaining text has its square brackets escaped
    ///     so that stray brackets cannot form links or references, and the SARIF escapes <c>\[</c> and
    ///     <c>\]</c> are decoded to literal brackets (which are then Markdown-escaped like any other).
    /// </remarks>
    /// <param name="finding">The finding whose message is rendered.</param>
    /// <returns>The Markdown-safe message text.</returns>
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
                AppendEscaped(sb, pending.ToString(), escapeAllBackslashes: false, followedByLink: true);
                pending.Clear();
                AppendEmbeddedLink(sb, text, destination, finding);
                i = end;
                continue;
            }

            pending.Append(message[i]);
            i++;
        }

        AppendEscaped(sb, pending.ToString(), escapeAllBackslashes: false, followedByLink: false);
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
            AppendTextWithDetail(sb, text, related == null ? null : EscapeText(FormatLocation(related.Uri, related.StartLine)));
            return;
        }

        // An empty destination links nowhere, so only the text remains
        if (destination.Length == 0)
        {
            AppendTextWithDetail(sb, text, null);
            return;
        }

        // Absolute web-style URI: keep a real link, with the destination made safe for Markdown
        if (IsLinkableUri(destination))
        {
            // A preceding '!' would turn the link into an image, which fetches the target when rendered
            EscapeTrailingBang(sb);

            var linkText = text.Length > 0 ? text : destination;
            sb.Append('[');
            AppendEscaped(sb, linkText, escapeAllBackslashes: true, followedByLink: false);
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
    /// <param name="text">The decoded link text.</param>
    /// <param name="detail">The already Markdown-safe detail, or null when there is none.</param>
    private static void AppendTextWithDetail(StringBuilder sb, string text, string? detail)
    {
        AppendEscaped(sb, text, escapeAllBackslashes: true, followedByLink: false);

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
    ///     Percent-encodes the characters that would end or corrupt an inline Markdown link destination.
    /// </summary>
    /// <param name="destination">The link destination.</param>
    /// <returns>The destination safe to place between the parentheses of a Markdown link.</returns>
    private static string EncodeDestination(string destination)
    {
        var sb = new StringBuilder(destination.Length);
        foreach (var c in destination)
        {
            if (c is '(' or ')' or '<' or '>' or '[' or ']' or '\\' or '"')
            {
                sb.Append('%').Append(((int)c).ToString("X2"));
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
        text = text.Replace("\r", " ").Replace("\n", " ");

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
    ///     Escapes text for Markdown so that its square brackets can never form a link or reference.
    /// </summary>
    /// <remarks>
    ///     The text is always written inside parentheses, so a trailing backslash run is doubled too.
    /// </remarks>
    /// <param name="text">The text to escape.</param>
    /// <returns>The escaped text.</returns>
    private static string EscapeText(string text)
    {
        var sb = new StringBuilder(text.Length);
        AppendEscaped(sb, text, escapeAllBackslashes: false, followedByLink: true);
        return sb.ToString();
    }

    /// <summary>
    ///     Appends text with its square brackets escaped as <c>\[</c> and <c>\]</c>.
    /// </summary>
    /// <remarks>
    ///     Markdown reads a run of backslashes in pairs, so a bracket escape only works when the number of
    ///     backslashes directly before the bracket is odd. A run of literal backslashes that ends at a bracket
    ///     (or at the end of the text when the text is followed by a bracket or parenthesis) is therefore
    ///     doubled as a whole, which keeps the run's parity correct once the bracket's own escape is added.
    ///     Other backslashes are written verbatim, as SarifMark has always done for message text, unless the
    ///     text has been decoded from SARIF link-text escapes, in which case every backslash is doubled.
    /// </remarks>
    /// <param name="sb">The StringBuilder to append to.</param>
    /// <param name="text">The decoded text.</param>
    /// <param name="escapeAllBackslashes">True to double every backslash.</param>
    /// <param name="followedByLink">True when the next output character is a bracket or parenthesis.</param>
    private static void AppendEscaped(StringBuilder sb, string text, bool escapeAllBackslashes, bool followedByLink)
    {
        var i = 0;
        while (i < text.Length)
        {
            if (text[i] is '[' or ']')
            {
                sb.Append('\\').Append(text[i]);
                i++;
            }
            else if (text[i] == '\\')
            {
                // Find the end of the backslash run so the whole run is doubled or left alone together
                var end = i;
                while (end < text.Length && text[end] == '\\')
                {
                    end++;
                }

                var doubled = escapeAllBackslashes || RunIsFollowedByBracket(text, end, followedByLink);
                sb.Append('\\', doubled ? 2 * (end - i) : end - i);
                i = end;
            }
            else
            {
                sb.Append(text[i]);
                i++;
            }
        }
    }

    /// <summary>
    ///     Determines whether the text position after a backslash run holds, or will be followed by, a bracket.
    /// </summary>
    /// <param name="text">The text being escaped.</param>
    /// <param name="end">The index just after the backslash run.</param>
    /// <param name="followedByLink">True when the text is followed by a bracket or parenthesis in the output.</param>
    /// <returns>True when the backslash run would otherwise interact with a following bracket.</returns>
    private static bool RunIsFollowedByBracket(string text, int end, bool followedByLink)
    {
        return end < text.Length ? text[end] is '[' or ']' : followedByLink;
    }

    /// <summary>
    ///     Escapes a trailing <c>!</c> in the output so that a link appended next cannot become an image.
    /// </summary>
    /// <remarks>
    ///     An image would be fetched when the report is rendered. The <c>!</c> is already escaped when an
    ///     odd number of backslashes precedes it, so a backslash is added only when that count is even.
    /// </remarks>
    /// <param name="sb">The output written so far.</param>
    private static void EscapeTrailingBang(StringBuilder sb)
    {
        if (sb.Length == 0 || sb[^1] != '!')
        {
            return;
        }

        // Count the consecutive backslashes directly before the '!'
        var backslashes = 0;
        for (var i = sb.Length - 2; i >= 0 && sb[i] == '\\'; i--)
        {
            backslashes++;
        }

        if (backslashes % 2 == 0)
        {
            sb.Insert(sb.Length - 1, '\\');
        }
    }
}
