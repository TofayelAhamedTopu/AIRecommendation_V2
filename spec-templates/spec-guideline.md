# Software Specification Guideline – how to write `spec.md`

This guideline explains how to build a software specification that people and LLMs can both read. It follows the `specs/spec.md` template section by section (§1–§8). The running example is **DataInsight**, a library for descriptive statistics.

---

## 0. The requirements model

Every spec is built from a small set of entities. Each one has an ID, and each level breaks down into one or more items of the next level (1 : n).

| Level | Answers | Form | ID | Where | Quality rule |
|---|---|---|---|---|---|
| Epic / Vision | Why does it exist? | 2–5 sentences | `E-xx` | spec.md §1 | Problem, not solution |
| Feature | Which capability? | Name + 1–2 sentences | `F-xx` | §5, `Feature:` | Releasable |
| User story | Who, what, why? | As a … I want … so that … | `US-xx` | §5, description | INVEST |
| Requirement | How exactly? | One EARS sentence | `REQ-xx` | §6, `Rule:` | Atomic, testable |
| Scenario | Which example? | Given / When / Then | `S-xx.y` | §7, `Scenario:` | Concrete values |
| Test | Does the code do it? | MSTest method | `S-xx.y` | `*.Tests` | Fails without the code |
| Task | Which step? | Task card | `Txx` | tasks.md | ≤ 2 h, done when tests are green |

```
Epic E-xx ─1:n─► Feature F-xx ─1:n─► User story US-xx ─1:n─► Requirement REQ-xx ─1:n─► Scenario S-xx.y ─1:1─► Test
```

**Rules**
- Every entity has an ID.
- Every requirement has at least one scenario.
- The scenario ID is the test ID.
- A task is work, not behaviour. It belongs in `tasks.md`, not in the spec.

---

## Template structure of `specs/spec.md`

| Section | Content | Written by |
|---|---|---|
| §1 Goal | Why the system exists: the epic, 2–5 sentences | You |
| §2 Users and context | Who uses it and where the data comes from | You |
| §3 Scope | In scope and non-goals | You |
| §4 Clarifications | Questions `Q-xx` and assumptions `A-xx`, with your decisions | AI asks, you decide |
| §5 Features & user stories | `F-xx` with `US-xx`: As a … I want … so that … | AI |
| §6 Requirements (EARS) | `REQ-xx`: one EARS sentence each | AI |
| §7 Scenarios | `S-xx.y` in Gherkin: Given / When / Then | AI |
| §8 Open issues / questions | `Q-xx` still to be decided | AI asks, you decide |

---

## 1. Goal

**Template:** `E-xx` + name, then 2–5 sentences covering problem, vision and success.
**Rule:** Name the problem, not the solution.
**Links:** 1 epic : n features.

```markdown
## 1. Goal
E-01 DataInsight – descriptive statistics

Problem: Analysts describe measurement series by hand in spreadsheets.
This is slow, error-prone and hard to repeat.

Vision: Analysts get sum, average, median and variance of a series in one
step, keep their results across restarts and load series from CSV files.

Success: one call returns all four values.
```

---

## 2. Users and context

**Template:** `U-xx` role: what they do, one line.
**Rule:** Name real roles, never "the user". Say who is *not* a user.
**Links:** The role becomes the "As a …" in user stories.

```markdown
## 2. Users
- U-01 Data analyst: collects measurement series and needs their statistics.
  Works in spreadsheets today.
- U-02 Developer: calls the calculator library from own C# code.

Not a user: end customers of the analyst.
```

---

## 3. Scope

**Template:** an *In scope* list and an *Out of scope (non-goals)* list.
**Rule:** Non-goals stop scope creep.
**Links:** Each in-scope item maps to a feature in §5.

```markdown
## 3. Scope
In scope:
- Sum, average, median and variance of one series (F-01)
- Save and load results (F-01)
- Import a series from CSV (F-02)

Out of scope (non-goals):
- Charts and visualisation
- Export to Excel
- Statistics across several series
```

