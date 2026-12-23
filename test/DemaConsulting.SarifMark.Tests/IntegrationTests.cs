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

using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Testing;

namespace DemaConsulting.SarifMark.Tests;

/// <summary>
///     Integration tests that run the SarifMark application through dotnet.
/// </summary>
public class IntegrationTests
{
    private readonly string _dllPath;
    private readonly string _testDataPath;

    /// <summary>
    ///     Initialize test by locating the SarifMark DLL and test data.
    /// </summary>
    public IntegrationTests()
    {
        // The DLL should be in the same directory as the test assembly
        // because the test project references the main project
        var baseDir = AppContext.BaseDirectory;
        _dllPath = PathHelpers.SafePathCombine(baseDir, "DemaConsulting.SarifMark.dll");
        _testDataPath = PathHelpers.SafePathCombine(baseDir, "TestData");

        Assert.True(File.Exists(_dllPath), $"Could not find SarifMark DLL at {_dllPath}");
    }

    /// <summary>
    ///     Test that version flag outputs version information.
    /// </summary>
    [Fact]
    public void SarifMark_VersionFlag_OutputsVersion()
    {
        // Arrange - No special setup needed

        // Act
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--version");

        // Assert
        Assert.Equal(0, exitCode);
        Assert.False(string.IsNullOrWhiteSpace(output));
        Assert.DoesNotContain("Error", output);
        Assert.DoesNotContain("Copyright", output);
        Assert.Matches(@"\d+\.\d+\.\d+", output);
    }

    /// <summary>
    ///     Test that help flag outputs usage information.
    /// </summary>
    [Fact]
    public void SarifMark_HelpFlag_OutputsUsageInformation()
    {
        // Arrange - No special setup needed

        // Act
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--help");

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Contains("Usage: sarifmark", output);
        Assert.Contains("Options:", output);
        Assert.Contains("--version", output);
        Assert.Contains("--help", output);
        Assert.Contains("--sarif", output);
        Assert.Matches(@"--report(?!-)", output);
    }

    /// <summary>
    ///     Test that validate flag runs self-validation.
    /// </summary>
    [Fact]
    public void SarifMark_ValidateFlag_RunsSelfValidation()
    {
        // Arrange - No special setup needed

        // Act
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--validate");

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Contains("SarifMark version", output);
        Assert.Contains("Total Tests:", output);
        Assert.Contains("Failed: 0", output);
    }

    /// <summary>
    ///     Test that missing sarif parameter shows error.
    /// </summary>
    [Fact]
    public void SarifMark_MissingSarifParameter_ShowsError()
    {
        // Arrange - No special setup needed

        // Act
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("--sarif parameter is required", output);
    }

