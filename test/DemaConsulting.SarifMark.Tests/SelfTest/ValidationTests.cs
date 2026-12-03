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
///     Unit tests for the Validation class.
/// </summary>
public class ValidationTests
{
    /// <summary>
    ///     Tests that passing a null context throws an ArgumentNullException.
    /// </summary>
    [Fact]
    public void Validation_Run_NullContext_ThrowsArgumentNullException()
    {
        // Arrange - null context is the condition under test
        Context? context = null;

        // Act & Assert - null context must immediately throw ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => Validation.Run(context!));
    }

    /// <summary>
    ///     Tests that running validation with a valid context writes a validation header to the log.
    /// </summary>
    [Fact]
    public void Validation_Run_ValidContext_PrintsValidationHeader()
    {
        // Arrange - silent context that writes all output to a temp log file
        var logFile = CreateTempFile(".log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act
                Validation.Run(context);
            }

            // Assert - log must contain the header table with system-information fields
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("SarifMark Version", logContent);
            Assert.Contains("Machine Name", logContent);
            Assert.Contains("OS Version", logContent);
            Assert.Contains("DotNet Runtime", logContent);
            Assert.Contains("Time Stamp", logContent);
        }
        finally
        {
            SafeDeleteFile(logFile);
        }
    }

    /// <summary>
    ///     Tests that running validation executes all three internal tests and reports them as passed.
    /// </summary>
    [Fact]
    public void Validation_Run_ValidContext_RunsAllTests()
    {
        // Arrange - silent context that writes all output to a temp log file
        var logFile = CreateTempFile(".log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act
                Validation.Run(context);
            }

            // Assert - log must contain each test name with a passing indicator
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("SarifMark_SarifReading", logContent);
            Assert.Contains("SarifMark_MarkdownReportGeneration", logContent);
            Assert.Contains("SarifMark_Enforcement", logContent);
            Assert.Contains("Passed", logContent);
        }
        finally
        {
            SafeDeleteFile(logFile);
        }
    }

    /// <summary>
    ///     Tests that the SARIF reading self-test passes within the validation suite.
    /// </summary>
    [Fact]
    public void Validation_Run_ValidContext_VerifiesSarifReadingOutput()
    {
        // Arrange - silent context that writes all output to a temp log file
        var logFile = CreateTempFile(".log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act
                Validation.Run(context);
            }

            // Assert - SARIF reading test must have passed (no failure for SarifReading test)
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("✓ SarifMark_SarifReading - Passed", logContent);
        }
        finally
        {
            SafeDeleteFile(logFile);
        }
    }

    /// <summary>
    ///     Tests that the report generation self-test passes within the validation suite.
    /// </summary>
    [Fact]
    public void Validation_Run_ValidContext_VerifiesReportGenerationOutput()
    {
        // Arrange - silent context that writes all output to a temp log file
        var logFile = CreateTempFile(".log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act
                Validation.Run(context);
            }

            // Assert - report generation test must have passed
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("✓ SarifMark_MarkdownReportGeneration - Passed", logContent);
        }
        finally
        {
            SafeDeleteFile(logFile);
        }
    }

    /// <summary>
    ///     Tests that the enforcement self-test passes within the validation suite.
    /// </summary>
    [Fact]
    public void Validation_Run_ValidContext_VerifiesEnforcementOutput()
    {
        // Arrange - silent context that writes all output to a temp log file
        var logFile = CreateTempFile(".log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act
                Validation.Run(context);
            }

            // Assert - enforcement test must have passed
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("✓ SarifMark_Enforcement - Passed", logContent);
        }
        finally
        {
            SafeDeleteFile(logFile);
        }
    }

    /// <summary>
    ///     Tests that running validation prints a summary with the correct totals.
    /// </summary>
    [Fact]
    public void Validation_Run_ValidContext_PrintsSummary()
    {
        // Arrange - silent context that writes all output to a temp log file
        var logFile = CreateTempFile(".log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act
                Validation.Run(context);
            }

            // Assert - log must contain the three-line summary with correct counts
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Total Tests: 3", logContent);
            Assert.Contains("Passed: 3", logContent);
            Assert.Contains("Failed: 0", logContent);
        }
        finally
        {
            SafeDeleteFile(logFile);
        }
    }

    /// <summary>
    ///     Tests that when a .trx results file path is supplied the file is created and contains TRX content.
    /// </summary>
    [Fact]
    public void Validation_Run_WithTrxResultsFile_WritesResultsFile()
    {
        // Arrange - supply both a log file and a .trx results file via command-line args
        var logFile = CreateTempFile(".log");
        var trxFile = CreateTempFile(".trx");
        try
        {
            using (var context = Context.Create(
                ["--silent", "--log", logFile, "--results", trxFile]))
            {
                // Act
                Validation.Run(context);
            }

            // Assert - the .trx file must exist and contain TRX XML markers
            Assert.True(File.Exists(trxFile), "TRX results file should have been created");
            var trxContent = File.ReadAllText(trxFile);
            Assert.Contains("TestRun", trxContent);
            Assert.Contains("SarifMark Self-Validation", trxContent);
        }
        finally
        {
            SafeDeleteFile(logFile);
            SafeDeleteFile(trxFile);
        }
    }

    /// <summary>
    ///     Tests that when a results file path with an unsupported extension is supplied, an error is reported.
    /// </summary>
    [Fact]
    public void Validation_Run_WithUnsupportedResultsFileExtension_WritesError()
    {
        // Arrange - supply a .json results path (not a supported format)
        var logFile = CreateTempFile(".log");
        var jsonFile = CreateTempFile(".json");
        try
        {
            int exitCode;
            using (var context = Context.Create(
                ["--silent", "--log", logFile, "--results", jsonFile]))
            {
                // Act
                Validation.Run(context);
                exitCode = context.ExitCode;
            }

            // Assert - error must be reported
            Assert.Equal(1, exitCode);
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Unsupported results file format", logContent);
        }
        finally
        {
            SafeDeleteFile(logFile);
            SafeDeleteFile(jsonFile);
        }
    }

    /// <summary>
    ///     Tests that when a .xml results file path is supplied the file is created and contains JUnit XML content.
    /// </summary>
    [Fact]
    public void Validation_Run_WithXmlResultsFile_WritesResultsFile()
    {
        // Arrange - supply both a log file and a .xml results file via command-line args
        var logFile = CreateTempFile(".log");
        var xmlFile = CreateTempFile(".xml");
        try
        {
            using (var context = Context.Create(
                ["--silent", "--log", logFile, "--results", xmlFile]))
            {
                // Act
                Validation.Run(context);
            }

            // Assert - the .xml file must exist and contain JUnit XML markers
            Assert.True(File.Exists(xmlFile), "JUnit XML results file should have been created");
            var xmlContent = File.ReadAllText(xmlFile);
            Assert.Contains("testsuites", xmlContent);
            Assert.Contains("SarifMark Self-Validation", xmlContent);
        }
        finally
        {
            SafeDeleteFile(logFile);
            SafeDeleteFile(xmlFile);
        }
    }

    /// <summary>
    ///     Creates a unique temporary file path with the specified extension.
    ///     The file itself is not created; only the path is returned.
    /// </summary>
    /// <param name="extension">File extension including the leading dot (e.g. ".log").</param>
    /// <returns>A unique absolute path suitable for a temporary file.</returns>
    private static string CreateTempFile(string extension) =>
        PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-{Guid.NewGuid()}{extension}");

    /// <summary>
    ///     Deletes a file if it exists, ignoring any errors.
    /// </summary>
    /// <param name="path">Path to the file to delete.</param>
    private static void SafeDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Ignore cleanup errors during test teardown
        }
    }

    /// <summary>
    ///     Tests that TemporaryDirectory creates a directory that exists after construction.
    /// </summary>
    [Fact]
    public void Validation_TemporaryDirectory_Create_DirectoryExists()
    {
        // Arrange & Act
        using var tempDir = new Validation.TemporaryDirectory();

        // Assert
        Assert.True(Directory.Exists(tempDir.DirectoryPath),
            "Temporary directory should exist after construction");
    }

    /// <summary>
    ///     Tests that TemporaryDirectory deletes the directory on disposal.
    /// </summary>
    [Fact]
    public void Validation_TemporaryDirectory_Dispose_DirectoryDeleted()
    {
        // Arrange
        string? dirPath;
        using (var tempDir = new Validation.TemporaryDirectory())
        {
            dirPath = tempDir.DirectoryPath;
            Assert.True(Directory.Exists(dirPath),
                "Temporary directory should exist before disposal");

            // Act - dispose is called at end of using block
        }

        // Assert
        Assert.False(Directory.Exists(dirPath),
            "Temporary directory should be deleted after disposal");
    }

    /// <summary>
    ///     Test that every row of the validation information table has the same width.
    /// </summary>
    [Fact]
    public void Validation_Run_InformationTable_AllRowsHaveSameWidth()
    {
        // Arrange: silent context that writes all output to a temp log file
        var logFile = CreateTempFile(".log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act: run validation, which writes the information table
                Validation.Run(context);
            }

            // Assert: the header, separator, and all five value rows have one width and aligned column bars
            var lines = File.ReadAllLines(logFile).ToList();
            var start = lines.FindIndex(line => line.StartsWith("| Information", StringComparison.Ordinal));
            Assert.True(start >= 0, "Information table not found");
            var rows = lines.Skip(start).Take(7).ToList();
            Assert.Equal(7, rows.Count);
            Assert.All(rows, row => Assert.StartsWith("|", row));
            Assert.All(rows, row => Assert.Equal(rows[0].Length, row.Length));
            var headerBars = BarPositions(rows[0]);
            Assert.Equal(3, headerBars.Length);
            Assert.All(rows, row => Assert.Equal(headerBars, BarPositions(row)));
            Assert.Contains(rows, row => row.StartsWith("| Time Stamp", StringComparison.Ordinal));
        }
        finally
        {
            SafeDeleteFile(logFile);
        }

        // Positions of the column bars of one table line
        static int[] BarPositions(string line) =>
            [.. line.Select((ch, index) => (ch, index)).Where(item => item.ch == '|').Select(item => item.index)];
    }

    /// <summary>
    ///     Test that Run writes the results file into a folder that does not exist yet.
    /// </summary>
    [Fact]
    public void Validation_Run_WithResultsFileInMissingFolder_WritesFile()
    {
        // Arrange: a TRX path below a folder that does not exist
        var rootDir = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}");
        var trxFile = Path.Combine(rootDir, "results", "validation.trx");
        try
        {
            using var context = Context.Create(["--silent", "--results", trxFile]);

            // Act: run validation with the results file in the missing folder
            Validation.Run(context);

            // Assert: the folder and the TRX file were created, and no error was reported
            Assert.Contains("<TestRun", File.ReadAllText(trxFile));
            Assert.Equal(0, context.ExitCode);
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
    ///     Test that Run reports an error and sets exit code 1 when the results folder cannot be created.
    /// </summary>
    [Fact]
    public void Validation_Run_WithResultsFolderBlockedByFile_ReportsError()
    {
        // Arrange: a file that stands where the folder of the results file must be, and a log to capture errors
        var blockingFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.txt");
        var logFile = CreateTempFile(".log");
        File.WriteAllText(blockingFile, "not a folder");
        try
        {
            var trxFile = Path.Combine(blockingFile, "validation.trx");
            using (var context = Context.Create(["--silent", "--log", logFile, "--results", trxFile]))
            {
                // Act: run validation with the results file below the blocking file
                Validation.Run(context);

                // Assert: the error sets exit code 1
                Assert.Equal(1, context.ExitCode);
            }

            // Assert: the error is reported in the usual form
            Assert.Contains("Error: Failed to write results file:", File.ReadAllText(logFile));
        }
        finally
        {
            File.Delete(blockingFile);
            SafeDeleteFile(logFile);
        }
    }
}
