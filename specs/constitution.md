# Constitution – AI Recommendation Agent v2

Rules that are always true for this project. People and AI tools must follow them.

## Technology
- C1: .NET 11, C# latest, nullable reference types enabled. All projects are built for x64, because SQL Server 2025 and the OCR DLLs need it.
- C2: Unit tests with MSTest. Test project: `UnitTest`.
- C3: No new NuGet package without a decision (`D-xx`) in plan.md.
- C4: Database: SQL Server 2025 locally, later the Azure SQL server given by the professor. Embeddings are stored once, in the native `VECTOR(1536)` type.
- C5: Embeddings: OpenAI `text-embedding-3-small`. Re-ranking: Jev (typesafe.ai). Intent recognition and document answers: one OpenAI chat model, chosen as a decision (`D-xx`) in plan.md.

## Structure
- C6: Keep the existing solution: `ImportMode`, `AIRecommendation.Core`, `AIRecommendation`, `UnitTest`.
- C7: One class per file in new or changed code. No absolute paths.
- C8: The database schema is defined in one place only.
- C16: Minimum scores, time limits and the number of results are defined in one configuration place, not in the middle of the code.

## Code quality and testing
- C9: Public types and members have XML documentation. Build without warnings.
- C10: Every scenario (`S-xx.y`) has at least one test that names its ID.
- C11: Tests are never changed just to make them pass.
- C18: Unit tests do not call OpenAI or Jev. They use test replacements with fixed scores. Only the benchmark uses the real services.

## Data and answers
- C15: Answers come only from the stored data. The system never invents films, facts or resolution steps.
- C17: Numbers and dates in files and logs do not depend on the computer's language: `0.50`, not `0,50`, and dates as `YYYY-MM-DD`.

## Security
- C12: No passwords or API keys in code, configuration files or prompts. Use environment variables or .NET user secrets.

## Working with AI
- C13: One task from tasks.md at a time. If the spec is unclear, stop and ask.
- C14: A person reviews every AI change before commit.

## Change log
| Date | Change | Agreed by |
|---|---|---|
| 2026-12-28 | Initial draft | to be agreed |
| 2026-12-30 | C5 changed, C15 to C18 added after spec 0.2 | to be agreed |