    /// <summary>
    ///     Test that processing a valid SARIF file succeeds.
    /// </summary>
    [Fact]
    public void SarifMark_ValidSarifFile_ProcessesSuccessfully()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--sarif", sarifFile);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Contains("SarifMark version", output);
        Assert.Contains("SARIF File:", output);
        Assert.Contains("Reading SARIF file...", output);
        Assert.Contains("Tool: TestTool", output);
        Assert.Contains("Results: 1", output);
    }

    /// <summary>
    ///     Test that processing a non-existent SARIF file shows error.
    /// </summary>
    [Fact]
    public void SarifMark_NonExistentSarifFile_ShowsError()
    {
        // Arrange - No special setup needed

        // Act
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--sarif", "nonexistent.sarif");

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("Error:", output);
    }

    /// <summary>
    ///     Test that generating a report file succeeds.
    /// </summary>
    [Fact]
    public void SarifMark_GenerateReport_CreatesReportFile()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-report-{Guid.NewGuid()}.md");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out var output,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--report", reportFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.Contains("Writing report to", output);
            Assert.Contains("Report generated successfully", output);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains("# TestTool Analysis", reportContent);
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that enforce flag with issues returns error exit code.
    /// </summary>
    [Fact]
    public void SarifMark_EnforceFlagWithIssues_ReturnsError()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--sarif", sarifFile,
            "--enforce");

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("Issues found in SARIF file", output);
    }

    /// <summary>
    ///     Test that silent flag suppresses console output.
    /// </summary>
    [Fact]
    public void SarifMark_SilentFlag_SuppressesOutput()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--silent",
            "--sarif", sarifFile);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.DoesNotContain("SarifMark version", output);
        Assert.DoesNotContain("Copyright", output);
    }

    /// <summary>
    ///     Test that log file parameter writes output to file.
    /// </summary>
    [Fact]
    public void SarifMark_LogFile_WritesOutputToFile()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var logFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-log-{Guid.NewGuid()}.log");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--log", logFile,
                "--sarif", sarifFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(logFile), "Log file was not created");

            var logContent = File.ReadAllText(logFile);
            Assert.Contains("SarifMark version", logContent);
            Assert.Contains("SARIF File:", logContent);
            Assert.Contains("Tool: TestTool", logContent);
        }
        finally
        {
            // Clean up the temporary log file
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that unknown arguments are rejected with error.
    /// </summary>
    [Fact]
    public void SarifMark_UnknownArgument_ShowsError()
    {
        // Arrange - No special setup needed

        // Act
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--unknown-flag");

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("Error:", output);
        Assert.Contains("unknown-flag", output);
    }

    /// <summary>
    ///     Test that depth parameter is configurable.
    /// </summary>
    [Fact]
    public void SarifMark_ReportDepth_IsConfigurable()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-report-depth-{Guid.NewGuid()}.md");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--report", reportFile,
                "--depth", "3");

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains("### TestTool Analysis", reportContent);
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that legacy report-depth parameter is still accepted.
    /// </summary>
    [Fact]
    public void SarifMark_LegacyReportDepth_IsAccepted()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-legacy-report-depth-{Guid.NewGuid()}.md");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--report", reportFile,
                "--report-depth", "3");

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains("### TestTool Analysis", reportContent);
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that a custom heading appears in the generated report.
    /// </summary>
    [Fact]
    public void SarifMark_CustomHeading_AppearsInReport()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-custom-heading-{Guid.NewGuid()}.md");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--report", reportFile,
                "--heading", "Custom Analysis");

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains("# Custom Analysis", reportContent);
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that validate mode writes a results file when the results parameter is provided.
    /// </summary>
    [Fact]
    public void SarifMark_ValidateResultsParameter_WritesResultsFile()
    {
        // Arrange
        var resultsFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-validate-results-{Guid.NewGuid()}.trx");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--validate",
                "--results", resultsFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(resultsFile), "Results file was not created");
            Assert.Contains("<TestRun", File.ReadAllText(resultsFile));
        }
        finally
        {
            // Clean up the temporary results file
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that a multi-run SARIF file creates a report with sections for each run.
    /// </summary>
    [Fact]
    public void SarifMark_MultiRunSarifFile_CreatesReport()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "multi-run.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-multi-run-report-{Guid.NewGuid()}.md");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--report", reportFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains("Tool1", reportContent);
            Assert.Contains("Tool2", reportContent);
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that embedded message links are rewritten in the report written by the compiled binary:
    ///     an integer target is resolved to its related location, so no numeric Markdown link remains.
    /// </summary>
    [Fact]
    public void SarifMark_EmbeddedLinks_ResolvedToRelatedLocationInReport()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "embedded-links.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-embedded-links-report-{Guid.NewGuid()}.md");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--report", reportFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains(
                "\\[cs/linq/missed-where\\] This foreach loop implicitly filters its target sequence " +
                "(test/Project.Tests/Utilities/UtilitiesSubsystemTests.cs(142)) - " +
                "consider filtering the sequence explicitly using '.Where(...)'.",
                reportContent);
            Assert.DoesNotContain("](1)", reportContent);
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that text from the SARIF file containing Markdown characters is written to the report by
    ///     the compiled binary so that it renders literally, with related locations resolved and a
    ///     multi-line message kept on one line.
    /// </summary>
    [Fact]
    public void SarifMark_MarkdownCharacters_RenderLiterallyInReport()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "markdown-characters.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-markdown-characters-report-{Guid.NewGuid()}.md");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--report", reportFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains(
                @"to IReadOnlyList\<Double\> (src/Rendering/ClassRenderer.Members.cs(20)) - the conversion can be done implicitly.",
                reportContent);
            Assert.Contains(@"src/pkg/\_\_init\_\_.py(3): warning \[py/unused-import\]", reportContent);
            Assert.Contains(@"\[custom/\<rule\>\*\_name\_\|\#1\] Use \*emphasis\* and \_\_bold\_\_ sparingly.", reportContent);
            Assert.Contains(@"\[py/multi-line\] First line. Second line. Third line.  ", reportContent);
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that a SARIF file declaring a version other than 2.1.0 produces a warning, a report, and
    ///     a zero exit code when run through the compiled binary.
    /// </summary>
    [Fact]
    public void SarifMark_NonStandardSarifVersion_WarnsAndGeneratesReport()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "old-version.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-old-version-report-{Guid.NewGuid()}.md");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out var output,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--report", reportFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.Contains("Warning: SARIF version '2.0.0' is not 2.1.0; the report may be incomplete.", output);
            Assert.True(File.Exists(reportFile), "Report file was not created");
            Assert.Contains("Found 1 issue", File.ReadAllText(reportFile));
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that a SARIF file with no issues generates a valid report.
    /// </summary>
    [Fact]
    public void SarifMark_ValidSarif_NoIssues_GeneratesReport()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "no-issues.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-no-issues-report-{Guid.NewGuid()}.md");

        try
        {
            // Act
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--report", reportFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains("**Tool:**", reportContent);
            Assert.Contains("Found no issues", reportContent);
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that the --exclude flag filters matching findings from the generated report while
    ///     retaining non-matching findings, end-to-end through the compiled binary.
    /// </summary>
    [Fact]
    public void SarifMark_ExcludeFlag_FiltersMatchingFindings()
    {
        // Arrange
        var sarifFile = PathHelpers.SafePathCombine(_testDataPath, "multi-result.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        var reportFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-exclude-report-{Guid.NewGuid()}.md");

        try
        {
            // Act - multi-result.sarif's two findings are located at file:///path/to/first.cs
            // and file:///path/to/second.cs; exclude only the first.
            var exitCode = Runner.Run(
                out _,
                "dotnet",
                _dllPath,
                "--sarif", sarifFile,
                "--exclude", "**/first.cs",
                "--report", reportFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.DoesNotContain("first.cs", reportContent);
            Assert.Contains("second.cs", reportContent);
            Assert.Contains("Found 1 issue", reportContent);
        }
        finally
        {
            // Clean up the temporary report file
            if (File.Exists(reportFile))
            {
                File.Delete(reportFile);
            }
        }
    }

    /// <summary>
    ///     Test that the help verb lists the help topics.
    /// </summary>
    [Fact]
    public void SarifMark_HelpTopics_HelpVerb_ListsTopics()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with the help verb
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "help");

        // Assert: the rows of the topic table are exactly the expected topics, without the banner
        Assert.Equal(0, exitCode);
        Assert.Contains($"{HelpCommand.ToolName} help <topic>", output);
        Assert.Equal(
            [
                "getting-started", "command-line", "sarif-input", "reports", "quality-gates",
                "self-validation", "troubleshooting"
            ],
            HelpCommandTests.ParseTopicRows(output).Select(row => row.Topic));

        Assert.DoesNotContain("Copyright", output);
    }

    /// <summary>
    ///     Test that an unknown help topic returns the usage-error exit code.
    /// </summary>
    [Fact]
    public void SarifMark_HelpTopics_UnknownTopic_ReturnsUsageError()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: ask for a topic that does not exist
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "help",
            "no-such-topic");

        // Assert: exit code 2 and a message that names the topic
        Assert.Equal(2, exitCode);
        Assert.Contains("no-such-topic", output);
    }

    /// <summary>
    ///     Test that every command example in the help cards gives the result that its card states.
    /// </summary>
    [Fact]
    public void SarifMark_HelpExamples_AllCommandExamples_GiveStatedResults()
    {
        // Arrange: the catalog the tool ships, and the SARIF files that the examples read
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var exampleFiles = Directory.GetFiles(PathHelpers.SafePathCombine(_testDataPath, "HelpExamples"));

        // Act: run every command example against the built tool in the runner's scratch folder; the runner
        // compares the exit codes and the 'expect' fragments. The SARIF files are copied in before every
        // command, so that a command that overwrites a file cannot affect the next one.
        var report = HelpExampleRunner.Run(catalog, invocation =>
        {
            foreach (var file in exampleFiles)
            {
                File.Copy(file, PathHelpers.SafePathCombine(invocation.WorkingDirectory, Path.GetFileName(file)), true);
            }

            var exitCode = Runner.RunInDirectory(
                out var output,
                invocation.WorkingDirectory,
                "dotnet",
                [_dllPath, .. invocation.Arguments]);
            return new HelpExampleOutcome(exitCode, output);
        });

        // Assert: the cards hold command examples, and every one gave the result its card states
        Assert.True(report.CommandsRun > 0, "The help cards contain no command examples.");
        report.AssertSucceeded();
    }

    /// <summary>
    ///     Test that --log, --results, and --report write into folders that do not exist yet, creating them.
    /// </summary>
    [Fact]
    public void SarifMark_OutputFiles_MissingFolder_CreatesFolders()
    {
        // Arrange: log, results, and report paths below folders that do not exist
        var rootDir = Path.Combine(Path.GetTempPath(), $"integration_test_{Guid.NewGuid()}");
        var logFile = Path.Combine(rootDir, "logs", "tool.log");
        var resultsFile = Path.Combine(rootDir, "results", "validation.trx");
        var reportFile = Path.Combine(rootDir, "reports", "report.md");
        var sarifFile = Path.Combine(AppContext.BaseDirectory, "TestData", "sample.sarif");

        try
        {
            // Act: run validation with the log and results files in missing folders, then a report
            var validateExitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--validate",
                "--log",
                logFile,
                "--results",
                resultsFile);
            var reportExitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--sarif",
                sarifFile,
                "--report",
                reportFile);

            // Assert: success, and every file was written into its new folder
            Assert.Equal(0, validateExitCode);
            Assert.Equal(0, reportExitCode);
            Assert.Contains("Total Tests:", File.ReadAllText(logFile));
            Assert.Contains("<TestRun", File.ReadAllText(resultsFile));
            Assert.True(File.Exists(reportFile), "Report file was not created");
        }
        finally
        {
            if (Directory.Exists(rootDir))
            {
                Directory.Delete(rootDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that a log folder that cannot be created is reported as an error with exit code 1.
    /// </summary>
    [Fact]
    public void SarifMark_LogFlag_FolderCannotBeCreated_ReportsError()
    {
        // Arrange: a file that stands where the folder of the log file must be
        var blockingFile = Path.Combine(Path.GetTempPath(), $"integration_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");

        try
        {
            // Act: run the tool with a log file inside the blocking file
            var exitCode = Runner.Run(
                out var output,
                "dotnet",
                _dllPath,
                "--log",
                Path.Combine(blockingFile, "tool.log"));

            // Assert: a single error line and exit code 1, not a crash
            Assert.Equal(1, exitCode);
            Assert.StartsWith("Error: Failed to open log file", output.Trim());
            Assert.DoesNotContain("Unexpected error", output);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that a results folder that cannot be created is reported as an error with exit code 1.
    /// </summary>
    [Fact]
    public void SarifMark_ResultsFlag_FolderCannotBeCreated_ReportsError()
    {
        // Arrange: a file that stands where the folder of the results file must be
        var blockingFile = Path.Combine(Path.GetTempPath(), $"integration_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");

        try
        {
            // Act: run validation with the results file inside the blocking file
            var exitCode = Runner.Run(
                out var output,
                "dotnet",
                _dllPath,
                "--validate",
                "--results",
                Path.Combine(blockingFile, "validation.trx"));

            // Assert: the tests ran, the write failure is an error line, and the exit code is 1, not a crash
            Assert.Equal(1, exitCode);
            Assert.Contains("Total Tests:", output);
            Assert.Contains("Error: Failed to write results file:", output);
            Assert.DoesNotContain("Unexpected error", output);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that an option of the tool given as the --log value is a missing-value error, not a file name.
    /// </summary>
    [Fact]
    public void SarifMark_LogFlag_FollowedByOption_ReportsMissingValue()
    {
        // Arrange: an empty working folder, so a stray file named '--silent' would be visible
        var workDir = Path.Combine(Path.GetTempPath(), $"integration_test_{Guid.NewGuid()}");
        Directory.CreateDirectory(workDir);

        try
        {
            // Act: run the tool with another option where the log file name belongs
            var exitCode = Runner.RunInDirectory(
                out var output,
                workDir,
                "dotnet",
                _dllPath,
                "--log",
                "--silent");

            // Assert: exit code 1, the plain missing-value message, and no file created
            Assert.Equal(1, exitCode);
            Assert.Equal("Error: --log requires a filename argument", output.Trim());
            Assert.Empty(Directory.GetFileSystemEntries(workDir));
        }
        finally
        {
            Directory.Delete(workDir, true);
        }
    }
}
