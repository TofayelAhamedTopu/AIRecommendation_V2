using AIRecommendation;
using AIRecommendation.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace UnitTest;

/// [REFERENCE]: CosineSimilarityTests
/// [PURPOSE]: Verifies the mathematical accuracy and edge-case handling of the cosine similarity calculation engine.
[TestClass]
public class CosineSimilarityTests
{
    // ------------------------------------------------------------
    // Test 1: Identical vectors → similarity = 1
    // ------------------------------------------------------------
    [TestMethod]
    /// [REFERENCE]: Calculate_ShouldReturnOne_ForIdenticalVectors
    /// [PURPOSE]: Verifies identical vectors return a similarity score of 1.
    public void Calculate_ShouldReturnOne_ForIdenticalVectors()
    {
        float[] a = [1f, 2f, 3f];
        float[] b = [1f, 2f, 3f];

        var result = CosineSimilarity.Compute(a, b);

        Assert.AreEqual(1f, result, 0.0001f,
            "Cosine similarity of identical vectors should be 1.");
    }

    // ------------------------------------------------------------
    // Test 2: Orthogonal vectors → similarity = 0
    // ------------------------------------------------------------
    [TestMethod]
    /// [REFERENCE]: Calculate_ShouldReturnZero_ForOrthogonalVectors
    /// [PURPOSE]: Verifies orthogonal vectors return a similarity score of 0.
    public void Calculate_ShouldReturnZero_ForOrthogonalVectors()
    {
        float[] a = [1f, 0f];
        float[] b = [0f, 1f];

        var result = CosineSimilarity.Compute(a, b);

        Assert.AreEqual(0f, result, 0.0001f,
            "Cosine similarity of orthogonal vectors should be 0.");
    }

    // ------------------------------------------------------------
    // Test 3: Opposite vectors → similarity = -1
    // ------------------------------------------------------------
    [TestMethod]
    /// [REFERENCE]: Calculate_ShouldReturnMinusOne_ForOppositeVectors
    /// [PURPOSE]: Verifies opposite vectors return a similarity score of -1.
    public void Calculate_ShouldReturnMinusOne_ForOppositeVectors()
    {
        float[] a = [1f, 2f];
        float[] b = [-1f, -2f];

        var result = CosineSimilarity.Compute(a, b);

        Assert.AreEqual(-1f, result, 0.0001f,
            "Cosine similarity of opposite vectors should be -1.");
    }

    // ------------------------------------------------------------
    // Test 4: Zero vector → similarity = 0
    // ------------------------------------------------------------
    [TestMethod]
    /// [REFERENCE]: Calculate_ShouldReturnZero_WhenOneVectorIsZero
    /// [PURPOSE]: Verifies vectors with zero magnitude return 0.
    public void Calculate_ShouldReturnZero_WhenOneVectorIsZero()
    {
        float[] a = [0f, 0f, 0f];
        float[] b = [1f, 2f, 3f];

        var result = CosineSimilarity.Compute(a, b);

        Assert.AreEqual(0f, result,
            "Similarity with zero magnitude vector should be 0.");
    }

    // ------------------------------------------------------------
    // Test 5: Different length vectors → throw ArgumentException
    // ------------------------------------------------------------
    [TestMethod]
    /// [REFERENCE]: Calculate_ShouldReturnZero_WhenLengthsDiffer
    /// [PURPOSE]: Verifies that vectors of different lengths return 0.
    public void Calculate_ShouldReturnZero_WhenLengthsDiffer()
    {
        float[] a = [1f, 2f];
        float[] b = [1f];

        var result = CosineSimilarity.Compute(a, b);
        Assert.AreEqual(0f, result, "Should return 0 when lengths differ.");
    }
    // ------------------------------------------------------------
    // Test 6: Null vector → throw ArgumentNullException
    // ------------------------------------------------------------
    [TestMethod]
    /// [REFERENCE]: Calculate_ShouldReturnZero_WhenVectorIsNull
    /// [PURPOSE]: Verifies that null vectors return 0.
    public void Calculate_ShouldReturnZero_WhenVectorIsNull()
    {
        float[] a = null!;
        float[] b = [1f, 2f];

        var result = CosineSimilarity.Compute(a, b);
        Assert.AreEqual(0f, result, "Should return 0 when vector is null.");
    }
}