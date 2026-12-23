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
using System.Text.Json;
using Microsoft.Extensions.FileSystemGlobbing;

namespace DemaConsulting.SarifMark;

/// <summary>
///     Represents the results from reading a SARIF file.
/// </summary>
public record SarifResults
{
    /// <summary>
    ///     Gets the collection of all parsed runs.
    /// </summary>
    public IReadOnlyList<SarifRun> Runs { get; }

    /// <summary>
    ///     Gets the warnings found while reading the SARIF file, in the order they were found.
    /// </summary>
    /// <remarks>
    ///     A warning describes something that may make the report incomplete but does not stop the file
    ///     from being read, such as a SARIF version other than 2.1.0. Each entry is a complete sentence
    ///     without a "Warning:" prefix; the caller decides how to show it. Empty when there are none.
    /// </remarks>
    public IReadOnlyList<string> Warnings { get; }

    /// <summary>
    ///     Gets a value indicating whether any run contains results.
    /// </summary>
    public bool HasIssues => Runs.Any(r => r.HasIssues);

    /// <summary>
    ///     The SARIF version that SarifMark is written for.
    /// </summary>
    private const string SupportedVersion = "2.1.0";

    /// <summary>
    ///     Internal constructor for SARIF results built from one or more parsed runs.
    /// </summary>
    /// <param name="runs">The collection of parsed runs.</param>
    /// <param name="warnings">The warnings found while reading, or null when there are none.</param>
    internal SarifResults(IReadOnlyList<SarifRun> runs, IReadOnlyList<string>? warnings = null)
    {
        Runs = runs;
        Warnings = warnings ?? [];
    }

