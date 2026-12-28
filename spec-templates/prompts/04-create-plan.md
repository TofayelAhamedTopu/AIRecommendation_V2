# Prompt 04 – Create the plan from the specification

| | |
|---|---|
| **Goal** | The AI designs *how* the spec will be built: structure, components, interfaces, decisions, coverage. |
| **Before** | `spec.md` has `Status: Reviewed`. `plan.md` is still the template copied from `spec-templates/` – it shows the AI the structure to fill. |
| **Run in** | A new conversation. A strong (reasoning) model is recommended. |
| **Attach** | `specs/constitution.md`, `specs/spec.md`, `specs/plan.md` (brownfield projects: also a short description or file listing of the existing code) |
| **Message** | The text in the box below (or run `tools/make-prompt`). |
| **The AI returns** | The **complete `plan.md`** between `=== BEGIN plan.md ===` and `=== END plan.md ===`, followed by "Decisions to double-check". |
| **Copy back** | Replace the whole content of `specs/plan.md` with the text between the marker lines. Read the "Decisions to double-check" – do not copy them into the file. |
| **Then** | Check the plan checklist in `README.md`. If section 10 *Spec issues* is not empty: fix `spec.md` first, then run this prompt again. Set `Status: Approved`, commit. |

## Prompt text – copy everything inside the box

```text
You are a senior software architect for C#/.NET. Create a technical plan for the
attached spec.md. Fill the attached plan.md: keep its section structure exactly
(sections 1–10) and replace all placeholders with real content.

Rules:
1. Follow every rule in constitution.md. If a rule makes a requirement impossible,
   say so in section 10 "Spec issues".
2. Do not change, add or remove requirements. The specification is the source of truth.
   If something in the spec is unclear or not implementable, list it in section 10
   and make the smallest reasonable assumption, marked [ASSUMPTION].
3. Keep it as simple as possible for the requirements (no extra layers, patterns,
   services or packages that no requirement needs). Every new package needs a decision D-xx.
4. Section 4: C# interfaces and important public types as SIGNATURES with XML
   comments that reference the REQ ids. No method bodies.
5. Section 6: every important decision with at least one alternative and the reason.
6. Section 7: every REQ and NFR must appear in the coverage table.
7. Section 8: how each scenario (S-xx.y) will be tested, where test data lives
   (committed in the repository) and which edge cases matter.
8. Use the project structure defined in constitution.md.
9. Set "Based on: spec.md version <version>" and "Status: Draft".

Output format:
=== BEGIN plan.md ===
<the complete plan.md>
=== END plan.md ===
Decisions to double-check:
- <the 3 decisions with the largest impact, one line each>
```
