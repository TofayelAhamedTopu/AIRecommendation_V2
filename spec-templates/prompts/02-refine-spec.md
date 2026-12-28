# Prompt 02 – Refine the specification

| | |
|---|---|
| **Goal** | The AI turns intent + answered clarifications into a precise spec: features, user stories, EARS requirements, Gherkin scenarios (acceptance criteria). |
| **Before** | `spec.md` sections 1–3 are filled in and every question in section 4 has an answer. Sections 5–8 may still contain the template placeholders – that is intended: they show the AI the structure to fill. |
| **Run in** | A new conversation. |
| **Attach** | `specs/constitution.md`, `specs/spec.md` |
| **Message** | The text in the box below (or run `tools/make-prompt`). |
| **The AI returns** | The **complete new `spec.md`** between `=== BEGIN spec.md ===` and `=== END spec.md ===`, followed by a list "Changes compared to the input". |
| **Copy back** | Replace the **whole content** of `specs/spec.md` with the text between the two marker lines (without the marker lines). Do **not** copy the "Changes" list into the file – read it, it tells you what to check. |
| **Then** | Look at the diff (`git diff specs/spec.md`): sections 1–4 must keep their meaning. Commit. |

## Prompt text – copy everything inside the box

```text
You are a senior requirements engineer. Rewrite the attached spec.md into a precise,
testable specification. Keep the section structure of the attached spec.md exactly
(sections 1–8); replace the placeholders in sections 5–8 with real content.

Rules:
1. Sections 1–3 (Goal, Users and context, Scope) are the intent, written by a person.
   Keep their meaning. You may fix language, but do not add or remove scope.
2. Keep section 4 (Clarifications) unchanged. Every answer there must be reflected
   in the requirements.
3. Section 5: features (F-01, F-02 …) group the user stories. User stories:
   "As a <role>, I want <capability>, so that <benefit>." IDs US-01, US-02 …,
   each linked to one feature.
4. Section 6: requirements, one sentence each, using an EARS pattern:
   - Ubiquitous:   The <system> shall <response>.
   - Event:        When <trigger>, the <system> shall <response>.
   - State:        While <state>, the <system> shall <response>.
   - Unwanted:     If <condition>, then the <system> shall <response>.
   - Optional:     Where <feature>, the <system> shall <response>.
   IDs REQ-01, REQ-02 …; each linked to a user story; priority Must/Should/Could.
   Every feature needs at least one "If … then" requirement for invalid input or errors.
5. Section 7 "Scenarios (Gherkin) – Acceptance Criteria": scenarios in Gherkin
   are the acceptance criteria of the requirements. IDs S-<req>.<n> (S = scenario, e.g. S-04.1), with
   CONCRETE values (numbers, strings, files) – not "a valid input". One "Feature:" per
   feature with the user story as description, one "Rule:" per requirement, one
   "Scenario:" per scenario (or "Scenario Outline:" with "Examples:" for several data rows),
   tags @F-xx @REQ-xx @S-xx.y. Every requirement has at least one scenario.
6. Section 8: everything not decided by the intent or the clarifications is marked
   [QUESTION] or [ASSUMPTION]. Ideas outside the scope are marked [SUGGESTION].
   Do not decide such points yourself.
7. No implementation details (class names, libraries, frameworks) – except where the
   constitution requires them.
8. Keep existing IDs stable. New items get new IDs.
9. Set "Status: Draft" and increase the version number.

Output format:
=== BEGIN spec.md ===
<the complete new spec.md>
=== END spec.md ===
Changes compared to the input:
- <one line per change>
```
