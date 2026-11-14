using Microsoft.VisualStudio.TestTools.UnitTesting;
using AIRecommendation.Core;
using System.Threading.Tasks;
using System.Threading;
using System;
using System.Net.Http;
using Microsoft.Data.SqlClient;

namespace UnitTest;

/// [REFERENCE]: EnvironmentAndServerTests
/// [PURPOSE]: Unit tests for Environment Key validations and Server database configurations.
[TestClass]
public class EnvironmentAndServerTests
{
    // ============================================================
    // TEST 1: Missing OpenAI API Key check
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: OpenAIEmbeddings_ShouldThrow_WhenApiKeyMissing
    /// [PURPOSE]: Verifies exception is thrown when the API key environment variable is not set.
    public async Task OpenAIEmbeddings_ShouldThrow_WhenApiKeyMissing()
    {
        // 1. Arrange
        var missingVariable = "API_KEY_TEST_MISSING_" + Guid.NewGuid().ToString("N");
        var opt = new OpenAIOptions
        {
            ApiKeyEnvVar = missingVariable,
            BaseUrl = "http://localhost",
            EmbeddingModel = "test-model"
        };
        var http = new HttpClient();
        var embeddings = new OpenAIEmbeddings(http, opt);

        // 2 & 3. Act & Assert
        InvalidOperationException? trappedEx = null;
        try
        {
            await embeddings.CreateAsync("Test string", CancellationToken.None);
        }
        catch (InvalidOperationException ex)
        {
            trappedEx = ex;
        }

        Assert.IsNotNull(trappedEx, "Expected InvalidOperationException was not thrown for missing API Key environment variable.");
        Assert.Contains("Missing env var", trappedEx.Message);
        Assert.Contains(missingVariable, trappedEx.Message);
    }

    // ============================================================
    // TEST 2: Bad Configuration Database Server Connection
    // ============================================================
    [TestMethod]
    /// [REFERENCE]: DbStore_EnsureSchemaAsync_ShouldThrow_WhenServerIsInvalid
    /// [PURPOSE]: Verifies proper error handling when the database server is unreachable or configuration is invalid.
    public async Task DbStore_EnsureSchemaAsync_ShouldThrow_WhenServerIsInvalid()
    {
        // 1. Arrange a syntactically correct but totally invalid destination connection string
        var badConnStr = "Server=tcp:invalid-nonexistent-server.database.windows.net,1433;Initial Catalog=embeddingdb;User ID=test;Password=test;Connection Timeout=1;";
        var store = new DbStore(badConnStr);

        // 2 & 3. Act & Assert
        Exception? dbEx = null;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            await store.EnsureSchemaAsync(cts.Token);
        }
        catch (Exception ex) when (ex is SqlException || ex is TaskCanceledException || ex is OperationCanceledException)
        {
            dbEx = ex;
        }

        Assert.IsNotNull(dbEx, "Expected SqlException for unresolvable/invalid server was not thrown.");
    }
}
