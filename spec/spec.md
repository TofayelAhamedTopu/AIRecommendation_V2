# Specification – AI Recommendation Agent v2

Status: Draft · Version: 0.1 · Last update: 2026-12-28

> Sections 1–3 are an AI draft based on last year's project. The team must check them and rewrite them where they do not match its intent.

## 1. Goal
E-01 One assistant for movies, IT support and documents.

People find it hard to get a fitting answer when they do not know exact titles or keywords. The assistant lets them ask in plain language and answers only from its own data. It succeeds when the answers are relevant, fast and never made up, and when the examiner can run it.

## 2. Users and context
- U-01 Movie viewer: wants a film suggestion or a fact about a film.
- U-02 Person with an IT problem: wants steps to solve it.
- U-03 Document reader: asks questions about a PDF, DOCX or TXT file.
- U-04 Operator (team member or examiner): installs the system, imports data and runs it.

Data: `movies.csv`, `support_questions.csv` and a documents folder.

## 3. Scope
**In scope:** movie recommendations and facts, IT support answers, document answers, greeting, chat history, data statistics, console chat, web UI, data import.

**Non-goals:** user accounts, personal profiles, streaming or buying films, live web search, languages other than English for questions.

## 4. Clarifications
| # | Date | Question | Answer (decision) |
|---|---|---|---|
| Q1 | 2026-12-28 | New project or last year's? | Last year's project, now with spec-driven development. |
| Q2 | 2026-12-28 | What is Jev used for? | Re-ranking the search results. |
| Q3 | 2026-12-28 | Which parts are kept? | All: movies, IT support and documents. |
| Q4 | 2026-12-28 | Which database? | SQL Server locally first, then the professor's Azure server. |

## 5. Features and user stories
| Feature | Description | User stories |
|---|---|---|
| F-01 Movies | Recommends films and answers facts about them | US-01, US-02 |
| F-02 Support and documents | Answers IT problems and questions about files | US-03, US-04 |
| F-03 Assistant and operation | Import, start, greeting, history, statistics | US-05 |

- **US-01** (F-01) As a movie viewer, I want to describe what I feel like watching, so that I get fitting films without knowing titles.
- **US-02** (F-01) As a movie viewer, I want to ask a fact about a film, so that I get it directly.
- **US-03** (F-02) As a person with an IT problem, I want to describe it in my own words, so that I get steps to solve it.
- **US-04** (F-02) As a document reader, I want to ask about a file, so that I do not have to read all of it.
- **US-05** (F-03) As an operator, I want to import the data and start the system easily, so that I can show it on my machine.

## 6. Requirements (EARS)
| ID | Story | Requirement | Priority |
|---|---|---|---|
| REQ-01 | US-01 | When the viewer asks for a recommendation, the system shall show at most 5 films with title, year, genre, rating and score, best first. | Must |
| REQ-02 | US-01 | The system shall search all stored items of the chosen data set inside the database. | Must |
| REQ-03 | US-01 | When the search has found up to 20 candidates, the system shall order them by their Jev relevance score. | Must |
| REQ-04 | US-01 | If Jev cannot be reached within 3 seconds, then the system shall order the candidates by vector similarity and say that it did so. | Must |
| REQ-05 | US-01 | If no candidate reaches the minimum score, then the system shall say that nothing suitable was found and name no film. | Must |
| REQ-06 | US-01 | When the question names a genre, language, country or year, the system shall show only films that match it. | Must |
| REQ-07 | US-01 | While a question contains "movie" or "film" and names no file, the system shall treat it as a movie question. | Must |
| REQ-08 | US-02 | When the viewer asks for a fact about a title, the system shall answer from the record with exactly that title. | Must |
| REQ-09 | US-02 | If no record has that title, then the system shall say that the film is not in its data. | Must |
| REQ-10 | US-03 | When an IT problem is described, the system shall show the best matching ticket with problem, causes and resolution steps. | Must |
| REQ-11 | US-04 | When a question names a file, the system shall answer only from the content of that file. | Must |
| REQ-12 | US-04 | If the file does not contain the answer, then the system shall say so. | Must |
| REQ-13 | US-05 | When the operator runs the import, the system shall store all three data sources, with each embedding stored once. | Must |
| REQ-14 | US-05 | When the import runs again, the system shall add new items, update changed items and create no duplicates. | Should |
| REQ-15 | US-05 | If the database connection or an API key is missing, then the system shall stop with a message that names the missing setting. | Must |
| REQ-16 | US-05 | When the input is only a greeting, the system shall introduce itself without searching. | Should |
| REQ-17 | US-05 | When the operator asks how many items are stored, the system shall show the count per data set. | Should |
| REQ-18 | US-05 | When the user asks for the chat history, the system shall show the last 10 messages. | Should |

