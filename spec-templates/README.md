# Spec-driven development templates

Templates and prompts for specification-driven development with any AI model (web chat, IDE assistant or coding
agent). Copy this folder into a repository as `specs/`.

| File | Purpose |
|---|---|
| `constitution.md` | Rules that are always true for the project (written once, changed rarely) |
| `spec.md` | WHAT and WHY – intent, clarifications, requirements, scenarios (acceptance criteria) |
| `plan.md` | HOW – structure, components, interfaces, decisions, coverage |
| `tasks.md` | Steps – small, testable tasks linked to requirements and scenarios |
| `prompts/01-clarify-spec.md` | The AI asks the questions the spec does not answer yet |
| `prompts/02-refine-spec.md` | The AI rewrites the spec into the template (EARS requirements + Gherkin scenarios – acceptance criteria) |
| `prompts/03-review-spec.md` | The AI reviews the spec quality |
| `prompts/04-create-plan.md` | The AI creates the plan from constitution + spec |
| `prompts/05-create-tasks.md` | The AI creates tasks from spec + plan |
| `prompts/06-check-consistency.md` | The AI checks spec ↔ plan ↔ tasks ↔ tests coverage |
| `prompts/07-implement-task.md` | The AI implements exactly one task |
| `tools/make-prompt.ps1`, `tools/make-prompt.sh` | Build the message for a step (prompt text + files) and copy it to the clipboard |

## IDs

`F-xx` feature · `US-xx` user story · `REQ-xx` requirement · `NFR-xx` non-functional requirement · `S-xx.y` scenario *y* of
requirement *xx* (acceptance criterion in Gherkin) · `D-xx` decision · `Txx` task · `Cxx` constitution rule.

Model: Feature → User story → Requirement → Scenario → Test; a task implements one or more scenarios.

Traceability chain: `F-xx` → `US-xx` → `REQ-xx` → `S-xx.y` → component (plan) → `Txx` → test → commit.

## Workflow

The work goes through four phases. Each phase ends with a review and a commit before the next phase starts.
**Who** says who does the step: a person, or the AI using the named prompt from `prompts/`.

### Phase 1 – Specify (result: `spec.md`)

| Step | Who | What happens | Result |
|---|---|---|---|
| 1.1 | Person | Write the intent: sections 1–3 of `spec.md` (*Goal*, *Users and context*, *Scope*) | Draft intent |
| 1.2 | AI – prompt `01-clarify-spec` | Reads the intent and asks the questions it does not answer yet (edge cases, errors, formats …) | List of questions |
| 1.3 | Person | Decides each question and writes the answer into section 4 of `spec.md` (*Clarifications*) | Answered clarifications |
| 1.4 | AI – prompt `02-refine-spec` | Rewrites `spec.md` into the template: user stories, EARS requirements, Gherkin scenarios (acceptance criteria) | Complete `spec.md` |
| 1.5 | AI – prompt `03-review-spec` | Reviews the spec (ambiguity, missing cases, testability) – does not rewrite it | Findings in `reviews/` |
| 1.6 | Person | Accepts or rejects each finding, updates `spec.md`; repeats 1.2–1.5 if important questions remain | Status *Reviewed* → **commit** |

### Phase 2 – Plan (result: `plan.md`)

| Step | Who | What happens | Result |
|---|---|---|---|
| 2.1 | AI – prompt `04-create-plan` | Creates the technical plan from `constitution.md` and `spec.md` | Draft `plan.md` |
| 2.2 | Person | Checks the plan with the checklist below; spec problems are fixed in `spec.md` first | Status *Approved* → **commit** |

### Phase 3 – Tasks (result: `tasks.md`)

| Step | Who | What happens | Result |
|---|---|---|---|
| 3.1 | AI – prompt `05-create-tasks` | Breaks the plan into small tasks, each linked to requirements and scenarios | Draft `tasks.md` |
| 3.2 | AI – prompt `06-check-consistency` | Checks that every requirement and scenario has a task and a test | Findings in `reviews/` |
| 3.3 | Person | Fixes the gaps and checks the tasks with the checklist below | Status *Approved* → **commit** |

### Phase 4 – Implement (result: code and tests)

| Step | Who | What happens | Result |
|---|---|---|---|
| 4.1 | AI – prompt `07-implement-task` | Implements **one** task in a new conversation: tests first, then code, until all tests pass | Code + tests |
| 4.2 | Person | Reviews the diff with the checklist below, marks the task as done | **Commit** per task |

Repeat phase 4 for every task. When the required behaviour changes, go back to phase 1 and update `spec.md` first.

```
Phase 1  Specify    intent → 01 clarify → answer questions → 02 refine → 03 review → commit spec.md
Phase 2  Plan       04 create plan → check → commit plan.md
Phase 3  Tasks      05 create tasks → 06 check consistency → fix gaps → commit tasks.md
Phase 4  Implement  07 implement one task → review → commit   (repeat per task)
```

Rules:

1. **Files are the memory, not the chat.** Every result goes into a file and is committed.
2. **One step = one fresh conversation**, with only the files the step needs.
3. **Ask before writing.** Open points are marked `[QUESTION]`, `[ASSUMPTION]` or `[SUGGESTION]` – never decided
   silently.
4. **Review after each step** with the checklist below, then commit.
5. **Changes flow top-down.** Behaviour changes go into `spec.md` first, then into plan and tasks.
6. **Second opinion.** Reviews (03, 06) work best with a different model or at least a fresh conversation.

## How to run an AI step with any model

