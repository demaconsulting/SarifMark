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
///     Subsystem tests for the SARIF reading subsystem.
/// </summary>
public class SarifTests
{
    private readonly string _testDataPath;

    /// <summary>
    ///     Initialize test by locating test data.
    /// </summary>
    public SarifTests()
    {
        _testDataPath = Path.Combine(AppContext.BaseDirectory, "TestData");
    }

    /// <summary>
    ///     Test that processing a valid SARIF file succeeds.
    /// </summary>
    [Fact]
    public void Sarif_Read_ValidSarifFile_ProcessesSuccessfully()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);

        // Assert
        Assert.Equal("TestTool", results.Runs[0].ToolName);
        Assert.Equal("1.0.0", results.Runs[0].ToolVersion);
        Assert.Equal(1, results.Runs[0].ResultCount);
    }

    /// <summary>
    ///     Test that reading a non-existent SARIF file throws FileNotFoundException.
    /// </summary>
    [Fact]
    public void Sarif_Read_NonExistentFile_ThrowsFileNotFoundException()
    {
        // Arrange
        var nonExistentPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.sarif");

        // Act
        var exception = Assert.Throws<FileNotFoundException>(() => SarifResults.Read(nonExistentPath));

        // Assert
        Assert.NotNull(exception);
    }

    /// <summary>
    ///     Test that generating a report at default depth produces the expected markdown content.
    /// </summary>
    [Fact]
    public void Sarif_GenerateReport_DefaultDepth_ProducesMarkdownContent()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);
        var reportContent = results.ToMarkdown(1);

        // Assert
        Assert.Contains("# TestTool Analysis", reportContent);
    }

    /// <summary>
    ///     Test that the report depth parameter is configurable.
    /// </summary>
    [Fact]
    public void Sarif_GenerateReport_ReportDepth_IsConfigurable()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);
        var reportContent = results.ToMarkdown(3);

        // Assert
        Assert.Contains("### TestTool Analysis", reportContent);
    }

    /// <summary>
    ///     Test that reading an invalid SARIF file throws InvalidOperationException.
    /// </summary>
    [Fact]
    public void Sarif_Read_InvalidSarifFile_ThrowsInvalidOperationException()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "invalid.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => SarifResults.Read(sarifFile));

        // Assert
        Assert.NotNull(exception);
    }

    /// <summary>
    ///     Test that a generated report with multiple results formats them with proper line breaks.
    /// </summary>
    [Fact]
    public void Sarif_GenerateReport_MultipleResults_FormatsWithLineBreaks()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "multi-result.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);
        var reportContent = results.ToMarkdown(1);

        // Assert
        Assert.Contains("Found 2 issues", reportContent);
        Assert.Contains("first.cs", reportContent);
        Assert.Contains("second.cs", reportContent);

        // Verify results appear on separate lines with proper markdown line breaks
        Assert.Matches(@"first\.cs.*  \r?\nfile:///path/to/second\.cs", reportContent);
    }

    /// <summary>
    ///     Test that a generated report contains result count information.
    /// </summary>
    [Fact]
    public void Sarif_GenerateReport_ResultCount_ContainsResultCount()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);
        var reportContent = results.ToMarkdown(1);

        // Assert
        Assert.Contains("Found 1 issue", reportContent);
    }

    /// <summary>
    ///     Test that a generated report contains location information for results.
    /// </summary>
    [Fact]
    public void Sarif_GenerateReport_LocationInfo_ContainsLocationInfo()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);
        var reportContent = results.ToMarkdown(1);

        // Assert
        Assert.Contains("file:///path/to/file.cs", reportContent);
    }

    /// <summary>
    ///     Test that a generated report uses a custom heading when provided.
    /// </summary>
    [Fact]
    public void Sarif_GenerateReport_CustomHeading_UsesCustomHeading()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);
        var reportContent = results.ToMarkdown(1, "Custom Analysis Heading");

        // Assert
        Assert.Contains("Custom Analysis Heading", reportContent);
    }

    /// <summary>
    ///     Test that a generated report contains the file count.
    /// </summary>
    [Fact]
    public void Sarif_GenerateReport_FileCount_ContainsFileCount()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "sample.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);
        var reportContent = results.ToMarkdown(1);

        // Assert
        Assert.Contains("**Files:** 2", reportContent);
    }

    /// <summary>
    ///     Test that a multi-run SARIF file is processed correctly and all runs are returned.
    /// </summary>
    [Fact]
    public void Sarif_Read_MultiRunSarifFile_ProcessesAllRuns()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "multi-run.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);

        // Assert
        Assert.Equal(2, results.Runs.Count);
    }

    /// <summary>
    ///     Test that a CodeQL-style SARIF file with embedded message links produces a report in which
    ///     integer link targets are resolved against the related locations and no numeric Markdown link
    ///     is emitted, while web links are kept.
    /// </summary>
    [Fact]
    public void Sarif_GenerateReport_EmbeddedLinks_ResolvesRelatedLocations()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "embedded-links.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);
        var reportContent = results.ToMarkdown(1);

        // Assert: the cs/linq/missed-where finding names the related location instead of linking to "1"
        Assert.Contains(
            "test/Project.Tests/Utilities/UtilitiesSubsystemTests.cs(140): warning \\[cs/linq/missed-where\\] " +
            "This foreach loop implicitly filters its target sequence " +
            "(test/Project.Tests/Utilities/UtilitiesSubsystemTests.cs(142)) - " +
            "consider filtering the sequence explicitly using '.Where(...)'.  ",
            reportContent);

        // Assert: web link kept, relative URI inert, unmatched id reduced to text, escaped brackets literal
        Assert.Contains(
            "src/Project/Program.cs(12): note \\[cs/other\\] See [the guide](https://example.com/guide) and " +
            "notes (`docs/notes.md`) but nowhere or \\[0\\] literally.  ",
            reportContent);
        Assert.DoesNotContain("](1)", reportContent);
        Assert.DoesNotContain("](7)", reportContent);
    }

    /// <summary>
    ///     Test that a CodeQL-style SARIF file whose text contains Markdown characters produces a report
    ///     in which that text is escaped to render literally, related locations are resolved, and a
    ///     multi-line message stays on one line.
    /// </summary>
    [Fact]
    public void Sarif_GenerateReport_MarkdownCharacters_RenderLiterally()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "markdown-characters.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);
        var reportContent = results.ToMarkdown(1);

        // Assert: angle brackets in link text survive and both related locations are resolved
        Assert.Contains(
            @"src/Rendering/ClassRenderer.Members.cs(115): note \[cs/useless-upcast\] There is no need to upcast from " +
            @"null (src/Rendering/ClassRenderer.Members.cs(115)) to IReadOnlyList\<Double\> " +
            @"(src/Rendering/ClassRenderer.Members.cs(20)) - the conversion can be done implicitly.  ",
            reportContent);

        // Assert: underscores in a location, and Markdown punctuation in a rule ID and message, are escaped
        Assert.Contains(@"src/pkg/\_\_init\_\_.py(3): warning \[py/unused-import\] Import of 'os' is not used.  ", reportContent);
        Assert.Contains(
            @"src/pkg/\_\_init\_\_.py(7): error \[custom/\<rule\>\*\_name\_\|\#1\] Use \*emphasis\* and \_\_bold\_\_ sparingly.  ",
            reportContent);

        // Assert: the multi-line message is written on its result line, with each line break as a space
        Assert.Contains(@"src/pkg/\_\_init\_\_.py(9): warning \[py/multi-line\] First line. Second line. Third line.  ", reportContent);
    }

    /// <summary>
    ///     Test that reading a SARIF file that declares a version other than 2.1.0 succeeds and reports a
    ///     warning naming the declared version.
    /// </summary>
    [Fact]
    public void Sarif_Read_NonStandardVersion_ReportsWarning()
    {
        // Arrange
        var sarifFile = Path.Combine(_testDataPath, "old-version.sarif");
        Assert.True(File.Exists(sarifFile), $"Test SARIF file not found at {sarifFile}");

        // Act
        var results = SarifResults.Read(sarifFile);

        // Assert
        Assert.Equal(1, results.Runs[0].ResultCount);
        var warning = Assert.Single(results.Warnings);
        Assert.Contains("SARIF version '2.0.0' is not 2.1.0", warning);
    }
}
