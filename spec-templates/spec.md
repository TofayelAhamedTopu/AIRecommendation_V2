# Specification – <Feature or project name>

Status: Draft | Reviewed | Approved · Version: 0.1 · Last update: YYYY-MM-DD

<!-- Sections 1–3 are the intent and are written by a person. AI tools may suggest changes but must not replace them. -->

## 1. Goal
<What problem is solved and why? 3–5 sentences in plain language.>

## 2. Users and context
<Who uses it? In which situation? What do they have before / need after?>

## 3. Scope
**In scope:**
- …

**Non-goals (explicitly not done):**
- …

## 4. Clarifications
<!-- Q/A history from prompt 01. Answers are decisions made by a person. Keep old entries. -->
| # | Date | Question | Answer (decision) |
|---|---|---|---|
| Q1 | YYYY-MM-DD | … | … |

## 5. Features and user stories
| Feature | Description | User stories |
|---|---|---|
| F-01 <name> | <capability in 1–2 sentences> | US-01, US-02 |

- **US-01** (F-01) As a <role>, I want <capability>, so that <benefit>.
- **US-02** (F-01) As a <role>, I want <capability>, so that <benefit>.

## 6. Requirements (EARS)
<!-- Patterns: The <system> shall … | When <trigger>, the <system> shall … | While <state>, … |
     If <condition>, then the <system> shall … | Where <feature>, … -->
| ID | Story | Requirement | Priority |
|---|---|---|---|
| REQ-01 | US-01 | The <system> shall … | Must |
| REQ-02 | US-01 | If <condition>, then the <system> shall … | Must |

### Non-functional requirements
| ID | Requirement |
|---|---|
| NFR-01 | … (performance, culture/localisation, security, usability …) |

## 7. Scenarios (Gherkin) – Acceptance Criteria
<!-- One Feature per F-xx (user story as description), one Rule per REQ-xx, one Scenario per S-xx.y.
     Concrete values only. Scenario Outline for the same behaviour with several data rows. -->
```gherkin
@F-01
Feature: F-01 <name>
  US-01: As a <role>, I want <capability>, so that <benefit>.

  @REQ-01
  Rule: REQ-01 – <requirement in short>

    @S-01.1
    Scenario: S-01.1 <short name>
      Given <context with concrete values>
      When <action>
      Then <expected outcome with concrete values>

  @REQ-02
  Rule: REQ-02 – <requirement in short>

    @S-02.1
    Scenario Outline: S-02.1 <short name>
      Given <context with <param>>
      When <action>
      Then <outcome> is <expected>

      Examples:
        | param | expected |
        | …     | …        |
```

## 8. Open points
<!-- Markers:
     [QUESTION]   not decided yet – must be answered before planning if the impact is high
     [ASSUMPTION] decided without confirmation – accept on purpose or turn into a question
     [SUGGESTION] idea that is NOT part of the scope until it is accepted -->
- [QUESTION] …
- [ASSUMPTION] …
