# Prompt 05 – Create the tasks from the plan

| | |
|---|---|
| **Goal** | The AI breaks the plan into small, testable tasks, each linked to requirements and scenarios. |
| **Before** | `plan.md` has `Status: Approved`. `tasks.md` is still the template copied from `spec-templates/` – it shows the AI the structure to fill. |
| **Run in** | A new conversation. |
| **Attach** | `specs/spec.md`, `specs/plan.md`, `specs/tasks.md` |
| **Message** | The text in the box below (or run `tools/make-prompt`). Optional: add one line with iteration dates and team members at the end of the message. |
| **The AI returns** | The **complete `tasks.md`** between `=== BEGIN tasks.md ===` and `=== END tasks.md ===`, followed by a coverage table. |
| **Copy back** | Replace the whole content of `specs/tasks.md` with the text between the marker lines. Use the coverage table to check that every scenario has a task – do not copy it into the file. |
| **Then** | Run prompt 06 (consistency check) before you approve the tasks. |

## Prompt text – copy everything inside the box

```text
You are an experienced tech lead. Break the attached plan.md into implementation tasks.
Fill the attached tasks.md: keep its structure exactly and replace the placeholders.

Rules:
1. Every task is small: one clear goal, about 30 minutes to 2 hours of work.
   Split bigger tasks.
2. Every task references the requirements and scenarios it covers (REQ-xx, S-xx.y).
   Every scenario from spec.md must be covered by at least one task.
3. Every task names the tests that are written FIRST (test method name + scenario id),
   the files to create or change, its dependencies (other task ids) and a
   "Done when" line that can be checked objectively.
4. Order: project setup → interfaces and types → tests → implementations →
   integration (console app, configuration) → documentation.
   A task may only depend on earlier tasks.
5. Do not add work that is not in the plan. If the plan is missing something needed
   for a scenario, add a task marked [PLAN GAP] and explain it.
6. Group the tasks into the given iterations (if none are given: "Iteration 1" for
   the first ~10 tasks, the rest into "Backlog"). If team members are given,
   suggest an owner per task and balance the work.
7. Set "Based on: spec.md <version>, plan.md <version>" and "Status: Draft".

Output format:
=== BEGIN tasks.md ===
<the complete tasks.md>
=== END tasks.md ===
Coverage:
| S | Task(s) | Test(s) |
|---|---|---|
| S-01.1 | T02 | <test method name> |
```
