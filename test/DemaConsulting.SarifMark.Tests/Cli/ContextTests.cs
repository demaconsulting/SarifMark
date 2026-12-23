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
///     Unit tests for the Context class.
/// </summary>
[Collection(ConsoleCollection.Name)]
public class ContextTests
{
    /// <summary>
    ///     Test creating a context with no arguments.
    /// </summary>
    [Fact]
    public void Context_Create_NoArguments_ReturnsDefaultContext()
    {
        // Act
        using var context = Context.Create([]);

        // Assert
        Assert.False(context.Version);
        Assert.False(context.Help);
        Assert.Equal(1, context.Depth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that creating a context with the version flag sets the Version property to true.
    /// </summary>
    [Fact]
    public void Context_Create_VersionFlag_SetsVersionTrue()
    {
        // Act
        using var context = Context.Create(["--version"]);

        // Assert
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that creating a context with -v sets the Version property to true.
    /// </summary>
    [Fact]
    public void Context_Create_ShortVersionFlag_SetsVersionTrue()
    {
        // Act
        using var context = Context.Create(["-v"]);

        // Assert
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the help flag.
    /// </summary>
    [Fact]
    public void Context_Create_HelpFlag_SetsHelpTrue()
    {
        // Act
        using var context = Context.Create(["--help"]);

        // Assert
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that creating a context with -? sets the Help property to true.
    /// </summary>
    [Fact]
    public void Context_Create_QuestionMarkHelpFlag_SetsHelpTrue()
    {
        // Act
        using var context = Context.Create(["-?"]);

        // Assert
        Assert.True(context.Help);
    }

    /// <summary>
    ///     Test that creating a context with -h sets the Help property to true.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_SetsHelpTrue()
    {
        // Act
        using var context = Context.Create(["-h"]);

        // Assert
        Assert.True(context.Help);
    }

    /// <summary>
    ///     Test creating a context with an unknown argument throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_UnknownArgument_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));

        // Assert
        Assert.Contains("Unsupported argument", exception.Message);
    }

    /// <summary>
    ///     Test WriteLine writes to console output.
    /// </summary>
    [Fact]
    public void Context_WriteLine_WritesToConsole()
    {
        // Arrange
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            using var context = Context.Create([]);

            // Act
            context.WriteLine("Test message");

            // Assert
            Assert.Contains("Test message", outWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test WriteError writes to console error stream and sets exit code.
    /// </summary>
    [Fact]
    public void Context_WriteError_WritesToErrorAndSetsExitCode()
    {
        // Arrange
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            using var context = Context.Create([]);

            // Act
            context.WriteError("Error message");

            // Assert
            Assert.Equal(1, context.ExitCode);
            Assert.Contains("Error message", errWriter.ToString());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test creating a context with --heading argument.
    /// </summary>
    [Fact]
    public void Context_Create_HeadingArgument_SetsHeading()
    {
        // Act
        using var context = Context.Create(["--heading", "My Custom Heading"]);

        // Assert
        Assert.Equal("My Custom Heading", context.Heading);
    }

    /// <summary>
    ///     Test creating a context with --heading but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_HeadingWithoutValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--heading"]));

        // Assert
        Assert.Contains("--heading requires", exception.Message);
    }

    /// <summary>
    ///     Test that WriteLine in silent mode does not write to console.
    /// </summary>
    [Fact]
    public void Context_WriteLine_SilentMode_DoesNotWriteToConsole()
    {
        // Arrange
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            using var context = Context.Create(["--silent"]);

            // Act
            context.WriteLine("Test message");

            // Assert
            Assert.Empty(outWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that WriteError in silent mode does not write to console but sets exit code.
    /// </summary>
    [Fact]
    public void Context_WriteError_SilentMode_DoesNotWriteToConsoleButSetsExitCode()
    {
        // Arrange
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            using var context = Context.Create(["--silent"]);

            // Act
            context.WriteError("Error message");

            // Assert
            Assert.Equal(1, context.ExitCode);
            Assert.Empty(errWriter.ToString());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that creating a context with a log file opens the file successfully.
    /// </summary>
    [Fact]
    public void Context_Create_LogFile_OpensFileSuccessfully()
    {
        // Arrange
        var logFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-log-{Guid.NewGuid()}.log");
        bool logFileExists = false;
        string? logContent = null;

        try
        {
            // Act - dispose the context so the log file is flushed and closed before reading
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");
            }

            // Assert - context is disposed; file handle is closed and safe to read
            logFileExists = File.Exists(logFile);
            if (logFileExists)
            {
                logContent = File.ReadAllText(logFile);
            }
        }
        finally
        {
            // Cleanup - delete the log file regardless of assertion outcomes
            try
            {
                if (File.Exists(logFile))
                {
                    File.Delete(logFile);
                }
            }
            catch
            {
                // Ignore cleanup failures
            }
        }

        // Assert - Verify the log file was created and contains the message
        Assert.True(logFileExists, "Log file should have been created");
        Assert.NotNull(logContent);
        Assert.Contains("Test message", logContent);
    }

    /// <summary>
    ///     Test that creating a context with an invalid log file path throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_InvalidLogFilePath_ThrowsInvalidOperationException()
    {
        // Arrange - Use a directory path, which cannot be opened as a file (a missing folder is now created)
        var invalidPath = Path.GetTempPath();

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => Context.Create(["--log", invalidPath]));

        // Assert
        Assert.Contains("Failed to open log file", exception.Message);
    }

    /// <summary>
    ///     Test that Dispose properly cleans up resources.
    /// </summary>
    [Fact]
    public void Context_Dispose_ProperlyClosesLogFile()
    {
        // Arrange
        var logFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-log-{Guid.NewGuid()}.log");

        try
        {
            using var context = Context.Create(["--log", logFile]);
            context.WriteLine("Before dispose");

            // Act
            context.Dispose();

            // Assert - Should be able to read the log file after disposal
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Before dispose", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that ExitCode starts at 0 and changes to 1 after an error.
    /// </summary>
    [Fact]
    public void Context_ExitCode_StartsAtZero_ChangesToOneAfterError()
    {
        // Arrange
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            using var context = Context.Create([]);

            // Assert - initial exit code is zero
            Assert.Equal(0, context.ExitCode);

            // Act - Write an error
            context.WriteError("Error message");

            // Assert - Exit code should be 1
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that creating a context with multiple flags sets all properties correctly.
    /// </summary>
    [Fact]
    public void Context_Create_MultipleFlags_SetsAllPropertiesCorrectly()
    {
        // Arrange
        // (no setup required)

        // Act
        using var context = Context.Create(["--silent", "--enforce", "--sarif", "test.sarif"]);

        // Assert
        Assert.True(context.Silent);
        Assert.True(context.Enforce);
        Assert.Equal("test.sarif", context.SarifFile);
        Assert.False(context.Version);
        Assert.False(context.Help);
    }

    /// <summary>
    ///     Test that creating a context with --sarif parameter sets SarifFile property.
    /// </summary>
    [Fact]
    public void Context_Create_SarifParameter_SetsSarifFile()
    {
        // Act
        using var context = Context.Create(["--sarif", "input.sarif"]);

        // Assert
        Assert.Equal("input.sarif", context.SarifFile);
    }

    /// <summary>
    ///     Test that creating a context with --report parameter sets ReportFile property.
    /// </summary>
    [Fact]
    public void Context_Create_ReportParameter_SetsReportFile()
    {
        // Act
        using var context = Context.Create(["--report", "output.md"]);

        // Assert
        Assert.Equal("output.md", context.ReportFile);
    }

    /// <summary>
    ///     Test that creating a context with --depth parameter sets Depth property.
    /// </summary>
    [Fact]
    public void Context_Create_DepthParameter_SetsDepth()
    {
        // Act
        using var context = Context.Create(["--depth", "3"]);

        // Assert
        Assert.Equal(3, context.Depth);
    }

    /// <summary>
    ///     Test that creating a context with --depth but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthWithoutValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth"]));

        // Assert
        Assert.Contains("--depth requires", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with --depth and invalid value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthInvalidValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "invalid"]));

        // Assert
        Assert.Contains("--depth requires an integer between 1 and 6", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with --depth and zero value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthZero_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "0"]));

        // Assert
        Assert.Contains("--depth requires an integer between 1 and 6", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with legacy --report-depth parameter sets Depth property.
    /// </summary>
    [Fact]
    public void Context_Create_ReportDepthParameter_SetsReportDepth()
    {
        // Act
        using var context = Context.Create(["--report-depth", "3"]);

        // Assert
        Assert.Equal(3, context.Depth);
    }

    /// <summary>
    ///     Test that creating a context with legacy --report-depth but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ReportDepthWithoutValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--report-depth"]));

        // Assert
        Assert.Contains("--report-depth requires", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with legacy --report-depth and invalid value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ReportDepthInvalidValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--report-depth", "invalid"]));

        // Assert
        Assert.Contains("--report-depth requires an integer between 1 and 6", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with legacy --report-depth and zero value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ReportDepthZero_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--report-depth", "0"]));

        // Assert
        Assert.Contains("--report-depth requires an integer between 1 and 6", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with --validate flag sets Validate property.
    /// </summary>
    [Fact]
    public void Context_Create_ValidateFlag_SetsValidateTrue()
    {
        // Act
        using var context = Context.Create(["--validate"]);

        // Assert
        Assert.True(context.Validate);
    }

    /// <summary>
    ///     Test that creating a context with --enforce flag sets Enforce property.
    /// </summary>
    [Fact]
    public void Context_Create_EnforceFlag_SetsEnforceTrue()
    {
        // Act
        using var context = Context.Create(["--enforce"]);

        // Assert
        Assert.True(context.Enforce);
    }

    /// <summary>
    ///     Test that creating a context with --silent flag sets Silent property.
    /// </summary>
    [Fact]
    public void Context_Create_SilentFlag_SetsSilentTrue()
    {
        // Act
        using var context = Context.Create(["--silent"]);

        // Assert
        Assert.True(context.Silent);
    }

    /// <summary>
    ///     Test that creating a context with --results parameter sets ResultsFile property.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsParameter_SetsResultsFile()
    {
        // Act
        using var context = Context.Create(["--results", "results.trx"]);

        // Assert
        Assert.Equal("results.trx", context.ResultsFile);
    }

    /// <summary>
    ///     Test that creating a context with the legacy --result parameter sets ResultsFile property.
    /// </summary>
    [Fact]
    public void Context_Create_ResultLegacyAlias_SetsResultsFile()
    {
        // Act
        using var context = Context.Create(["--result", "results.trx"]);

        // Assert
        Assert.Equal("results.trx", context.ResultsFile);
    }

    /// <summary>
    ///     Test that WriteLine writes to the log file when it is open.
    /// </summary>
    [Fact]
    public void Context_WriteLine_WithLogFile_WritesToLog()
    {
        // Arrange
        var logFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-log-{Guid.NewGuid()}.log");
        try
        {
            using (var context = Context.Create(["--log", logFile]))
            {
                // Act
                context.WriteLine("LogLine message");
            }

            // Assert - message must appear in the log file
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("LogLine message", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that WriteLine writes to the log file in silent mode.
    /// </summary>
    [Fact]
    public void Context_WriteLine_SilentModeWithLogFile_WritesToLog()
    {
        // Arrange
        var logFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-log-{Guid.NewGuid()}.log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act
                context.WriteLine("Silent log message");
            }

            // Assert - message must appear in the log even in silent mode
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Silent log message", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that WriteError writes to the log file when it is open.
    /// </summary>
    [Fact]
    public void Context_WriteError_WithLogFile_WritesToLog()
    {
        // Arrange
        var logFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-log-{Guid.NewGuid()}.log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act
                context.WriteError("Error log message");
            }

            // Assert - error message must appear in the log file
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Error log message", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that WriteWarning writes to the console error stream, not standard output, and leaves
    ///     the exit code at zero.
    /// </summary>
    [Fact]
    public void Context_WriteWarning_WritesToErrorWithoutSettingExitCode()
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

            using var context = Context.Create([]);

            // Act
            context.WriteWarning("Warning message");

            // Assert
            Assert.Equal(0, context.ExitCode);
            Assert.Contains("Warning message", errWriter.ToString());
            Assert.DoesNotContain("Warning message", outWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that WriteWarning in silent mode does not write to the console.
    /// </summary>
    [Fact]
    public void Context_WriteWarning_SilentMode_DoesNotWriteToConsole()
    {
        // Arrange
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            using var context = Context.Create(["--silent"]);

            // Act
            context.WriteWarning("Warning message");

            // Assert
            Assert.Empty(errWriter.ToString());
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that WriteWarning writes to the log file when it is open, even in silent mode.
    /// </summary>
    [Fact]
    public void Context_WriteWarning_WithLogFile_WritesToLog()
    {
        // Arrange
        var logFile = PathHelpers.SafePathCombine(Path.GetTempPath(), $"test-log-{Guid.NewGuid()}.log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act
                context.WriteWarning("Warning log message");
            }

            // Assert - warning message must appear in the log file
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Warning log message", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that creating a context with --sarif but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_SarifWithoutValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--sarif"]));

        // Assert
        Assert.Contains("--sarif requires", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with --report but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ReportWithoutValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--report"]));

        // Assert
        Assert.Contains("--report requires", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with --results but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsWithoutValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--results"]));

        // Assert
        Assert.Contains("--results requires", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with --log but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_LogWithoutValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log"]));

        // Assert
        Assert.Contains("--log requires", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with --depth and negative value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthNegative_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "-1"]));

        // Assert
        Assert.Contains("--depth requires an integer between 1 and 6", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with --depth and a value above the maximum throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthAboveMax_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "7"]));

        // Assert
        Assert.Contains("--depth requires an integer between 1 and 6", exception.Message);
    }

    /// <summary>
    ///     Test that creating a context with --depth 1 (lower boundary) is accepted.
    /// </summary>
    [Fact]
    public void Context_Create_DepthAtMinimum_SetsDepth()
    {
        // Arrange
        // (no setup required)

        // Act
        using var context = Context.Create(["--depth", "1"]);

        // Assert
        Assert.Equal(1, context.Depth);
    }

    /// <summary>
    ///     Test that creating a context with --depth 6 (upper boundary) is accepted.
    /// </summary>
    [Fact]
    public void Context_Create_DepthAtMaximum_SetsDepth()
    {
        // Arrange
        // (no setup required)

        // Act
        using var context = Context.Create(["--depth", "6"]);

        // Assert
        Assert.Equal(6, context.Depth);
    }

    /// <summary>
    ///     Test that creating a context with no --exclude parameter returns an empty ExcludeGlobs collection.
    /// </summary>
    [Fact]
    public void Context_Create_NoExcludeParameter_ReturnsEmptyExcludeGlobs()
    {
        // Arrange
        // (no setup required)

        // Act
        using var context = Context.Create([]);

        // Assert
        Assert.Empty(context.ExcludeGlobs);
    }

    /// <summary>
    ///     Test that creating a context with a single --exclude parameter adds the glob to ExcludeGlobs.
    /// </summary>
    [Fact]
    public void Context_Create_ExcludeParameter_AddsGlobToExcludeGlobs()
    {
        // Arrange
        // (no setup required)

        // Act
        using var context = Context.Create(["--exclude", "**/bin/**"]);

        // Assert
        Assert.Single(context.ExcludeGlobs);
        Assert.Equal("**/bin/**", context.ExcludeGlobs[0]);
    }

    /// <summary>
    ///     Test that repeating the --exclude flag accumulates every glob pattern in order.
    /// </summary>
    [Fact]
    public void Context_Create_ExcludeParameter_RepeatedFlag_AccumulatesAllGlobs()
    {
        // Arrange
        // (no setup required)

        // Act
        using var context = Context.Create(["--exclude", "**/bin/**", "--exclude", "**/obj/**"]);

        // Assert
        Assert.Equal(["**/bin/**", "**/obj/**"], context.ExcludeGlobs);
    }

    /// <summary>
    ///     Test that creating a context with --exclude but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ExcludeWithoutValue_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--exclude"]));

        // Assert
        Assert.Contains("--exclude requires", exception.Message);
    }

    /// <summary>
    ///     Test that --exclude immediately followed by another recognized option throws an exception
    ///     rather than silently consuming the following option token as the glob pattern.
    /// </summary>
    [Fact]
    public void Context_Create_ExcludeFollowedByOption_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--exclude", "--enforce"]));

        // Assert
        Assert.Contains("--exclude requires", exception.Message);
    }

    /// <summary>
    ///     Test that --sarif immediately followed by another recognized option throws an exception
    ///     rather than silently consuming the following option token as the filename, confirming the
    ///     fix applies to every value-bearing option that shares GetRequiredStringArgument, not just --exclude.
    /// </summary>
    [Fact]
    public void Context_Create_SarifFollowedByOption_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--sarif", "--enforce"]));

        // Assert
        Assert.Contains("--sarif requires", exception.Message);
    }

    /// <summary>
    ///     Test that --depth immediately followed by another recognized option throws an exception
    ///     rather than silently attempting to parse the following option token as the depth value,
    ///     confirming the fix also applies to GetRequiredIntArgument, not just GetRequiredStringArgument.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFollowedByOption_ThrowsArgumentException()
    {
        // Arrange
        // (no setup required)

        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "--enforce"]));

        // Assert
        Assert.Contains("--depth requires a depth argument", exception.Message);
    }

    /// <summary>
    ///     Test that an argument error message is exactly the intended text, with no parameter-name suffix.
    /// </summary>
    [Fact]
    public void Context_Create_UnknownArgument_MessageHasNoParameterName()
    {
        // Act: parse an unknown argument
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));

        // Assert: the message is the intended text only, as Program prints it to the user
        Assert.Equal("Unsupported argument '--unknown'", exception.Message);
    }

    /// <summary>
    ///     Test that an option of the tool given in place of the --log value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: give another option of the tool where the log file name belongs
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log", "--silent"]));

        // Assert: the usual missing-value error is reported instead of taking '--silent' as the file name
        Assert.Equal("--log requires a filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that a value starting with '-' that is not an option of the tool is still accepted.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_DashPrefixedValue_SetsResultsFile()
    {
        // Act: give a file name that starts with '-' but is not an option name
        using var context = Context.Create(["--results", "-results.trx"]);

        // Assert: the value is taken as the file name
        Assert.Equal("-results.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that --log creates the folder of the log file when it does not exist.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_MissingFolder_CreatesLogFile()
    {
        // Arrange: a log file path below a folder that does not exist
        var rootDir = Path.Combine(Path.GetTempPath(), $"context_test_{Guid.NewGuid()}");
        var logFile = Path.Combine(rootDir, "missing", "output.log");
        try
        {
            // Act: open the log and write to it
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");
            }

            // Assert: the folder and the log file were created
            Assert.Contains("Test message", File.ReadAllText(logFile));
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
    ///     Test that --log reports an InvalidOperationException when the folder of the log file cannot be created.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException()
    {
        // Arrange: a file that stands where the folder of the log file must be
        var blockingFile = Path.Combine(Path.GetTempPath(), $"context_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        try
        {
            // Act & Assert: the usual log-open error is reported
            var exception = Assert.Throws<InvalidOperationException>(() =>
                Context.Create(["--log", Path.Combine(blockingFile, "output.log")]));
            Assert.StartsWith("Failed to open log file", exception.Message);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }
}
