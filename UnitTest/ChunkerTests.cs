using Microsoft.VisualStudio.TestTools.UnitTesting;
using AIRecommendation.Core;
using System.Linq;

namespace UnitTest;

/// [REFERENCE]: ChunkerTests
/// [PURPOSE]: Validates the text chunking logic, ensuring it handles long texts, short texts, and empty inputs correctly.
[TestClass]
public class ChunkerTests
{
    // ============================================================
    // TEST 1: Split long text into multiple chunks
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: ChunkText_ShouldReturnMultipleChunks_WhenTextExceedsLimit
    /// [PURPOSE]: Verifies that text exceeding the limit is split into multiple parts.
    public void ChunkText_ShouldReturnMultipleChunks_WhenTextExceedsLimit()
    {
        var text = "This is a sentence that is long. This is another sentence. This is a third sentence that makes it longer.";
        var chunkSize = 40;
        var chunker = new Chunker();

        var chunks = chunker.ChunkText(text, chunkSize);

#pragma warning disable MSTEST0037
        Assert.IsTrue(chunks.Count > 1, "Text should have been split into multiple chunks.");
#pragma warning restore MSTEST0037
        Assert.IsTrue(chunks.All(c => c.Length <= chunkSize + 50), "No chunk should significantly exceed the limit (allowing for sentence preservation).");
    }

    // ============================================================
    // TEST 2: Single chunk for short text
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: ChunkText_ShouldReturnSingleChunk_ForShortText
    /// [PURPOSE]: Verifies that short text remains a single chunk.
    public void ChunkText_ShouldReturnSingleChunk_ForShortText()
    {
        var text = "Short text.";
        var chunkSize = 100;
        var chunker = new Chunker();

        var chunks = chunker.ChunkText(text, chunkSize);

#pragma warning disable MSTEST0037
        Assert.AreEqual(1, chunks.Count, "Expected exactly one chunk.");
#pragma warning restore MSTEST0037
        Assert.AreEqual(text, chunks[0].Trim(), "Chunk content mismatch.");
    }

    // ============================================================
    // TEST 3: Handle empty or null text
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: ChunkText_ShouldReturnEmpty_ForNullOrEmptyInput
    /// [PURPOSE]: Verifies that null or empty input results in no chunks.
    public void ChunkText_ShouldReturnEmpty_ForNullOrEmptyInput()
    {
        var chunker = new Chunker();
        Assert.IsEmpty(chunker.ChunkText(null!, 100));
        Assert.IsEmpty(chunker.ChunkText("", 100));
    }
}