---

## 4. Clarifications

**Template:** `Q-xx` + answer + target requirement.
**Rule:** Answer the questions before writing §6. The AI asks, you decide. Never accept invented requirements.
**Links:** Each answer becomes a `REQ` in §6.

```markdown
## 4. Clarifications
- Q-01: What happens with an empty series?
  A: Throw ArgumentException. → REQ-03
- Q-02: Median of an even count?
  A: Mean of the two middle values. → REQ-04
- Q-03: Does a second Train call reset data?
  A: No, it adds the values. → REQ-02
```

---

## 5. Features and user stories

### Features

**Template:** `F-xx` + name + 1–2 sentences + list of stories.
**Rule:** One feature is one releasable capability.
**Links:** 1 feature : n stories. Each feature becomes one `Feature:` in §7.

### User stories

**Template:** `As a <role>, I want <capability>, so that <benefit>.`
**Rule:** Follow INVEST: Independent, Negotiable, Valuable, Estimable, Small, Testable. A story expresses value and is deliberately not precise; it starts a conversation.
**Links:** 1 story : n requirements.

```markdown
## 5. Features and user stories

### F-01 Descriptive statistics
Computes sum, average, median and variance of a measurement series and keeps the result.

- US-01: As a data analyst, I want sum, average, median and variance of a series,
  so that I can describe my measurements without a spreadsheet.
- US-02: As a data analyst, I want to save and load my results,
  so that they survive a restart and I do not have to train again.

### F-02 CSV import
Loads a series from a CSV file, so values need not be typed in.

- US-03: As a data analyst, I want to load a series from a CSV file,
  so that I need not retype values.
```

**Bad and good stories**

| Bad | Why | Good |
|---|---|---|
| As a user, I want a database. | A solution, no benefit | As a data analyst, I want my results to survive a restart, so that I do not have to train again. |
| As a developer, I want the code to be clean. | No user value | Put it in `constitution.md`, not in a story. |
| As a user, I want statistics, CSV import, charts and export. | Too big, it is a feature | Split into US-01 statistics, US-02 save/load, US-03 CSV import; charts and export are non-goals. |

**Splitting:** split by capability, not by layer (UI / logic / DB). Each story must be valuable and testable on its own.

---

## 6. Requirements (EARS)

A requirement makes one aspect of a story precise. Write each one as a single EARS sentence (Easy Approach to Requirements Syntax):

`While <precondition>, when <trigger>, the <system> shall <response>.`

- One requirement = one sentence. "shall" = mandatory.
- Fixed keywords (While, When, If … then, Where) make requirements easy to spot and check.
- The trigger becomes the Gherkin `When` step; the "shall" response becomes the `Then` step.

### The five EARS patterns

| Pattern | Template | Example |
|---|---|---|
| Ubiquitous | The `<system>` shall `<response>`. | The calculator shall compute the arithmetic mean of a series. |
| Event-driven | When `<trigger>`, the `<system>` shall … | When Save(path) is called, the calculator shall write the current result as JSON to path. |
| State-driven | While `<state>`, the `<system>` shall … | While no data has been trained, the calculator shall return a result with Count = 0. |
| Unwanted | If `<condition>`, then the `<system>` shall … | If the input series is empty, then the calculator shall throw ArgumentException naming the parameter. |
| Optional | Where `<feature>`, the `<system>` shall … | Where CsvCulture is configured, the CSV reader shall parse numbers with that culture. |

### From vague to EARS

| Vague | EARS | Pattern |
|---|---|---|
| The app handles empty data. | If the series passed to Train is empty, then the calculator shall throw an ArgumentException that names the parameter. | Unwanted |
| Results can be stored. | When Save(path) is called, the calculator shall write the current result as JSON to path, overwriting an existing file. | Event |
| Training can be repeated. | When Train is called again, the calculator shall add the new values to the values trained before. | Event |

