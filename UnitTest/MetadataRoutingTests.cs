using AIRecommendation.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTest;

[TestClass]
public class MetadataRoutingTests
{
    [TestMethod]
    [DataRow("what is the language of Parasite", "Language", "Parasite")]
    [DataRow("language of Parasite", "Language", "Parasite")]
    [DataRow("spoken language for Parasite", "Language", "Parasite")]
    [DataRow("which country is Parasite from", "Country", "Parasite")]
    [DataRow("what is the rating of Parasite", "Rating", "Parasite")]
    [DataRow("imdb rating for Parasite", "Rating", "Parasite")]
    [DataRow("score of Parasite", "Rating", "Parasite")]
    public void ParseFilters_ShouldIdentifyMetadataFields(string input, string expectedField, string expectedTitle)
    {
        var filters = AgentRouter.ParseFilters(input);

        Assert.IsTrue(filters.IsExactLookup, $"Should be exact lookup for: {input}");
        Assert.AreEqual(expectedField, filters.ExactLookupKind, $"Wrong field for: {input}");
        Assert.AreEqual(expectedTitle, filters.TitleHint, $"Wrong title for: {input}");

        // Also ensure it's NOT a stats query
        Assert.IsFalse(AgentRouter.IsDatasetStatsQuery(input), $"Should NOT be a stats query: {input}");
    }
}
