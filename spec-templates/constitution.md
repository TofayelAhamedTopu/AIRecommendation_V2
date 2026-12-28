# Constitution – <Project name>

Rules that are always true for this project. People and AI tools must follow them.
Changes are agreed explicitly and recorded in the change log below.

<!-- The rules below are examples for a C#/.NET project. Keep, adapt or delete them. -->

## Technology
- C1: .NET <version>, C# latest, nullable reference types enabled.
- C2: Unit tests with <MSTest | xUnit | NUnit>. Test project name: `<Project>.Tests`.
- C3: No new dependency (NuGet package) without a decision (`D-xx`) in plan.md. Prefer the .NET base class library.

## Structure
- C4: One solution in the repository root: `<Project>/`, `<Project>.Tests/`, `docs/` <adapt to the project>.
- C5: One class per file. No absolute paths – relative paths or configuration only.

## Code quality
- C6: Follow the C# coding conventions. All public types and members have XML documentation (`///`).
- C7: Build without warnings. Non-obvious code is commented.

## Testing
- C8: Every scenario (`S-xx.y`) has at least one test that names the scenario id in its XML comment.
- C9: Tests are written before or together with the implementation. Tests are never changed just to make them pass.

## Security
- C10: No secrets (API keys, passwords, tokens) in code, configuration files or prompts. Use environment variables
  or a secret store.

## Working with AI
- C11: One task from tasks.md at a time. If the spec is unclear: stop and ask, do not invent requirements.
- C12: Every AI-generated change is reviewed by a person before commit. <Optional: important prompts are logged in
  `<prompt log file>`.>

## Change log
| Date | Change | Agreed by |
|---|---|---|
| YYYY-MM-DD | Initial version | <name(s)> |
