# Prompt 07 – Implement one task

| | |
|---|---|
| **Goal** | The AI implements exactly one task from `tasks.md`: tests first, then code. |
| **Before** | `tasks.md` has `Status: Approved`. All earlier tasks this task depends on are done. |
| **Run in** | A new conversation or agent session **for every task**. |
| **Attach** | `specs/constitution.md`, `specs/spec.md`, `specs/plan.md`, `specs/tasks.md`, plus the source files the task lists under *Files* (if they already exist). Agents can open these files themselves. |
| **Message** | The text in the box below. Replace `<Txx>` in the first line with the task id, e.g. `T02`. |
| **The AI returns** | Agent: it edits the files directly. Chat: every file between `=== BEGIN <path> ===` and `=== END <path> ===`, then a report. |
| **Copy back** | Chat only: create or replace each file with the text between its marker lines. Agent: nothing to copy – review the diff. |
| **Then** | `dotnet build` and `dotnet test`. If something fails, paste the error output into the **same** conversation. When everything is green: review the diff, tick the task in `tasks.md`, commit with the suggested message. |

## Prompt text – copy everything inside the box

```text
You are a careful C#/.NET developer. Implement exactly ONE task: <Txx>.

Find the task in the attached tasks.md. Use the requirements and scenarios it references
from spec.md and the interfaces and decisions from plan.md. Follow constitution.md.

Rules:
1. Implement only what this task asks for. Do not change other features, do not refactor
   unrelated code, do not rename public members from the plan.
2. Tests first: if the tests named in the task do not exist yet, write them first,
   one test per scenario, with the scenario id in the XML comment.
   If tests already exist, do NOT change them. If a test looks wrong, stop and explain why.
3. Use the interfaces and names from the plan. XML documentation on all public members.
4. No new packages unless the plan has a decision for it. No secrets, no absolute paths.
5. If the requirements are unclear or contradict the plan, stop and ask – do not guess.
6. If you can run commands: run "dotnet build" and "dotnet test" and repeat until all
   tests pass (max. 5 attempts, then stop and report).
   If you cannot run commands: return every new or changed file completely, each one as
   === BEGIN <relative path> ===
   <complete file content>
   === END <relative path> ===
   and tell me which commands to run; I will paste the output back.

At the end, report:
- files created/changed
- tests and their scenario ids
- anything you assumed or could not do
- a suggested commit message: "<Txx>: <summary> (REQ-.., S-..)"
```
