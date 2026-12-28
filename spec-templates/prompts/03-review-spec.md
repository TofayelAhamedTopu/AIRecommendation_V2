# Prompt 03 – Review the specification

| | |
|---|---|
| **Goal** | A second opinion on the spec: ambiguity, missing cases, testability. The AI does **not** change the spec. |
| **Before** | `spec.md` was refined with prompt 02. |
| **Run in** | A new conversation – if possible with a **different model** than the one used for prompt 02. |
| **Attach** | `specs/constitution.md`, `specs/spec.md` |
| **Message** | The text in the box below (or run `tools/make-prompt`). |
| **The AI returns** | A review report between `=== BEGIN spec-review.md ===` and `=== END spec-review.md ===`. |
| **Copy back** | Create the file `specs/reviews/spec-review.md` and paste the report (without the marker lines). Then fill the empty *Decision* column of every finding: `Accepted – <what you change>` or `Rejected – <reason>`. Make the accepted changes **in `spec.md` by hand** (or ask the AI for one specific change and review it). |
| **Then** | Set `Status: Reviewed` in `spec.md`, check the spec checklist in `README.md`, commit both files. |

## Prompt text – copy everything inside the box

```text
You are a strict reviewer of software requirements. Review the attached spec.md.
Do NOT rewrite the specification.

Check each requirement and scenario against these criteria:
- Unambiguous: no vague words (fast, easy, properly, nicely, user-friendly, etc.)
- Testable: a scenario with concrete values exists
- Complete: error cases, edge cases, boundary values, empty/invalid input, limits are covered
- Consistent: no contradictions between requirements, clarifications and scope
- Atomic: one requirement = one behaviour
- Free of implementation details
- Traceable: IDs are unique, every REQ has a story and at least one scenario
- In scope: nothing beyond goal and scope (sections 1–3)

Output format:
=== BEGIN spec-review.md ===
# Spec review – <date>, reviewed version <version of spec.md>

| # | Severity | ID / section | Problem | Suggested fix or question | Decision |
|---|---|---|---|---|---|
| 1 | High/Medium/Low | … | … | … | |

## Requirements without scenarios
- …

## Missing "If … then" (unwanted behaviour) cases
- …

## Verdict
Ready for planning / Not ready – <the 3 most important reasons>
=== END spec-review.md ===

Leave the Decision column empty – it is filled in by a person.
```