    /// <summary>
    ///     Reads a SARIF file and extracts the results.
    /// </summary>
    /// <remarks>
    ///     A file without a <c>version</c> property, a <c>runs</c> array, or a tool driver in each run is
    ///     rejected. A file that declares a version other than 2.1.0 is still read, because most versions
    ///     share the same layout, but a warning is added to <see cref="Warnings"/> so the caller can tell
    ///     the user that the report may be incomplete. Reads the file; stateless and thread-safe otherwise.
    /// </remarks>
    /// <param name="filePath">The path to the SARIF file.</param>
    /// <returns>A SarifResults record containing the extracted information.</returns>
    /// <exception cref="ArgumentException">Thrown when the file path is null or empty.</exception>
    /// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the SARIF file cannot be read or is invalid or malformed.</exception>
    public static SarifResults Read(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"SARIF file not found: {filePath}", filePath);
        }

        try
        {
            var json = File.ReadAllText(filePath);
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            var runsElement = ValidateSarifStructure(root);
            var warnings = new List<string>();
            var versionWarning = CheckVersion(root);
            if (versionWarning != null)
            {
                warnings.Add(versionWarning);
            }

            var runs = new List<SarifRun>();
            foreach (var runElement in runsElement.EnumerateArray())
            {
                var (toolName, toolVersion) = ExtractToolInformation(runElement);
                var results = ParseResults(runElement);
                var fileCount = ExtractFileCount(runElement);
                runs.Add(new SarifRun(toolName, toolVersion, results, fileCount));
            }

            return new SarifResults(runs, warnings);
        }
        catch (FileNotFoundException)
        {
            // FileNotFoundException is a subclass of IOException; re-throw explicitly so the
            // documented FileNotFoundException contract is preserved in the race-condition case
            // where the file is deleted between the File.Exists check and File.ReadAllText.
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException($"Could not read SARIF file '{filePath}': {ex.Message}", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Invalid JSON in SARIF file: {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Validates the SARIF file structure and returns the runs array element.
    /// </summary>
    /// <param name="root">The root JSON element.</param>
    /// <returns>The runs array element.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the SARIF structure is invalid.</exception>
    private static JsonElement ValidateSarifStructure(JsonElement root)
    {
        if (!root.TryGetProperty("version", out _))
        {
            throw new InvalidOperationException("Invalid SARIF file: missing 'version' property.");
        }

        if (!root.TryGetProperty("runs", out var runsElement) || runsElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("Invalid SARIF file: missing or invalid 'runs' array.");
        }

        if (runsElement.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("Invalid SARIF file: 'runs' array is empty.");
        }

        return runsElement;
    }

    /// <summary>
    ///     Checks the declared SARIF version and describes any mismatch as a warning.
    /// </summary>
    /// <remarks>
    ///     SarifMark is written for SARIF 2.1.0. Other versions are read anyway (the properties SarifMark
    ///     uses are largely unchanged), so a mismatch is a warning rather than an error. A <c>version</c>
    ///     that is not a JSON string (for example the number <c>2</c>) is shown as its raw JSON text. The
    ///     comparison is ordinal, so only the exact string <c>2.1.0</c> is accepted silently. The version
    ///     comes from the file and the warning is written to the console, so each control character in it
    ///     (such as the escape character that starts a terminal escape sequence) is shown as its
    ///     <c>\uXXXX</c> escape instead of being written as is.
    /// </remarks>
    /// <param name="root">The root JSON element, already checked to have a <c>version</c> property.</param>
    /// <returns>
    ///     The warning text, with control characters in the declared version replaced by <c>\uXXXX</c>
    ///     escapes, or null when the version is 2.1.0.
    /// </returns>
    private static string? CheckVersion(JsonElement root)
    {
        var versionElement = root.GetProperty("version");
        if (versionElement.ValueKind == JsonValueKind.String &&
            string.Equals(versionElement.GetString(), SupportedVersion, StringComparison.Ordinal))
        {
            return null;
        }

        var declared = versionElement.ValueKind == JsonValueKind.String
            ? versionElement.GetString() ?? string.Empty
            : versionElement.GetRawText();
        return $"SARIF version '{ReplaceControlCharacters(declared)}' is not {SupportedVersion}; the report may be incomplete.";
    }

    /// <summary>
    ///     Replaces each control character with its <c>\uXXXX</c> escape.
    /// </summary>
    /// <remarks>
    ///     Control characters are those of <see cref="char.IsControl(char)"/>: U+0000 to U+001F (including tab,
    ///     carriage return, and line feed), U+007F, and U+0080 to U+009F. Each one becomes the six characters
    ///     <c>\u</c> and four uppercase hexadecimal digits (for example the escape character becomes
    ///     <c>\u001B</c>), which keeps the value identifiable, is plain ASCII on every console, and matches how
    ///     the character is written in SARIF JSON.
    /// </remarks>
    /// <param name="text">The text to clean.</param>
    /// <returns>The text without control characters; the same instance when it contains none.</returns>
    private static string ReplaceControlCharacters(string text)
    {
        if (!text.Any(char.IsControl))
        {
            return text;
        }

        var sb = new StringBuilder(text.Length + 16);
        foreach (var c in text)
        {
            if (char.IsControl(c))
            {
                sb.Append("\\u").Append(((int)c).ToString("X4"));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    ///     Extracts tool information from a run element.
    /// </summary>
    /// <param name="runElement">The run JSON element.</param>
    /// <returns>A tuple containing the tool name and version.</returns>
    /// <exception cref="InvalidOperationException">Thrown when tool information is missing.</exception>
    private static (string ToolName, string ToolVersion) ExtractToolInformation(JsonElement runElement)
    {
        if (!runElement.TryGetProperty("tool", out var toolElement))
        {
            throw new InvalidOperationException("Invalid SARIF file: missing 'tool' property in run.");
        }

        if (!toolElement.TryGetProperty("driver", out var driverElement))
        {
            throw new InvalidOperationException("Invalid SARIF file: missing 'driver' property in tool.");
        }

        var toolName = driverElement.TryGetProperty("name", out var nameElement)
            ? nameElement.GetString() ?? "Unknown"
            : "Unknown";

        var toolVersion = ExtractToolVersion(driverElement);

        return (toolName, toolVersion);
    }

    /// <summary>
    ///     Extracts the tool version from a driver element.
    ///     Checks multiple version fields in priority order: version, semanticVersion, dottedQuadFileVersion.
    /// </summary>
    /// <param name="driverElement">The driver JSON element.</param>
    /// <returns>The tool version string, or "Unknown" if no version field is found.</returns>
    private static string ExtractToolVersion(JsonElement driverElement)
    {
        // Priority 1: version field
        if (driverElement.TryGetProperty("version", out var versionElement))
        {
            var version = versionElement.GetString();
            if (!string.IsNullOrWhiteSpace(version))
            {
                return version;
            }
        }

        // Priority 2: semanticVersion field
        if (driverElement.TryGetProperty("semanticVersion", out var semanticVersionElement))
        {
            var semanticVersion = semanticVersionElement.GetString();
            if (!string.IsNullOrWhiteSpace(semanticVersion))
            {
                return semanticVersion;
            }
        }

        // Priority 3: dottedQuadFileVersion field
        if (driverElement.TryGetProperty("dottedQuadFileVersion", out var dottedQuadElement))
        {
            var dottedQuadVersion = dottedQuadElement.GetString();
            if (!string.IsNullOrWhiteSpace(dottedQuadVersion))
            {
                return dottedQuadVersion;
            }
        }

        return "Unknown";
    }

    /// <summary>
    ///     Parses all results from a run element, excluding suppressed results.
    /// </summary>
    /// <param name="runElement">The run JSON element.</param>
    /// <returns>A list of parsed SARIF findings.</returns>
    private static List<SarifFinding> ParseResults(JsonElement runElement)
    {
        var results = new List<SarifFinding>();

        if (!runElement.TryGetProperty("results", out var resultsElement) ||
            resultsElement.ValueKind != JsonValueKind.Array)
        {
            return results;
        }

        foreach (var resultElement in resultsElement.EnumerateArray())
        {
            // Skip suppressed results
            if (IsSuppressed(resultElement))
            {
                continue;
            }

            results.Add(ParseResult(resultElement));
        }

        return results;
    }

    /// <summary>
    ///     Extracts the file count from the 'artifacts' array of the run element.
    /// </summary>
    /// <param name="runElement">The run JSON element.</param>
    /// <returns>The number of artifacts in the run, or zero if the artifacts array is absent.</returns>
    private static int ExtractFileCount(JsonElement runElement)
    {
        if (runElement.TryGetProperty("artifacts", out var artifactsElement) &&
            artifactsElement.ValueKind == JsonValueKind.Array)
        {
            return artifactsElement.GetArrayLength();
        }

        return 0;
    }

    /// <summary>
    ///     Determines if a result is suppressed.
    /// </summary>
    /// <param name="resultElement">The result JSON element.</param>
    /// <returns>True if the result has suppressions; otherwise, false.</returns>
    private static bool IsSuppressed(JsonElement resultElement)
    {
        if (resultElement.TryGetProperty("suppressions", out var suppressionsElement) &&
            suppressionsElement.ValueKind == JsonValueKind.Array)
        {
            return suppressionsElement.EnumerateArray().Any();
        }

        return false;
    }

    /// <summary>
    ///     Parses a single result element.
    /// </summary>
    /// <param name="resultElement">The result JSON element.</param>
    /// <returns>A parsed SARIF finding.</returns>
    private static SarifFinding ParseResult(JsonElement resultElement)
    {
        var ruleId = resultElement.TryGetProperty("ruleId", out var ruleIdElement)
            ? ruleIdElement.GetString() ?? string.Empty
            : string.Empty;

        var level = resultElement.TryGetProperty("level", out var levelElement)
            ? levelElement.GetString() ?? "warning"
            : "warning";

        var message = ParseMessage(resultElement);
        var (uri, startLine) = ParseLocation(resultElement);
        var relatedLocations = ParseRelatedLocations(resultElement);

        return new SarifFinding(ruleId, level, message, uri, startLine, relatedLocations);
    }

    /// <summary>
    ///     Parses the <c>relatedLocations</c> array of a result element, keeping the entries that embedded
    ///     message links can refer to.
    /// </summary>
    /// <remarks>
    ///     Only entries with a non-negative integer <c>id</c> are kept (SARIF 2.1.0 §3.11.6 forbids negative
    ///     link targets, and an entry without an <c>id</c> cannot be the target of a link). When several
    ///     entries share an <c>id</c> the first one wins, so a malformed file still resolves deterministically.
    /// </remarks>
    /// <param name="resultElement">The result JSON element.</param>
    /// <returns>The identifiable related locations in file order; empty when there are none.</returns>
    private static List<SarifFinding.RelatedLocation> ParseRelatedLocations(JsonElement resultElement)
    {
        var related = new List<SarifFinding.RelatedLocation>();

        if (!resultElement.TryGetProperty("relatedLocations", out var relatedElement) ||
            relatedElement.ValueKind != JsonValueKind.Array)
        {
            return related;
        }

        foreach (var locationElement in relatedElement.EnumerateArray())
        {
            // An entry that is not an object, or that has no usable id, can never be a link target
            if (locationElement.ValueKind != JsonValueKind.Object ||
                !locationElement.TryGetProperty("id", out var idElement) ||
                !idElement.TryGetInt32(out var id) ||
                id < 0 ||
                related.Any(r => r.Id == id))
            {
                continue;
            }

            // Reuse the result-location parsing so related locations are described exactly like locations
            string? uri = null;
            int? startLine = null;
            if (locationElement.TryGetProperty("physicalLocation", out var physicalLocationElement))
            {
                uri = ParseUri(physicalLocationElement);
                startLine = ParseStartLine(physicalLocationElement);
            }

            related.Add(new SarifFinding.RelatedLocation(id, uri, startLine));
        }

        return related;
    }

    /// <summary>
    ///     Parses the message from a result element.
    /// </summary>
    /// <param name="resultElement">The result JSON element.</param>
    /// <returns>The message text.</returns>
    private static string ParseMessage(JsonElement resultElement)
    {
        if (resultElement.TryGetProperty("message", out var messageElement) &&
            messageElement.TryGetProperty("text", out var messageTextElement))
        {
            return messageTextElement.GetString() ?? string.Empty;
        }

        return string.Empty;
    }

    /// <summary>
    ///     Parses location information from a result element.
    /// </summary>
    /// <param name="resultElement">The result JSON element.</param>
    /// <returns>A tuple containing the URI and start line.</returns>
    private static (string? Uri, int? StartLine) ParseLocation(JsonElement resultElement)
    {
        if (!resultElement.TryGetProperty("locations", out var locationsElement) ||
            locationsElement.ValueKind != JsonValueKind.Array)
        {
            return (null, null);
        }

        var firstLocation = locationsElement.EnumerateArray().FirstOrDefault();
        if (firstLocation.ValueKind == JsonValueKind.Undefined ||
            !firstLocation.TryGetProperty("physicalLocation", out var physicalLocationElement))
        {
            return (null, null);
        }

        var uri = ParseUri(physicalLocationElement);
        var startLine = ParseStartLine(physicalLocationElement);

        return (uri, startLine);
    }

    /// <summary>
    ///     Parses the URI from a physical location element.
    /// </summary>
    /// <param name="physicalLocationElement">The physical location JSON element.</param>
    /// <returns>The URI string or null.</returns>
    private static string? ParseUri(JsonElement physicalLocationElement)
    {
        if (physicalLocationElement.TryGetProperty("artifactLocation", out var artifactLocationElement) &&
            artifactLocationElement.TryGetProperty("uri", out var uriElement))
        {
            return uriElement.GetString();
        }

        return null;
    }

    /// <summary>
    ///     Parses the start line from a physical location element.
    /// </summary>
    /// <param name="physicalLocationElement">The physical location JSON element.</param>
    /// <returns>The start line number or null.</returns>
    private static int? ParseStartLine(JsonElement physicalLocationElement)
    {
        if (physicalLocationElement.TryGetProperty("region", out var regionElement) &&
            regionElement.TryGetProperty("startLine", out var startLineElement) &&
            startLineElement.TryGetInt32(out var startLine))
        {
            return startLine;
        }

        return null;
    }

    /// <summary>
    ///     Filters out findings whose <see cref="SarifFinding.Uri"/> matches any of the supplied
    ///     glob patterns.
    /// </summary>
    /// <remarks>
    ///     This method exists so callers can drop findings from generated code or vendored
    ///     dependencies (e.g. `bin`/`obj` output) after a SARIF file has been parsed, without
    ///     needing to re-run the originating analysis tool with a narrower scope — several
    ///     analysis tools (notably CodeQL) do not offer a post-hoc way to exclude paths from an
    ///     already-produced SARIF file. Matching is performed with
    ///     <see cref="Microsoft.Extensions.FileSystemGlobbing.Matcher"/> against an in-memory file
    ///     list, so no path referenced by a finding needs to exist on disk. Findings with a
    ///     <see langword="null"/> <see cref="SarifFinding.Uri"/> are always retained because there
    ///     is no path to test against the supplied patterns.
    /// </remarks>
    /// <param name="globPatterns">
    ///     The collection of glob patterns to match against each finding's <see cref="SarifFinding.Uri"/>.
    ///     A finding is excluded when its <c>Uri</c> matches at least one pattern in this collection.
    /// </param>
    /// <returns>
    ///     A new <see cref="SarifResults"/> instance with matching findings removed from every run,
    ///     preserving each run's <see cref="SarifRun.ToolName"/>, <see cref="SarifRun.ToolVersion"/>,
    ///     and <see cref="SarifRun.FileCount"/>, and keeping the same <see cref="Warnings"/>. Returns this same
    ///     instance unchanged when
    ///     <paramref name="globPatterns"/> is <see langword="null"/> or empty.
    /// </returns>
    public SarifResults Exclude(IReadOnlyList<string>? globPatterns)
    {
        // No patterns means nothing to filter - return the same instance to avoid an
        // unnecessary allocation when --exclude was not supplied
        if (globPatterns is not { Count: > 0 })
        {
            return this;
        }

        // Build a single Matcher covering every supplied pattern; each pattern is added as an
        // independent "include" rule so a finding is excluded if it matches any one of them
        var matcher = new Matcher();
        foreach (var pattern in globPatterns)
        {
            matcher.AddInclude(pattern);
        }

        var filteredRuns = new List<SarifRun>(Runs.Count);
        foreach (var run in Runs)
        {
            var filteredResults = run.Results
                .Where(finding => !IsExcluded(matcher, finding.Uri))
                .ToList();

            filteredRuns.Add(new SarifRun(run.ToolName, run.ToolVersion, filteredResults, run.FileCount));
        }

        return new SarifResults(filteredRuns, Warnings);
    }

    /// <summary>
    ///     Determines whether a finding's URI matches any pattern in the supplied matcher.
    /// </summary>
    /// <param name="matcher">The matcher configured with one or more exclusion glob patterns.</param>
    /// <param name="uri">The finding's file URI, or null when no physical location is associated.</param>
    /// <returns>
    ///     <see langword="false"/> when <paramref name="uri"/> is <see langword="null"/> (null-URI
    ///     findings are always retained); otherwise <see langword="true"/> when <paramref name="uri"/>
    ///     matches at least one pattern in <paramref name="matcher"/>.
    /// </returns>
    private static bool IsExcluded(Matcher matcher, string? uri)
    {
        // Findings with no location can never match a path-based glob pattern, so they are
        // always retained rather than passed to the matcher
        if (uri == null)
        {
            return false;
        }

        // A fixed root of "/" is used (rather than the current working directory, which is the
        // Matcher's implicit default) so that both relative URIs (e.g. "src/File.cs") and
        // absolute URIs (Unix-style "/repo/..." or Windows-style "C:/repo/...") are matched
        // consistently against the supplied patterns regardless of the process's actual working
        // directory; this was confirmed empirically because the Matcher's default relative-path
        // resolution silently drops absolute paths that fall outside the current directory.
        return matcher.Match("/", [uri]).HasMatches;
    }

    /// <summary>
    ///     Converts the SARIF results to markdown format.
    /// </summary>
    /// <remarks>
    ///     A multi-run report numbers each run's heading, <c>{heading} (#N)</c> or
    ///     <c>{ToolName} Analysis (#N)</c>. The custom heading is the caller's own text and is written as
    ///     supplied; the tool name comes from the SARIF file and is escaped (see
    ///     <see cref="SarifRun.DefaultHeading"/>). Stateless and thread-safe.
    /// </remarks>
    /// <param name="depth">The heading depth level (1-6) for the report title.</param>
    /// <param name="heading">Optional custom heading, written as supplied. If null, empty, or whitespace, defaults to "[ToolName] Analysis".</param>
    /// <returns>Markdown representation of the SARIF results.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when depth is not between 1 and 6.</exception>
    public string ToMarkdown(int depth, string? heading = null)
    {
        if (depth < 1 || depth > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(depth), depth, "Depth must be between 1 and 6");
        }

        if (Runs.Count == 1)
        {
            return Runs[0].ToMarkdown(depth, heading);
        }

        // Multi-run: concatenate all runs with indexed headings
        var sb = new StringBuilder();
        for (var i = 0; i < Runs.Count; i++)
        {
            var run = Runs[i];
            var runHeading = !string.IsNullOrWhiteSpace(heading)
                ? $"{heading} (#{i + 1})"
                : $"{run.DefaultHeading} (#{i + 1})";
            sb.Append(run.ToMarkdown(depth, runHeading));
        }

        return sb.ToString();
    }
}
