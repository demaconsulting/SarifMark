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
///     Unit tests for the PathHelpers class.
/// </summary>
public class PathHelpersTests
{
    /// <summary>
    ///     Test that SafePathCombine throws ArgumentNullException for null base path.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_NullBasePath_ThrowsArgumentNullException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentNullException>(() =>
            PathHelpers.SafePathCombine(null!, "file.txt"));
        Assert.Equal("basePath", exception.ParamName);
    }

    /// <summary>
    ///     Test that SafePathCombine throws ArgumentNullException for null relative path.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_NullRelativePath_ThrowsArgumentNullException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentNullException>(() =>
            PathHelpers.SafePathCombine("/home/user", null!));
        Assert.Equal("relativePath", exception.ParamName);
    }

    /// <summary>
    ///     Test that SafePathCombine successfully combines valid paths.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_ValidPaths_CombinesSuccessfully()
    {
        // Arrange
        var basePath = "/home/user";
        var relativePath = "documents/file.txt";

        // Act
        var result = PathHelpers.SafePathCombine(basePath, relativePath);

        // Assert
        Assert.Equal(Path.Combine(basePath, relativePath), result);
    }

    /// <summary>
    ///     Test that SafePathCombine throws ArgumentException for path with parent directory traversal.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_PathWithParentDirectory_ThrowsArgumentException()
    {
        // Arrange
        var basePath = "/home/user";
        var relativePath = "../etc/passwd";

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            PathHelpers.SafePathCombine(basePath, relativePath));
        Assert.Contains("Invalid path component", exception.Message);
        Assert.Equal("relativePath", exception.ParamName);
    }

    /// <summary>
    ///     Test that SafePathCombine throws ArgumentException for path with double dots in middle.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_PathWithDoubleDots_ThrowsArgumentException()
    {
        // Arrange
        var basePath = "/home/user";
        var relativePath = "documents/../../../etc/passwd";

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
            PathHelpers.SafePathCombine(basePath, relativePath));
        Assert.Contains("Invalid path component", exception.Message);
        Assert.Equal("relativePath", exception.ParamName);
    }

    /// <summary>
    ///     Test that SafePathCombine accepts a filename that contains ".." as an embedded substring.
    ///     The post-combine check uses <see cref="Path.GetRelativePath"/> which treats ".." as an
    ///     escape segment only when it is the full result or is followed by a directory separator,
    ///     so names like "v1..0.sarif" are accepted as valid in-base filenames.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_FilenameWithEmbeddedDots_CombinesSuccessfully()
    {
        // Arrange - "v1..0.sarif" contains ".." but is not a path traversal
        var basePath = "/home/user";
        var relativePath = "v1..0.sarif";

        // Act
        var result = PathHelpers.SafePathCombine(basePath, relativePath);

        // Assert
        Assert.Equal(Path.Combine(basePath, relativePath), result);
    }

    /// <summary>
    ///     Test that SafePathCombine throws ArgumentException for absolute paths.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_AbsolutePath_ThrowsArgumentException()
    {
        // Arrange
        var unixBasePath = "/home/user";
        var unixRelativePath = "/etc/passwd";

        // Act & Assert
        var unixException = Assert.Throws<ArgumentException>(() =>
            PathHelpers.SafePathCombine(unixBasePath, unixRelativePath));
        Assert.Contains("Invalid path component", unixException.Message);
        Assert.Equal("relativePath", unixException.ParamName);

        // Windows absolute paths are only rooted on Windows
        if (OperatingSystem.IsWindows())
        {
            // Arrange
            var windowsBasePath = "C:\\Users\\User";
            var windowsRelativePath = "C:\\Windows\\System32";

            // Act & Assert
            var windowsException = Assert.Throws<ArgumentException>(() =>
                PathHelpers.SafePathCombine(windowsBasePath, windowsRelativePath));
            Assert.Contains("Invalid path component", windowsException.Message);
            Assert.Equal("relativePath", windowsException.ParamName);
        }
    }

    /// <summary>
    ///     Test that SafePathCombine accepts simple filename.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_SimpleFilename_CombinesSuccessfully()
    {
        // Arrange
        var basePath = "/home/user/documents";
        var relativePath = "file.txt";

        // Act
        var result = PathHelpers.SafePathCombine(basePath, relativePath);

        // Assert
        Assert.Equal(Path.Combine(basePath, relativePath), result);
    }

    /// <summary>
    ///     Test that SafePathCombine accepts path with subdirectories.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_PathWithSubdirectories_CombinesSuccessfully()
    {
        // Arrange
        var basePath = "/home/user";
        var relativePath = "documents/work/report.pdf";

        // Act
        var result = PathHelpers.SafePathCombine(basePath, relativePath);

        // Assert
        Assert.Equal(Path.Combine(basePath, relativePath), result);
    }

    /// <summary>
    ///     Test that SafePathCombine accepts GUID-based filename.
    /// </summary>
    [Fact]
    public void PathHelpers_SafePathCombine_GuidBasedFilename_CombinesSuccessfully()
    {
        // Arrange
        var basePath = Path.GetTempPath();
        var guid = Guid.NewGuid();
        var relativePath = $"test-{guid}.tmp";

        // Act
        var result = PathHelpers.SafePathCombine(basePath, relativePath);

        // Assert
        Assert.Equal(Path.Combine(basePath, relativePath), result);
    }

    /// <summary>
    ///     Test that CreateParentDirectory creates every missing folder of an output file path.
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_MissingFolder_CreatesFolder()
    {
        // Arrange: a file path two folder levels below a folder that does not exist
        var rootDir = Path.Combine(Path.GetTempPath(), $"path_helpers_test_{Guid.NewGuid()}");
        var filePath = Path.Combine(rootDir, "sub", "output.log");
        try
        {
            // Act: create the folder of the file
            PathHelpers.CreateParentDirectory(filePath);

            // Assert: the folder exists and the file itself was not created
            Assert.True(Directory.Exists(Path.Combine(rootDir, "sub")));
            Assert.False(File.Exists(filePath));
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
    ///     Test that CreateParentDirectory leaves an existing folder and its files as they are.
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_ExistingFolder_KeepsContents()
    {
        // Arrange: an existing folder that already holds a file
        var rootDir = Path.Combine(Path.GetTempPath(), $"path_helpers_test_{Guid.NewGuid()}");
        Directory.CreateDirectory(rootDir);
        var existingFile = Path.Combine(rootDir, "existing.txt");
        File.WriteAllText(existingFile, "keep");
        try
        {
            // Act: ask for the folder of a new file in the same folder
            PathHelpers.CreateParentDirectory(Path.Combine(rootDir, "output.log"));

            // Assert: the existing file is unchanged
            Assert.Equal("keep", File.ReadAllText(existingFile));
        }
        finally
        {
            Directory.Delete(rootDir, true);
        }
    }

    /// <summary>
    ///     Test that CreateParentDirectory throws IOException when a file has the name of the folder.
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_FolderIsFile_ThrowsIOException()
    {
        // Arrange: a file that stands where the folder of the output file must be
        var blockingFile = Path.Combine(Path.GetTempPath(), $"path_helpers_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        try
        {
            // Act & Assert: the folder cannot be created
            Assert.ThrowsAny<IOException>(() =>
                PathHelpers.CreateParentDirectory(Path.Combine(blockingFile, "output.log")));
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that CreateParentDirectory throws ArgumentNullException when filePath is null.
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_NullPath_ThrowsArgumentNullException()
    {
        // Arrange & Act & Assert: null filePath throws ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => PathHelpers.CreateParentDirectory(null!));
    }

    /// <summary>
    ///     Test that CreateParentDirectory throws ArgumentException when filePath is empty or blank.
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_EmptyPath_ThrowsArgumentException()
    {
        // Arrange & Act & Assert: an empty or blank path names no file and is rejected
        Assert.Throws<ArgumentException>(() => PathHelpers.CreateParentDirectory(""));
        Assert.Throws<ArgumentException>(() => PathHelpers.CreateParentDirectory("   "));
    }
}