**Template:** `REQ-xx (story, pattern): one EARS sentence`
**Rules:** Atomic, testable, uses "shall". Include at least one error case ("If … then") per feature. No class designs; those belong in `plan.md`.
**Links:** 1 REQ : ≥ 1 scenario. Each requirement becomes a `Rule:` in §7.

```markdown
## 6. Requirements (EARS)

### F-01 Descriptive statistics
- REQ-02 (US-01, event): When Train is called again, the calculator shall add
  the new values to the values trained before.
- REQ-03 (US-01, unwanted): If the series passed to Train is empty, then the
  calculator shall throw an ArgumentException naming the parameter.
- REQ-04 (US-01, ubiquitous): The calculator shall return the median as the
  middle value (odd count) or the mean of the two middle values (even count).
```

---

## 7. Scenarios (Gherkin)

A requirement is abstract; a scenario is a concrete example. Examples find misunderstandings that abstract sentences hide, for people and for LLMs. (What is the "middle value" of 3, 5, 7, 9? 5, 7 or 6?)

### Gherkin keywords

| Keyword | Meaning | Model level |
|---|---|---|
| `Feature:` | A capability, with the user story as free-text description | Feature + story |
| `Rule:` | One business rule the feature must follow | Requirement `REQ-xx` |
| `Background:` | Given steps shared by all scenarios | – |
| `Scenario:` | One concrete example | Scenario `S-xx.y` |
| `Scenario Outline:` + `Examples:` | Same example, several data rows | One scenario, many rows |
| `Given / When / Then / And / But` | Context / action / outcome / more | – |
| `@tag` | Labels for traceability and filtering | `@F-01 @REQ-04 @S-04.1` |

- **Given:** the context, what is true before.
- **When:** one action, the trigger.
- **Then:** the observable outcome.
- One file = one feature. Tags are inherited: `@S-04.1` also gets `@REQ-04` and `@F-01`.

**Template:** Given / When / Then under its `Rule:`.
**Rules:** Concrete values, one `When`.
**Links:** `S-04.2` = second example of `REQ-04`.

```gherkin
## 7. Scenarios

@F-01
Feature: F-01 Descriptive statistics
  US-01: As a data analyst, I want sum, average, median and variance,
  so that I can describe my measurements.

  Background:
    Given a new statistics calculator

  @REQ-03
  Rule: REQ-03 – If the series is empty, then throw ArgumentException

    @S-03.1
    Scenario: S-03.1 Empty series is rejected
      When the calculator is trained with an empty series
      Then an ArgumentException is thrown
      And the exception names the parameter "data"
      But the trained values are unchanged

  @REQ-04
  Rule: REQ-04 – The median is the middle value (odd)
    or the mean of the two middle values (even)

    @S-04.1
    Scenario Outline: S-04.1 Median of a series
      When the calculator is trained with <series>
      Then the median is <median>

      Examples: odd count
        | series         | median |
        | 3, 3, 5, 9, 11 | 5      |
        | 7              | 7      |

      Examples: even count
        | series     | median |
        | 3, 5, 7, 9 | 6      |
        | 1, 2       | 1.5    |
```

Use a **doc string** (`"""`) when a step needs multi-line input, for example the content of a CSV file.

### Rules for good scenarios

1. Concrete values, never "a valid input" or "the correct result".
2. One behaviour per scenario; one `When` per scenario.
3. Business language, not code: "trained with 3", not `Train(new[]{3})`.
4. Floating point with a tolerance: "0.3333 (± 0.0001)".
5. Every REQ has at least one scenario; every "If … then" has its own.
6. Use a `Scenario Outline` for the same behaviour with different data.

**Bad vs good**

```gherkin
# Bad: no values, two Whens, "correct" and "ok" cannot fail
Scenario: Statistics work
  Given valid input
  When the user calculates and saves the result
  Then the result is correct
  And the file is ok

# Good: concrete values, one When, a tolerance
Scenario: S-01.1 Average of a series
  Given a new statistics calculator
  When it is trained with 1, 2, 4
  Then the average is 2.3333 (± 0.0001)
```

