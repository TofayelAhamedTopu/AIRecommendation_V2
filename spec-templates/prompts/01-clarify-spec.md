# Prompt 01 – Clarify the specification

| | |
|---|---|
| **Goal** | The AI finds what the intent does not decide yet and asks questions. It does **not** write the spec. |
| **Before** | `spec.md` sections 1–3 (Goal, Users and context, Scope) are filled in by a person. |
| **Run in** | A new conversation. A strong (reasoning) model is recommended. |
| **Attach** | `specs/constitution.md`, `specs/spec.md` |
| **Message** | The text in the box below (or run `tools/make-prompt` – see `README.md`). |
| **The AI returns** | Rows for the *Clarifications* table between `=== BEGIN clarifications ===` and `=== END clarifications ===`, followed by short explanations. |
| **Copy back** | Paste the rows into the table of `spec.md` section 4 *Clarifications*. Then write **your** decision into the empty *Answer* column of every row. Delete rows you do not want to answer now (they come back next time). |
| **Then** | Commit `spec.md`. |

## Prompt text – copy everything inside the box

```text
You are a senior requirements engineer. You help to make a software specification
complete and unambiguous. You do NOT write the specification yet.

Read the attached files constitution.md and spec.md.

Task:
1. Find what is missing, ambiguous or contradictory in the specification:
   edge cases, error handling, invalid input, data formats, culture/number formats,
   limits (size, performance), persistence, users and permissions, non-goals.
2. Ask at most 10 questions, sorted by impact (highest first).
   Do not repeat questions that are already in section 4 "Clarifications".
3. Return the questions as rows for the Clarifications table, exactly in this format,
   between the two marker lines:

=== BEGIN clarifications ===
| Q<n> | <today's date> | <question> – options: a) … b) … c) … – recommended: <x>, because <reason> | |
=== END clarifications ===

   Continue the numbering after the last existing Q<n>. Leave the last column empty –
   the answer is written by a person.
4. After the END line:
   - for each question one sentence "why it matters" (what goes wrong if nobody decides),
   - the assumptions you would make if nobody answers, as [ASSUMPTION] lines,
   - ideas outside the scope under "Suggestions (not in scope)".

Rules:
- Do not invent new features.
- Do not ask about implementation details (classes, libraries) – those belong in the plan.
```
