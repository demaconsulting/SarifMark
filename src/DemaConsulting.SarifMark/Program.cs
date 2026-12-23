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

using System.Reflection;
using System.Text.Json;

namespace DemaConsulting.SarifMark;

/// <summary>
///     Main program entry point for the SarifMark tool.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Gets the application version string.
    /// </summary>
    /// <remarks>
    ///     The version is derived from the assembly metadata in priority order:
    ///     <see cref="System.Reflection.AssemblyInformationalVersionAttribute"/> (NuGet package version),
    ///     then <see cref="System.Reflection.AssemblyName.Version"/> (assembly version),
    ///     then the fallback literal <c>"0.0.0"</c> if neither attribute is present.
    /// </remarks>
    internal static string Version
    {
        get
        {
            var assembly = typeof(Program).Assembly;
            return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                   ?? assembly.GetName().Version?.ToString()
                   ?? "0.0.0";
        }
    }

    /// <summary>
    ///     Main entry point for the SarifMark tool.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <c>help</c> command is answered first, by <see cref="HelpCommand"/>, before the
    ///         command-line options are parsed: <c>help</c> is a command and not an option, so
    ///         <see cref="Context.Create"/> would reject it. Its exit code is returned as is.
    ///     </para>
    ///     <para>
    ///         Expected failures (see <see cref="IsExpectedError"/>) have their messages written to
    ///         stderr as <c>Error: {message}</c>, and exit code 1 is returned without a stack trace. All
    ///         other exception types indicate unexpected conditions (bugs or environmental failures)
    ///         that should surface as unhandled exceptions to aid debugging and generate event-log
    ///         entries — they are written to stderr and re-thrown.
    ///     </para>
    /// </remarks>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code: 0 for success, non-zero for failure.</returns>
    internal static int Main(string[] args)
    {
        try
        {
            // Answer the help command before the options are parsed
            if (HelpCommand.Default.TryRun(args, out var helpExitCode))
            {
                return helpExitCode;
            }

            // Create context from arguments
            using var context = Context.Create(args);

            // Run the program logic
            Run(context);

            // Return the exit code from the context
            return context.ExitCode;
        }
        catch (Exception ex) when (IsExpectedError(ex))
        {
            // Print expected failures (bad arguments, file or data problems) and return error code
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            // Print unexpected exceptions and re-throw to generate event logs
            Console.Error.WriteLine($"Unexpected error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    ///     Determines whether an exception is an expected failure that is reported as a plain error.
    /// </summary>
    /// <param name="ex">The exception that reached <see cref="Main"/>. Must not be null.</param>
    /// <returns>
    ///     <see langword="true"/> for argument and operation errors, file-system errors
    ///     (<see cref="IOException"/> and its subclasses, <see cref="UnauthorizedAccessException"/>),
    ///     bad-data errors (<see cref="FormatException"/>, <see cref="InvalidDataException"/>), and
    ///     SARIF parser errors (<see cref="JsonException"/>); otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    ///     These failures come from what the user supplied (arguments, files, data), so a one-line
    ///     <c>Error:</c> message and exit code 1 serve the user better than a stack trace and a runtime
    ///     crash code. SarifMark parses SARIF with System.Text.Json and uses no network, so
    ///     <see cref="JsonException"/> is its only parser exception. Stateless and thread-safe.
    /// </remarks>
    internal static bool IsExpectedError(Exception ex) =>
        ex is ArgumentException
            or InvalidOperationException
            or IOException
            or UnauthorizedAccessException
            or FormatException
            or InvalidDataException
            or JsonException;

    /// <summary>
    ///     Runs the program logic based on the provided context.
    /// </summary>
    /// <remarks>
    ///     Implements priority-ordered dispatch: version query is handled first (before banner),
    ///     then the banner is printed for all other modes, followed by help, validate, and
    ///     SARIF analysis in priority order. Each mode returns immediately after handling,
    ///     so only the first matching condition executes.
    /// </remarks>
    /// <param name="context">The context containing command line arguments and program state.</param>
    internal static void Run(Context context)
    {
        // Priority 1: Version query
        if (context.Version)
        {
            context.WriteLine(Version);
            return;
        }

        // Print application banner
        PrintBanner(context);

        // Priority 2: Help
        if (context.Help)
        {
            PrintHelp(context);
            return;
        }

        // Priority 3: Self-Validation
        if (context.Validate)
        {
            Validation.Run(context);
            return;
        }

        // Priority 4: SARIF analysis processing
        ProcessSarifAnalysis(context);
    }

    /// <summary>
    ///     Prints the application banner.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintBanner(Context context)
    {
        context.WriteLine($"SarifMark version {Version}");
        context.WriteLine("Copyright (c) DEMA Consulting");
        context.WriteLine("");
    }

    /// <summary>
    ///     Prints usage information, ending with a pointer to the built-in help topics.
    /// </summary>
    /// <remarks>
    ///     Deprecated aliases (<c>--report-depth</c> for <c>--depth</c> and <c>--result</c> for
    ///     <c>--results</c>) are intentionally omitted from the help output to encourage use of the
    ///     canonical flag names. Both aliases remain accepted by <see cref="Context.Create"/> for
    ///     backwards compatibility with existing scripts.
    /// </remarks>
    /// <param name="context">The context for output.</param>
    private static void PrintHelp(Context context)
    {
        context.WriteLine($"Usage: {HelpCommand.ToolName} [options]");
        context.WriteLine($"       {HelpCommand.ToolName} help [topic]");
        context.WriteLine("");
        context.WriteLine("Options:");
        context.WriteLine("  -v, --version              Display version information");
        context.WriteLine("  -?, -h, --help             Display this help message");
        context.WriteLine("  --silent                   Suppress console output");
        context.WriteLine("  --validate                 Run self-validation");
        context.WriteLine("  --results <file>           Write validation results to file (.trx or .xml)");
        context.WriteLine("  --enforce                  Return non-zero exit code if issues found");
        context.WriteLine("  --log <file>               Write output to log file");
        context.WriteLine("  --sarif <file>             SARIF file to process");
        context.WriteLine("  --exclude <glob>           Exclude findings whose location matches glob (repeatable)");
        context.WriteLine("  --report <file>            Export analysis results to markdown file");
        context.WriteLine("  --depth <depth>            Markdown header depth for report (1-6, default: 1)");
        context.WriteLine("  --heading <text>           Custom heading for report (default: [ToolName] Analysis)");
        context.WriteLine("");
        context.WriteLine(HelpCommand.Default.Footer);
    }

    /// <summary>
    ///     Processes SARIF analysis results and generates reports as requested.
    /// </summary>
    /// <remarks>
    ///     This method performs file I/O by reading the SARIF file specified in
    ///     <see cref="Context.SarifFile"/> and optionally writing a markdown report to
    ///     <see cref="Context.ReportFile"/>. Each entry of <see cref="SarifResults.Warnings"/> is written
    ///     as <c>Warning: {warning}</c> through <see cref="Context.WriteWarning"/>, which does not change the
    ///     exit code, so a SARIF file with an unexpected version is still processed and reported. When <see cref="Context.ExcludeGlobs"/> is
    ///     non-empty, <see cref="SarifResults.Exclude"/> is applied immediately after reading
    ///     and before the enforcement check or report generation, so excluded findings never
    ///     influence either downstream step. The following exception types are absorbed and
    ///     routed through <see cref="Context.WriteError"/> rather than propagated:
    ///     <see cref="FileNotFoundException"/> and <see cref="InvalidOperationException"/> (SARIF
    ///     read failures — I/O and access errors are wrapped as <see cref="InvalidOperationException"/>
    ///     by <see cref="SarifResults.Read"/>), and <see cref="IOException"/>,
    ///     <see cref="UnauthorizedAccessException"/>, <see cref="ArgumentException"/>, and
    ///     <see cref="NotSupportedException"/> (report write failures).
    /// </remarks>
    /// <param name="context">The context containing command line arguments and program state.</param>
    private static void ProcessSarifAnalysis(Context context)
    {
        // Validate required parameters
        if (string.IsNullOrWhiteSpace(context.SarifFile))
        {
            context.WriteError("Error: --sarif parameter is required");
            return;
        }

        context.WriteLine($"SARIF File: {context.SarifFile}");

        // Read SARIF results
        context.WriteLine("Reading SARIF file...");
        SarifResults sarifResults;
        try
        {
            sarifResults = SarifResults.Read(context.SarifFile);

            // Reading warnings (such as an unexpected SARIF version) are shown but never fail the run
            foreach (var warning in sarifResults.Warnings)
            {
                context.WriteWarning($"Warning: {warning}");
            }

            foreach (var run in sarifResults.Runs)
            {
                context.WriteLine($"Tool: {run.ToolName} {run.ToolVersion}");
                context.WriteLine($"Results: {run.ResultCount}");
            }
        }
        catch (FileNotFoundException ex)
        {
            context.WriteError($"Error: {ex.Message}");
            return;
        }
        catch (InvalidOperationException ex)
        {
            context.WriteError($"Error: {ex.Message}");
            return;
        }

        // Apply --exclude glob filtering, if requested, before enforcement or report
        // generation so that excluded findings never influence either downstream step
        if (context.ExcludeGlobs.Count > 0)
        {
            var beforeCount = sarifResults.Runs.Sum(run => run.ResultCount);
            sarifResults = sarifResults.Exclude(context.ExcludeGlobs);
            var afterCount = sarifResults.Runs.Sum(run => run.ResultCount);
            context.WriteLine($"Excluded {beforeCount - afterCount} finding(s) matching --exclude patterns.");
        }

        // Check enforcement if requested
        if (context.Enforce && sarifResults.HasIssues)
        {
            context.WriteError("Error: Issues found in SARIF file");
        }

        // Export report if requested
        if (context.ReportFile != null)
        {
            context.WriteLine($"Writing report to {context.ReportFile}...");
            try
            {
                // Create the folder of the report file when it does not exist, then write the report
                var markdown = sarifResults.ToMarkdown(context.Depth, context.Heading);
                PathHelpers.CreateParentDirectory(context.ReportFile);
                File.WriteAllText(context.ReportFile, markdown);
                context.WriteLine("Report generated successfully.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                context.WriteError($"Error: Failed to write report: {ex.Message}");
            }
        }
    }
}
