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

namespace DemaConsulting.SarifMark;

/// <summary>
///     Represents a single SARIF finding from a SARIF file.
/// </summary>
public record SarifFinding
{
    /// <summary>
    ///     Gets the rule identifier that links this finding back to the tool rule definition,
    ///     allowing report readers to look up the rule documentation for the flagged issue.
    /// </summary>
    public string RuleId { get; }

    /// <summary>
    ///     Gets the severity level (error, warning, or note) that determines how the finding
    ///     is classified and displayed in the generated markdown report.
    /// </summary>
    public string Level { get; }

    /// <summary>
    ///     Gets the descriptive message text that explains what the finding means and how
    ///     to address the flagged issue.
    /// </summary>
    public string Message { get; }

    /// <summary>
    ///     Gets the file URI where the finding was detected, enabling report readers to
    ///     navigate directly to the affected source file. Null when no physical location
    ///     is associated with the finding.
    /// </summary>
    public string? Uri { get; }

    /// <summary>
    ///     Gets the starting line number within the file, providing precise location
    ///     information for direct navigation to the affected code. Null when no line
    ///     information is available in the SARIF data.
    /// </summary>
    public int? StartLine { get; }

    /// <summary>
    ///     Gets the related locations of the finding that carry a usable <c>id</c>, so that embedded
    ///     message links of the form <c>[text](n)</c> can be resolved to the location they refer to.
    ///     Empty when the SARIF result has no identifiable related locations.
    /// </summary>
    public IReadOnlyList<RelatedLocation> RelatedLocations { get; }

    /// <summary>
    ///     Represents one entry of a SARIF result's <c>relatedLocations</c> array, which is the target
    ///     of an embedded message link whose destination is the entry's <c>id</c> (SARIF 2.1.0 §3.11.6).
    /// </summary>
    /// <param name="Id">The non-negative location identifier that embedded links refer to.</param>
    /// <param name="Uri">The file URI of the related location, or null when it has none.</param>
    /// <param name="StartLine">The starting line of the related location, or null when it has none.</param>
    public sealed record RelatedLocation(int Id, string? Uri, int? StartLine);

    /// <summary>
    ///     Internal constructor to enforce that instances are only created through the validated parsing pipeline.
    /// </summary>
    /// <remarks>
    ///     The constructor is <see langword="internal"/> to restrict instantiation to the parsing pipeline:
    ///     only <c>SarifResults.ParseResults</c> should construct <see cref="SarifFinding"/> instances,
    ///     ensuring every finding passes through the validated SARIF extraction logic before it reaches
    ///     report generation. The project file includes
    ///     <c>&lt;InternalsVisibleTo Include="DemaConsulting.SarifMark.Tests" /&gt;</c>,
    ///     which grants the test assembly permission to construct instances directly for unit testing
    ///     without relaxing the access restriction for production consumers.
    /// </remarks>
    /// <param name="ruleId">The rule identifier.</param>
    /// <param name="level">The level of the finding.</param>
    /// <param name="message">The message text.</param>
    /// <param name="uri">The file URI.</param>
    /// <param name="startLine">The starting line number.</param>
    /// <param name="relatedLocations">
    ///     The related locations that embedded message links can refer to; null or empty is normalized to a
    ///     shared empty list so that findings without related locations are represented identically.
    /// </param>
    internal SarifFinding(
        string ruleId,
        string level,
        string message,
        string? uri,
        int? startLine,
        IReadOnlyList<RelatedLocation>? relatedLocations = null)
    {
        RuleId = ruleId;
        Level = level;
        Message = message;
        Uri = uri;
        StartLine = startLine;
        RelatedLocations = relatedLocations is { Count: > 0 } ? relatedLocations : Array.Empty<RelatedLocation>();
    }

    /// <summary>
    ///     Determines value equality, comparing <see cref="RelatedLocations"/> element by element.
    /// </summary>
    /// <remarks>
    ///     The compiler-generated record equality would compare the related-location list by reference,
    ///     which would make two findings parsed from the same SARIF content unequal. Related locations are
    ///     part of the finding's value because they change how its message is rendered (embedded links are
    ///     resolved against them), so they are compared by value rather than ignored; the elements are
    ///     records and compare by value. Findings without related locations compare exactly as they did
    ///     before related locations existed.
    /// </remarks>
    /// <param name="other">The finding to compare with.</param>
    /// <returns><see langword="true"/> when all members, including the related locations, are equal.</returns>
    public virtual bool Equals(SarifFinding? other)
    {
        return other is not null &&
               EqualityContract == other.EqualityContract &&
               RuleId == other.RuleId &&
               Level == other.Level &&
               Message == other.Message &&
               Uri == other.Uri &&
               StartLine == other.StartLine &&
               RelatedLocations.SequenceEqual(other.RelatedLocations);
    }

    /// <summary>
    ///     Computes a hash code consistent with <see cref="Equals(SarifFinding)"/>, including the related locations.
    /// </summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(EqualityContract);
        hash.Add(RuleId);
        hash.Add(Level);
        hash.Add(Message);
        hash.Add(Uri);
        hash.Add(StartLine);
        foreach (var related in RelatedLocations)
        {
            hash.Add(related);
        }

        return hash.ToHashCode();
    }
}
