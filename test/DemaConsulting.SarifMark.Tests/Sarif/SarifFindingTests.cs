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
///     Unit tests for the SarifFinding record.
/// </summary>
public class SarifFindingTests
{
    /// <summary>
    ///     Test that the constructor stores all properties when all properties are provided.
    /// </summary>
    [Fact]
    public void SarifFinding_Constructor_AllPropertiesProvided_StoresAllProperties()
    {
        // Arrange & Act
        var result = new SarifFinding("RULE001", "error", "Error message", "src/File.cs", 42);

        // Assert
        Assert.Equal("RULE001", result.RuleId);
        Assert.Equal("error", result.Level);
        Assert.Equal("Error message", result.Message);
        Assert.Equal("src/File.cs", result.Uri);
        Assert.Equal(42, result.StartLine);
    }

    /// <summary>
    ///     Test that the Uri property is null when a null uri is provided to the constructor.
    /// </summary>
    [Fact]
    public void SarifFinding_Constructor_NullUri_UriPropertyIsNull()
    {
        // Arrange - No special setup needed

        // Act
        var result = new SarifFinding("RULE001", "error", "Error message", null, 42);

        // Assert
        Assert.Null(result.Uri);
    }

    /// <summary>
    ///     Test that the StartLine property is null when a null start line is provided to the constructor.
    /// </summary>
    [Fact]
    public void SarifFinding_Constructor_NullStartLine_StartLinePropertyIsNull()
    {
        // Arrange & Act
        var result = new SarifFinding("RULE001", "error", "Error message", "src/File.cs", null);

        // Assert
        Assert.Null(result.StartLine);
    }

    /// <summary>
    ///     Test that the related locations provided to the constructor are stored.
    /// </summary>
    [Fact]
    public void SarifFinding_Constructor_RelatedLocationsProvided_StoresRelatedLocations()
    {
        // Arrange
        var related = new List<SarifFinding.RelatedLocation> { new(1, "src/Other.cs", 142) };

        // Act
        var result = new SarifFinding("RULE001", "error", "Error message", "src/File.cs", 42, related);

        // Assert
        var stored = Assert.Single(result.RelatedLocations);
        Assert.Equal(1, stored.Id);
        Assert.Equal("src/Other.cs", stored.Uri);
        Assert.Equal(142, stored.StartLine);
    }

    /// <summary>
    ///     Test that the related locations are empty when none are provided, and that such findings
    ///     still compare equal.
    /// </summary>
    [Fact]
    public void SarifFinding_Constructor_NoRelatedLocations_RelatedLocationsEmpty()
    {
        // Arrange & Act
        var first = new SarifFinding("RULE001", "error", "Error message", "src/File.cs", 42);
        var second = new SarifFinding("RULE001", "error", "Error message", "src/File.cs", 42);

        // Assert
        Assert.Empty(first.RelatedLocations);
        Assert.Equal(first, second);
    }

    /// <summary>
    ///     Test that an empty related-location list supplied by the caller is normalized, so a finding built
    ///     with a freshly allocated empty list equals one built without related locations.
    /// </summary>
    [Fact]
    public void SarifFinding_Equality_EmptyRelatedLocationList_EqualsFindingWithoutRelatedLocations()
    {
        // Arrange
        var withoutRelated = new SarifFinding("RULE001", "error", "Error message", "src/File.cs", 42);

        // Act
        var withEmptyList = new SarifFinding(
            "RULE001", "error", "Error message", "src/File.cs", 42, new List<SarifFinding.RelatedLocation>());

        // Assert
        Assert.Equal(withoutRelated, withEmptyList);
        Assert.Equal(withoutRelated.GetHashCode(), withEmptyList.GetHashCode());
        Assert.Same(withoutRelated.RelatedLocations, withEmptyList.RelatedLocations);
    }

    /// <summary>
    ///     Test that findings compare related locations by value: equal content in separate lists is equal
    ///     (with equal hash codes) and different content is not.
    /// </summary>
    [Fact]
    public void SarifFinding_Equality_RelatedLocations_ComparedByValue()
    {
        // Arrange
        var first = new SarifFinding(
            "R", "warning", "m", "a.cs", 1, new List<SarifFinding.RelatedLocation> { new(1, "b.cs", 2) });
        var same = new SarifFinding(
            "R", "warning", "m", "a.cs", 1, new List<SarifFinding.RelatedLocation> { new(1, "b.cs", 2) });
        var differentLine = new SarifFinding(
            "R", "warning", "m", "a.cs", 1, new List<SarifFinding.RelatedLocation> { new(1, "b.cs", 3) });
        var none = new SarifFinding("R", "warning", "m", "a.cs", 1);

        // Act & Assert
        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(first, differentLine);
        Assert.NotEqual(first, none);
    }
}