Every prompt file in `prompts/` has the same layout:

| Part of the prompt file | What it is | What you do with it |
|---|---|---|
| Table at the top (*Goal, Before, Run in, Attach, Message, The AI returns, Copy back, Then*) | Instructions **for you** | Read it – never send it to the AI |
| Box under "Prompt text" | The prompt **for the AI** | Send it as the message |

Every AI answer puts the result between two marker lines, e.g. `=== BEGIN spec.md ===` … `=== END spec.md ===`.
**Only the text between the markers goes into the file.** Everything after the END line is information for you.

```mermaid
flowchart LR
    A["1 · Open a NEW conversation"] --> B["2 · Send ONE message:<br/>prompt text + the files<br/>listed under Attach"]
    B --> C["3 · AI answers:<br/>=== BEGIN file ===<br/>result<br/>=== END file ===<br/>+ notes for you"]
    C --> D["4 · Copy only the text<br/>between the markers<br/>into the file named<br/>under Copy back"]
    D --> E["5 · Review: git diff<br/>+ checklist"]
    E --> F["6 · git commit"]
```

**Three ways to send step 2 – pick the one that fits your tool:**

| Your tool | How to send the prompt and the files |
|---|---|
| **Any web chat** (ChatGPT, Claude, Gemini, local UI) – recommended | Run `tools/make-prompt.ps1 <step>` (Windows) or `tools/make-prompt.sh <step>` (Mac/Linux). It puts the prompt text **and** all files of the *Attach* row – each wrapped in `<file name="…"> … </file>` – into the clipboard. Paste (Ctrl+V / Cmd+V) into the new chat and send. Nothing else to attach. |
| **Web chat, by hand** | Copy the text in the prompt box and paste it. Then attach (upload) the files listed under *Attach*, or paste each file below the prompt as `<file name="specs/spec.md">` … content … `</file>`. Send. |
| **IDE chat** (e.g. Copilot chat) | Add the files of the *Attach* row as context (drag & drop, `#file`, "Add context"), paste the prompt text, send. |
| **Coding agent** (Copilot agent mode, Claude Code, Codex CLI …) | Send one sentence: *"Read specs/prompts/02-refine-spec.md. Follow the prompt text in it, using the files listed under Attach. Write the result into the file named under Copy back."* Then review the diff. |

`make-prompt` examples (run from the repository root):

```text
./specs/tools/make-prompt.ps1 01                    # clarify: constitution.md + spec.md
./specs/tools/make-prompt.ps1 04                    # plan:    constitution.md + spec.md + plan.md
./specs/tools/make-prompt.ps1 07 T02                # implement task T02: all four spec files
./specs/tools/make-prompt.ps1 07 T03 src/App/Converter.cs   # … plus an existing source file
```

The script also saves the message to `tools/last-prompt.txt` (add it to `.gitignore`).

If Windows says *"running scripts is disabled on this system"*, either run it once with
`powershell -ExecutionPolicy Bypass -File ./specs/tools/make-prompt.ps1 01`, or allow local scripts for your user
(one time): `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`. A downloaded copy may also need
`Unblock-File ./specs/tools/make-prompt.ps1`. The script works in Windows PowerShell 5.1 and PowerShell 7.

| Step | Prompt | Files sent | Result goes into |
|---|---|---|---|
| Clarify | `01` | constitution.md, spec.md | rows of `spec.md` §4 *Clarifications* (you add the answers) |
| Refine | `02` | constitution.md, spec.md | the whole `spec.md` |
| Review | `03` | constitution.md, spec.md | new file `reviews/spec-review.md` (you add the decisions) |
| Plan | `04` | constitution.md, spec.md, plan.md | the whole `plan.md` |
| Tasks | `05` | spec.md, plan.md, tasks.md | the whole `tasks.md` |
| Consistency | `06` | constitution.md, spec.md, plan.md, tasks.md | new file `reviews/consistency.md` |
| Implement | `07 Txx` | constitution.md, spec.md, plan.md, tasks.md (+ source files) | code and test files |

## Review checklists

**Spec** – before planning

- [ ] Goal, users, scope and non-goals were written by a person and still match the intent.
- [ ] Every requirement has an ID, follows an EARS pattern and has at least one scenario with concrete values.
- [ ] At least one "If … then" (unwanted behaviour) requirement per feature.
- [ ] No high-impact `[QUESTION]` is open; remaining `[ASSUMPTION]`s are accepted on purpose.
- [ ] No implementation details (classes, libraries) in the spec.

**Plan** – before creating tasks

- [ ] Every REQ and NFR appears in the coverage table.
- [ ] Every decision has a reason and at least one alternative.
- [ ] The plan follows the constitution.
- [ ] Nothing that no requirement needs; no new dependency without a decision.

**Tasks** – before implementing

- [ ] Every scenario is covered by a test in some task; every task references at least one REQ/scenario.
- [ ] No task is bigger than about 2 hours; every task has an objective *done when*.
- [ ] Order makes sense: interfaces and tests before implementations.

**Each task** – before commit

- [ ] Build without warnings, all tests green, no test changed just to make it pass.
- [ ] The diff contains only what the task asks for.
- [ ] Commit message starts with the task id: `T05: implement median (REQ-04, S-04.1, S-04.2)`.

## Suggested layout

```
specs/
├── constitution.md
├── spec.md
├── plan.md
├── tasks.md
├── prompts/
└── reviews/          ← results of prompts 03 and 06, each finding marked accepted / rejected + reason
```