### Non-functional requirements
| ID | Requirement |
|---|---|
| NFR-01 | An answer appears within 5 seconds for 9 of 10 benchmark questions. |
| NFR-02 | The repository contains no password and no API key. |
| NFR-03 | Moving from the local database to Azure needs only a changed connection setting. |

## 7. Scenarios (Gherkin) – Acceptance Criteria
```gherkin
@F-01
Feature: F-01 Movies
  US-01, US-02: As a movie viewer, I want suggestions and facts, so that I can choose a film.

  Background:
    Given the movie data is imported

  @REQ-01
  Rule: REQ-01 – At most 5 films, best first
    @S-01.1
    Scenario: S-01.1 Thriller recommendation
      When the viewer asks "Give me a thriller movie"
      Then at most 5 films are shown with title, year, genre, rating and score
      And each score is not higher than the one above it

  @REQ-02
  Rule: REQ-02 – All items are searched
    @S-02.1
    Scenario: S-02.1 Last record can be found
      Given the best match for a question is the last imported film
      When the viewer asks that question
      Then that film is among the candidates

  @REQ-03
  Rule: REQ-03 – Jev decides the order
    @S-03.1
    Scenario: S-03.1 Jev changes the order
      Given vector search returns film A before film B
      And Jev scores A with 0.40 and B with 0.90
      When the results are shown
      Then B is above A

  @REQ-04
  Rule: REQ-04 – Fallback without Jev
    @S-04.1
    Scenario: S-04.1 Jev does not answer
      Given Jev does not answer within 3 seconds
      When the viewer asks "Give me a thriller movie"
      Then films are shown in vector similarity order
      And the answer says "ranked without Jev"

  @REQ-05
  Rule: REQ-05 – Nothing is made up
    @S-05.1
    Scenario: S-05.1 No suitable film
      Given every candidate has a Jev score below 0.50
      When the viewer asks for a recommendation
      Then the answer says that nothing suitable was found
      And no film title is shown

  @REQ-06
  Rule: REQ-06 – Named filters are respected
    @S-06.1
    Scenario Outline: S-06.1 Filtered recommendation
      When the viewer asks "<question>"
      Then every shown film has <field> "<value>"

      Examples:
        | question                        | field    | value    |
        | Recommend a Korean thriller     | language | Korean   |
        | Best action movies in 2010      | year     | 2010     |
        | Recommend a sci-fi movie        | genre    | Sci-Fi   |

  @REQ-07
  Rule: REQ-07 – Movie words win over IT words
    @S-07.1
    Scenario: S-07.1 Title with an IT word
      When the viewer asks "Recommend a movie like The Social Network"
      Then the movie data set is searched

  @REQ-08
  Rule: REQ-08 – Exact title
    @S-08.1
    Scenario: S-08.1 Director of a film
      When the viewer asks "Who is the director of Kill Bill: Vol. 1?"
      Then the answer is "Quentin Tarantino"

    @S-08.2
    Scenario: S-08.2 Similar titles
      Given the data contains "Alien" and "Aliens"
      When the viewer asks "What year is Alien?"
      Then the year of "Alien" is shown, not the year of "Aliens"

  @REQ-09
  Rule: REQ-09 – Unknown title
    @S-09.1
    Scenario: S-09.1 Film not in the data
      Given no film is called "Blue Harbour 9"
      When the viewer asks "Who is the director of Blue Harbour 9?"
      Then the answer says that the film is not in the data

@F-02
Feature: F-02 Support and documents
  US-03, US-04: As a user, I want answers from tickets and files, so that I can solve my task.

  Background:
    Given support tickets and documents are imported

  @REQ-10
  Rule: REQ-10 – Best ticket
    @S-10.1
    Scenario: S-10.1 Wi-Fi problem
      When the user asks "How to fix WiFi connection issue?"
      Then ticket "Cannot Connect to Wi-Fi" is shown with problem, causes and resolution steps

  @REQ-11
  Rule: REQ-11 – Only the named file
    @S-11.1
    Scenario: S-11.1 Study plan question
      When the user asks "What is in week 8 of german_a1_weekly_study_plan.pdf?"
      Then the answer names that file
      And it contains only content of that file

  @REQ-12
  Rule: REQ-12 – Missing information
    @S-12.1
    Scenario: S-12.1 Answer not in the file
      When the user asks "What is the price of a car in german_a1_weekly_study_plan.pdf?"
      Then the answer says that the information is not in the file

@F-03
Feature: F-03 Assistant and operation
  US-05: As an operator, I want to set up and check the system, so that I can show it.

  @REQ-13
  Rule: REQ-13 – Complete import
    @S-13.1
    Scenario: S-13.1 First import
      Given an empty database
      When the operator runs the import
      Then every row of both CSV files and every readable document is stored
      And every stored embedding is in the VECTOR column only

  @REQ-14
  Rule: REQ-14 – Repeatable import
    @S-14.1
    Scenario: S-14.1 One description changed
      Given an imported database
      And the description of one film was changed in movies.csv
      When the operator runs the import again
      Then that film has the new description and embedding
      And the number of films is unchanged

  @REQ-15
  Rule: REQ-15 – Clear setup errors
    @S-15.1
    Scenario: S-15.1 No connection string
      Given no connection string is configured
      When the operator starts the system
      Then it stops and names "ConnectionStrings:SqlServer"

  @REQ-16
  Rule: REQ-16 – Greeting
    @S-16.1
    Scenario: S-16.1 Hello
      When the user writes "hello"
      Then the assistant introduces itself
      But no search is run

  @REQ-17
  Rule: REQ-17 – Statistics
    @S-17.1
    Scenario: S-17.1 Count films
      Given 3 films are stored
      When the operator asks "How many movies?"
      Then the answer shows 3

  @REQ-18
  Rule: REQ-18 – History
    @S-18.1
    Scenario: S-18.1 Long history
      Given 12 messages were exchanged
      When the user asks "show chat history"
      Then the last 10 messages are shown
```

## 8. Open points
- [QUESTION] What did the professor mean by "plugin" / "plugin for reply"? This can change the design.
- [QUESTION] The old web UI shows 489 films and 207 tickets; the project brief says 483 and 201. Which files are current?
- [QUESTION] Some film records look wrong, for example modern actors listed for a 1946 film, and descriptions use the same template text. May the team correct the data?
- [QUESTION] Is any question in another language than English expected?
- [ASSUMPTION] Minimum Jev score is 0.50. Test with real questions and adjust.
- [ASSUMPTION] 20 candidates go to Jev, 5 are shown, Jev timeout is 3 seconds.
- [ASSUMPTION] Time limit of 5 seconds (NFR-01).

### Where last year's code differs from this spec
| Requirement | Last year's code |
|---|---|
| REQ-02 | The fallback search reads at most 1000 embedding rows. |
| REQ-03, REQ-04 | Jev is not used. |
| REQ-07 | IT words are checked first, so "network" sends a movie question to support. |
| REQ-08 | A title is also matched anywhere in the record text, so another film can be picked. |
| REQ-13 | Each embedding is stored up to three times (binary, JSON, vector). |
| REQ-14 | The import is skipped when the item count is unchanged. |
| NFR-02 | A database password is in the configuration files and README. |