### Edge cases to cover

| Case | Question to answer |
|---|---|
| Empty | 0 values: exception? |
| One value | Median = value, sample variance = 0 |
| Even count | Median = mean of the two middle values |
| Exactly at the limit | Is the boundary value allowed? Write it down. |
| Big input | 1,000,000 values: performance NFR |
| Invalid input | "abc", NaN, ∞: needs an "If … then" rule |

---

## 8. Open issues / questions

List every question that is not yet decided, with its ID and the feature it affects. The AI may raise them; you decide. Move answered questions to §4 and turn the answer into a requirement.

```markdown
## 8. Open issues / questions
- Q-04: CSV separator ',' or ';'? (F-02)
```

---

## From scenario to test and traceability

Each scenario becomes exactly one test, written first, so it fails without the code.

| Gherkin | MSTest | Example |
|---|---|---|
| `Feature: F-01` | Test class | `DescriptiveStatisticsTests` |
| `Scenario: S-xx.y` | `[TestMethod]` | `Train_Twice_AddsValues` |
| Examples row | `[DataRow(…)]` | `[DataRow(new double[]{1,2}, 1.5)]` |
| `@REQ-04` tag | `[TestCategory("REQ-04")]` | `--filter TestCategory=REQ-04` |
| Given | Arrange | `var calc = new …(); calc.Train(…)` |
| When | Act | `calc.Train(new[] { 3.0 })` |
| Then / And / But | Assert | `Assert.AreEqual(3, r.Count)` |

```csharp
/// <summary>S-04.1 – median of a series (REQ-04, F-01).</summary>
[TestMethod]
[TestCategory("F-01"), TestCategory("REQ-04")]
[DataRow(new double[] { 3, 3, 5, 9, 11 }, 5.0)]  // odd count
[DataRow(new double[] { 3, 5, 7, 9 }, 6.0)]      // even count
public void Median_Series_ReturnsMiddleValue(double[] series, double expected)
{
    var calc = new DescriptiveStatisticsCalculator();
    calc.Train(series);
    Assert.AreEqual(expected, calc.GetResult().Median, 1e-9);
}
```

IDs link the whole chain in both directions (requirement → code, code → requirement):

```bash
dotnet test --filter TestCategory=REQ-04      # run all tests of one requirement
git log --oneline --grep REQ-04               # find all commits for one requirement
```

Keep a traceability matrix (REQ → scenario → component → task → test). A requirement without a task or test is a gap: fix `tasks.md` before anybody writes code.

---

## Checklist before you hand in `spec.md`

- [ ] §1–§3 written by you; §4 questions answered before §6
- [ ] 2–3 features `F-xx`, 3–5 user stories `US-xx`
- [ ] ≥ 8 EARS requirements using ≥ 4 patterns, ≥ 2 of them "If … then"
- [ ] ≥ 12 Gherkin scenarios, ≥ 1 `Scenario Outline`
- [ ] One `Feature:` per feature with the user story as description; one `Rule:` per requirement
- [ ] Tags `@F-xx @REQ-xx @S-xx.y` on every feature, rule and scenario
- [ ] Non-goals (§3) and open questions (§8) filled in
- [ ] No vague "should", no "correct"/"ok" in `Then`, no class designs in the spec
- [ ] Every AI suggestion traced to your intent; nothing invented accepted

---

## References

- A. Mavin, P. Wilkinson, A. Harwood, M. Novak – *Easy Approach to Requirements Syntax (EARS)*, IEEE RE 2009
- ISO/IEC/IEEE 29148:2018 – Requirements engineering
- Cucumber – Gherkin reference, cucumber.io/docs/gherkin/reference
- M. Cohn – *User Stories Applied*, Addison-Wesley, 2004
