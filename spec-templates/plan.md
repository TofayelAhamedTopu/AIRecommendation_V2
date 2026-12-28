# Plan – <Feature or project name>

Based on: spec.md version <x.y> · Status: Draft | Reviewed | Approved · Last update: YYYY-MM-DD

## 1. Overview
<2–5 sentences: how the solution works. One diagram (Mermaid or image) is recommended.>

```mermaid
flowchart LR
    App[Console App] --> Core[Core library]
    Core --> Store[(JSON file)]
```

## 2. Solution structure
```
<Solution>.slnx
├── <Project>/            – …
├── <Project>.Tests/      – MSTest
└── Documentation/
```

## 3. Components
| Component | Responsibility | Requirements |
|---|---|---|
| `<ClassOrInterface>` | … | REQ-01, REQ-02 |

## 4. Interfaces (signatures only, no implementation)
```csharp
/// <summary>…(REQ-01)</summary>
public interface IExample
{
    /// <summary>…</summary>
    Result DoSomething(Input input);
}
```

## 5. Data and configuration
<File formats, JSON examples, appsettings keys, environment variables.>

## 6. Decisions
| ID | Decision | Alternatives considered | Reason |
|---|---|---|---|
| D-01 | … | … | … |

## 7. Requirement coverage
| Requirement | Component(s) | How it is tested |
|---|---|---|
| REQ-01 | … | Unit tests S-01.1–01.3 |

## 8. Test strategy
<Unit tests per scenario, test data location (committed!), edge cases, what is not tested and why.>

## 9. Risks
| Risk | Impact | Mitigation |
|---|---|---|
| … | … | … |

## 10. Spec issues
<!-- Filled by the AI if the spec cannot be implemented as written. Fix the SPEC, then re-run the plan. -->
- none
