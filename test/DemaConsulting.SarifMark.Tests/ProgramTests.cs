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
///     Unit tests for the Program class.
/// </summary>
[Collection(ConsoleCollection.Name)]
public class ProgramTests
{
    /// <summary>
    ///     Test that Main with no arguments returns error due to missing sarif parameter.
    /// </summary>
    [Fact]
    public void Program_Main_NoArguments_ReturnsError()
    {
        // Arrange
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            // Act
            var result = Program.Main([]);

            // Assert
            Assert.Equal(1, result);
            Assert.Contains("SarifMark version", outWriter.ToString());
            Assert.Contains("--sarif parameter is required", errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main with --version flag displays version only.
    /// </summary>
    [Fact]
    public void Program_Main_VersionFlag_DisplaysVersionOnly()
    {
        // Arrange
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act
            var result = Program.Main(["--version"]);

            // Assert
            Assert.Equal(0, result);
            var output = outWriter.ToString().Trim();
            Assert.Matches(@"^\d+\.\d+\.\d+(?:-[\w.-]+)?(?:\+[\w.-]+)?$", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main with --help flag displays help with banner.
    /// </summary>
    [Fact]
    public void Program_Main_HelpFlag_DisplaysHelp()
    {
        // Arrange
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act
            var result = Program.Main(["--help"]);

            // Assert
            Assert.Equal(0, result);
            var output = outWriter.ToString();
            Assert.Contains("SarifMark version", output);
            Assert.Contains("Copyright", output);
            Assert.Contains("Usage:", output);
            Assert.Contains("--version", output);
            Assert.Contains("--help", output);
            Assert.Contains("--silent", output);
            Assert.Contains("--validate", output);
            Assert.Contains("--results", output);
            Assert.Contains("--enforce", output);
            Assert.Contains("--log", output);
            Assert.Contains("--sarif", output);
            Assert.Matches(@"--report(?!-)", output);
            Assert.Contains("--depth", output);
            Assert.Contains("--heading", output);
            Assert.Contains("--exclude <glob>", output);
            Assert.Contains($"{HelpCommand.ToolName} help [topic]", output);
            Assert.EndsWith(HelpCommand.Default.Footer, output.TrimEnd());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main answers the help verb from the help cards before the options are parsed.
    /// </summary>
    [Fact]
    public void Program_Main_HelpVerb_PrintsHelpIndex()
    {
        // Arrange: capture console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act: invoke Main with the help verb, which is not an option
            var result = Program.Main(["help"]);

            // Assert: the topic index is printed without the banner, and the exit code is success
            var output = outWriter.ToString();
            Assert.Equal(0, result);
            Assert.Contains($"{HelpCommand.ToolName} help {HelpCommand.RootCardIds[0]}", output);
            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main with unknown argument returns error.
    /// </summary>
    [Fact]
    public void Program_Main_UnknownArgument_ReturnsError()
    {
        // Arrange
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act
            var result = Program.Main(["--unknown"]);

            // Assert
            Assert.Equal(1, result);
            Assert.Contains("Unsupported argument", errWriter.ToString());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main with --validate flag runs self-validation.
    /// </summary>
    [Fact]
    public void Program_Main_ValidateFlag_RunsValidation()
    {
        // Arrange
        var resultsFile = Path.Combine(Path.GetTempPath(), $"validate-results-{Guid.NewGuid()}.trx");

        try
        {
            // Act - run in silent mode with a results file to prove validation ran
            var result = Program.Main(["--validate", "--silent", "--results", resultsFile]);

            // Assert
            Assert.Equal(0, result);
            Assert.True(File.Exists(resultsFile), "Results file was not created — validation did not run");
            var content = File.ReadAllText(resultsFile);
            Assert.Contains("<TestRun", content);
        }
        finally
        {
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that Main processes a valid SARIF file successfully.
    /// </summary>
    [Fact]
    public void Program_Main_ValidSarifFile_ProcessesSuccessfully()
    {
        // Arrange
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act
            var result = Program.Main(["--sarif", sarifFile]);

            // Assert
            Assert.Equal(0, result);
            Assert.Contains("Tool: TestTool", outWriter.ToString());
            Assert.Contains("1.0.0", outWriter.ToString());
            Assert.Contains("Results: 1", outWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main with --silent flag suppresses banner output.
    /// </summary>
    [Fact]
    public void Program_Main_SilentFlag_SuppressesBanner()
    {
        // Arrange
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act
            var result = Program.Main(["--silent", "--sarif", sarifFile]);

            // Assert
            Assert.Equal(0, result);
            var output = outWriter.ToString();
            Assert.DoesNotContain("SarifMark version", output);
            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that enforce flag returns error exit code when issues are found.
    /// </summary>
    [Fact]
    public void Program_Main_EnforceFlagWithIssues_ReturnsError()
    {
        // Arrange
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            // Act
            var result = Program.Main(["--sarif", sarifFile, "--enforce"]);

            // Assert
            Assert.Equal(1, result);
            Assert.Contains("Issues found", errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main writes a warning to stderr for a SARIF file that declares a version other than
    ///     2.1.0, still processes the file, and returns zero.
    /// </summary>
    [Fact]
    public void Program_Main_NonStandardSarifVersion_WritesWarningAndReturnsZero()
    {
        // Arrange
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "old-version.sarif");
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            // Act
            var result = Program.Main(["--sarif", sarifFile]);

            // Assert
            Assert.Equal(0, result);
            Assert.Contains("Warning: SARIF version '2.0.0' is not 2.1.0", errWriter.ToString());
            Assert.Contains("Tool: OldTool 1.0.0", outWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main writes no warning for a SARIF 2.1.0 file.
    /// </summary>
    [Fact]
    public void Program_Main_SarifVersion210_WritesNoWarning()
    {
        // Arrange
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            // Act
            var result = Program.Main(["--sarif", sarifFile]);

            // Assert
            Assert.Equal(0, result);
            Assert.DoesNotContain("Warning:", errWriter.ToString());
            Assert.DoesNotContain("Warning:", outWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main with report file creates the report.
    /// </summary>
    [Fact]
    public void Program_Main_ReportFile_CreatesReport()
    {
        // Arrange
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");
        var reportFile = Path.Combine(Path.GetTempPath(), $"test-report-{Guid.NewGuid()}.md");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act
            var result = Program.Main(["--sarif", sarifFile, "--report", reportFile]);

            // Assert
            Assert.Equal(0, result);
            Assert.True(File.Exists(reportFile), "Report file was not created");
        }
        finally
        {
            Console.SetOut(originalOut);
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that a finding matching an --exclude glob pattern is absent from the generated
    ///     markdown report.
    /// </summary>
    [Fact]
    public void Program_Main_ExcludeFlag_FiltersMatchingFindingsFromReport()
    {
        // Arrange
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");
        var reportFile = Path.Combine(Path.GetTempPath(), $"test-report-{Guid.NewGuid()}.md");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act - sample.sarif's one finding is located at file:///path/to/file.cs
            var result = Program.Main(["--sarif", sarifFile, "--report", reportFile, "--exclude", "**/file.cs"]);

            // Assert
            Assert.Equal(0, result);
            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains("Found no issues", reportContent);
            Assert.DoesNotContain("TEST001", reportContent);
        }
        finally
        {
            Console.SetOut(originalOut);
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that when --exclude removes every finding, --enforce no longer signals a
    ///     non-zero exit code even though the un-filtered SARIF file contained findings.
    /// </summary>
    [Fact]
    public void Program_Main_ExcludeAndEnforce_ExcludedFindingsDoNotTriggerEnforcement()
    {
        // Arrange
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            // Act
            var result = Program.Main(["--sarif", sarifFile, "--enforce", "--exclude", "**/file.cs"]);

            // Assert
            Assert.Equal(0, result);
            Assert.Equal(string.Empty, errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that supplying --exclude prints a summary line reporting how many findings were
    ///     excluded.
    /// </summary>
    [Fact]
    public void Program_Main_ExcludeFlag_PrintsExcludedCountSummary()
    {
        // Arrange
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act
            var result = Program.Main(["--sarif", sarifFile, "--exclude", "**/file.cs"]);

            // Assert
            Assert.Equal(0, result);
            Assert.Contains("Excluded 1 finding(s) matching --exclude patterns.", outWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main prints an argument error as exactly 'Error: ' and the intended message.
    /// </summary>
    [Fact]
    public void Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName()
    {
        // Arrange: capture stderr
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with an invalid argument
            var result = Program.Main(["--invalid-argument"]);

            // Assert: exit code 1 and the message carries no "(Parameter 'args')" suffix
            Assert.Equal(1, result);
            Assert.Equal("Error: Unsupported argument '--invalid-argument'", errWriter.ToString().Trim());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main reports a file failure (a log file that cannot be opened) as one 'Error:' line with exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne()
    {
        // Arrange: a file that stands where the folder of the log file must be; capture stderr
        var blockingFile = Path.Combine(Path.GetTempPath(), $"program_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with a log file that cannot be created
            var result = Program.Main(["--log", Path.Combine(blockingFile, "tool.log")]);

            // Assert: Main's expected-error catch printed one 'Error:' line and returned 1
            var error = errWriter.ToString().Trim();
            Assert.Equal(1, result);
            Assert.StartsWith("Error: Failed to open log file", error);
            Assert.Single(error.Split('\n'));
        }
        finally
        {
            Console.SetError(originalError);
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that Main writes the report into a folder that does not exist yet, creating it.
    /// </summary>
    [Fact]
    public void Program_Main_ReportFileInMissingFolder_CreatesReport()
    {
        // Arrange: a report path below a folder that does not exist
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");
        var rootDir = Path.Combine(Path.GetTempPath(), $"program_test_{Guid.NewGuid()}");
        var reportFile = Path.Combine(rootDir, "reports", "report.md");
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act: generate the report into the missing folder
            var result = Program.Main(["--sarif", sarifFile, "--report", reportFile]);

            // Assert: success, and the report was written into the new folder
            Assert.Equal(0, result);
            Assert.True(File.Exists(reportFile), "Report file was not created");
        }
        finally
        {
            Console.SetOut(originalOut);
            if (Directory.Exists(rootDir))
            {
                Directory.Delete(rootDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that the classification used by Main's expected-error catch includes every argument, file, and
    ///     data failure type, and the SARIF parser exception.
    /// </summary>
    /// <remarks>
    ///     Only the classification is verified here. Main's catch, stderr format, and exit code are verified
    ///     end to end by the Program_Main_* tests, with an argument failure and a file failure.
    /// </remarks>
    [Fact]
    public void Program_IsExpectedError_ExpectedFailure_ReturnsTrue()
    {
        // Arrange: one failure of every expected kind, including IOException subclasses
        Exception[] failures =
        [
            new ArgumentException("message"),
            new InvalidOperationException("message"),
            new IOException("message"),
            new FileNotFoundException("message"),
            new DirectoryNotFoundException("message"),
            new UnauthorizedAccessException("message"),
            new FormatException("message"),
            new InvalidDataException("message"),
            new System.Text.Json.JsonException("message")
        ];

        // Act & Assert: each is classed as an expected error
        Assert.All(failures, failure => Assert.True(Program.IsExpectedError(failure), failure.GetType().Name));
    }

    /// <summary>
    ///     Test that a programming fault is not classed as an expected error.
    /// </summary>
    [Fact]
    public void Program_IsExpectedError_UnexpectedFailure_ReturnsFalse()
    {
        // Arrange: a failure that indicates a defect, not bad input
        var exception = new NullReferenceException("message");

        // Act: classify the failure
        var expected = Program.IsExpectedError(exception);

        // Assert: it is not classed as expected, so it stays on the unexpected-error path
        Assert.False(expected);
    }
}
