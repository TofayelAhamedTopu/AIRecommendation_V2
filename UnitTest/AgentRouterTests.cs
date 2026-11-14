using AIRecommendation.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Threading;
using System.Threading.Tasks;

namespace UnitTest;

/// [REFERENCE]: AgentRouterTests
/// [PURPOSE]: Verifies the updated static routing logic for user queries.
[TestClass]
public class AgentRouterTests
{
    [TestMethod]
    /// [REFERENCE]: RouteAsync_ShouldReturnGreeting_ForSimpleHi
    /// [PURPOSE]: Verifies 'hi' routes to 'Greeting'.
    public async Task RouteAsync_ShouldReturnGreeting_ForSimpleHi()
    {
        var (tool, intent) = await AgentRouter.RouteAsync("hi");
        Assert.AreEqual("Greeting", tool);
        Assert.AreEqual("hi", intent);
    }

    [TestMethod]
    /// [REFERENCE]: RouteAsync_ShouldReturnRecommendDocuments_ForComplexQuery
    /// [PURPOSE]: Verifies complex movie query routes to 'RecommendDocuments'.
    public async Task RouteAsync_ShouldReturnRecommendDocuments_ForComplexQuery()
    {
        var (tool, intent) = await AgentRouter.RouteAsync("I need a sci-fi movie with time travel");
        Assert.AreEqual("RecommendDocuments", tool);
        Assert.AreEqual("I need a sci-fi movie with time travel", intent);
    }

    [TestMethod]
    /// [REFERENCE]: RouteAsync_ShouldReturnChatHistory_ForPreviousTalkQuestion
    /// [PURPOSE]: Verifies conversation history query routes to 'ChatHistory'.
    public async Task RouteAsync_ShouldReturnChatHistory_ForPreviousTalkQuestion()
    {
        var (tool, _) = await AgentRouter.RouteAsync("What have we talked about earlier?");
        Assert.AreEqual("ChatHistory", tool);
    }

    [TestMethod]
    /// [REFERENCE]: RouteAsync_ShouldReturnDatasetStats_ForStatsQuery
    /// [PURPOSE]: Verifies statistics query routes to 'DatasetStats'.
    public async Task RouteAsync_ShouldReturnDatasetStats_ForStatsQuery()
    {
        var (tool, _) = await AgentRouter.RouteAsync("how many movies are there?");
        Assert.AreEqual("DatasetStats", tool);
    }

    [TestMethod]
    /// [REFERENCE]: IsMetaQuery_ShouldIdentifyHistoryAndStats
    /// [PURPOSE]: Verifies the helper correctly identifies meta/stats queries.
    public void IsMetaQuery_ShouldIdentifyHistoryAndStats()
    {
        Assert.IsTrue(AgentRouter.IsMetaQuery("how many movies are in the dataset"));
        Assert.IsTrue(AgentRouter.IsMetaQuery("what have we talked about"));
        Assert.IsFalse(AgentRouter.IsMetaQuery("recommend me a movie"));
    }
}
