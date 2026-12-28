# Constitution – AI Recommendation Agent v2

Rules that are always true for this project. People and AI tools must follow them.

## Technology
- C1: .NET 10, C# latest, nullable reference types enabled.
- C2: Unit tests with MSTest. Test project: `UnitTest`.
- C3: No new NuGet package without a decision (`D-xx`) in plan.md.
- C4: Database: SQL Server 2025 locally, later the Azure SQL server given by the professor. Embeddings are stored once, in the native `VECTOR(1536)` type.
- C5: Embeddings: OpenAI `text-embedding-3-small`. Re-ranking: Jev (typesafe.ai).

## Structure
- C6: Keep the existing solution: `ImportMode`, `AIRecommendation.Core`, `AIRecommendation`, `WebAPI`, `UnitTest`.
- C7: One class per file in new or changed code. No absolute paths.
- C8: The database schema is defined in one place only.

## Code quality and testing
- C9: Public types and members have XML documentation. Build without warnings.
- C10: Every scenario (`S-xx.y`) has at least one test that names its ID.
- C11: Tests are never changed just to make them pass.

## Security
- C12: No passwords or API keys in code, configuration files or prompts. Use environment variables or .NET user secrets.

## Working with AI
- C13: One task from tasks.md at a time. If the spec is unclear, stop and ask.
- C14: A person reviews every AI change before commit.

## Change log
| Date | Change | Agreed by |
|---|---|---|
| 2026-12-28 | Initial draft | to be agreed |