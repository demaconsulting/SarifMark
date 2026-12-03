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
///     Subsystem tests for the Utilities subsystem.
/// </summary>
public class UtilitiesTests
{
    /// <summary>
    ///     Test that the Utilities subsystem provides safe path-handling that combines valid paths.
    /// </summary>
    [Fact]
    public void Utilities_SafePathHandling_ValidPaths_CombinesSuccessfully()
    {
        // Arrange
        var basePath = Path.GetTempPath();
        var relativePath = "subdirectory/file.txt";

        // Act
        var result = PathHelpers.SafePathCombine(basePath, relativePath);

        // Assert
        Assert.Equal(Path.Combine(basePath, relativePath), result);
    }

    /// <summary>
    ///     Test that the Utilities subsystem rejects path-traversal attacks.
    /// </summary>
    [Fact]
    public void Utilities_SafePathHandling_PathTraversal_ThrowsException()
    {
        // Arrange
        var basePath = Path.GetTempPath();
        var maliciousPath = "../../../etc/passwd";

        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            PathHelpers.SafePathCombine(basePath, maliciousPath));
    }

    /// <summary>
    ///     Test that the Utilities subsystem rejects absolute path input.
    /// </summary>
    [Fact]
    public void Utilities_SafePathHandling_AbsolutePath_ThrowsException()
    {
        // Arrange
        var basePath = Path.GetTempPath();
        var absolutePath = "/etc/passwd";

        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            PathHelpers.SafePathCombine(basePath, absolutePath));
    }

    /// <summary>
    ///     Test that the Utilities subsystem rejects null relative path input.
    /// </summary>
    [Fact]
    public void Utilities_SafePathHandling_NullRelativePath_ThrowsException()
    {
        // Arrange
        var basePath = Path.GetTempPath();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            PathHelpers.SafePathCombine(basePath, null!));
    }

    /// <summary>
    ///     Test that the Utilities subsystem prepares an output file path in a folder that does not exist yet.
    /// </summary>
    [Fact]
    public void Utilities_OutputFileWorkflow_MissingFolder_CreatesFolderForFile()
    {
        // Arrange: a safe output path below a folder that does not exist
        var rootDir = PathHelpers.SafePathCombine(Path.GetTempPath(), $"output_{Guid.NewGuid()}");
        var outputFile = PathHelpers.SafePathCombine(rootDir, "reports/result.txt");
        try
        {
            // Act: create the folder of the output file, then write the file
            PathHelpers.CreateParentDirectory(outputFile);
            File.WriteAllText(outputFile, "result");

            // Assert: the file was written into the new folder
            Assert.Equal("result", File.ReadAllText(outputFile));
        }
        finally
        {
            if (Directory.Exists(rootDir))
            {
                Directory.Delete(rootDir, true);
            }
        }
    }
}
