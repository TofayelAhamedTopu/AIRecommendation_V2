# Prompt 06 – Check consistency of spec, plan and tasks

| | |
|---|---|
| **Goal** | A second opinion: does every requirement and scenario have a component, a task and a test? Is there anything nobody asked for? The AI does **not** change the files. |
| **Before** | `spec.md`, `plan.md` and `tasks.md` are filled in. Once code exists: also the test names. |
| **Run in** | A new conversation – if possible with a **different model**. Repeat before every release or review. |
| **Attach** | `specs/constitution.md`, `specs/spec.md`, `specs/plan.md`, `specs/tasks.md` (once code exists also the output of `dotnet test --list-tests`, pasted as text) |
| **Message** | The text in the box below (or run `tools/make-prompt`). |
| **The AI returns** | A report between `=== BEGIN consistency.md ===` and `=== END consistency.md ===`. |
| **Copy back** | Create or overwrite `specs/reviews/consistency.md` with the report (without the marker lines). Fix every *High* and *Medium* problem in the file the report names – behaviour changes always in `spec.md` first. |
| **Then** | Run the prompt again until the verdict is "Consistent". Set `Status: Approved` in `tasks.md`, commit. |

## Prompt text – copy everything inside the box

```text
You are a quality assurance engineer. Check the attached constitution.md, spec.md,
plan.md and tasks.md for consistency. Do NOT rewrite the documents.

Output format:
=== BEGIN consistency.md ===
# Consistency check – <date>

## Traceability
| REQ | S | Component (plan) | Task(s) | Test(s) | Status |
|---|---|---|---|---|---|
| REQ-01 | S-01.1 | … | T02 | … | OK / <problem> |

## Problems
| # | Severity | Problem | Document to change |
|---|---|---|---|
| 1 | High/Medium/Low | … | spec.md / plan.md / tasks.md |

## Verdict
Consistent / Not consistent – <the top 3 fixes>
=== END consistency.md ===

Check for these problems:
- requirements or scenarios without a component, a task or a test
- tasks or components that no requirement needs (scope creep)
- contradictions between spec, plan and tasks (names, behaviour, data formats)
- plan or tasks that violate the constitution
- tasks that are too big, have no "Done when" or depend on later tasks
- if test names are given: tests that do not match any scenario, scenarios without a test
Remember: behaviour changes go to spec.md first.
```
