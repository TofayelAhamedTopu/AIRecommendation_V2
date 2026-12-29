# Specification – AI Recommendation Agent v2

Status: Draft · Version: 0.2 · Last update: 2026-12-29

>Sections 1–3 are the intent and are written by a person. AI tools may suggest changes but must not replace them.

## 1. Goal
E-01 One assistant for movies, IT support and documents.

People find it hard to get a fitting answer when they do not know exact titles or keywords. The assistant lets them ask in plain language and answers only from its own data. It succeeds when the answers are relevant, fast and never made up, and when the examiner can run it.

## 2. Users and context
- U-01 Movie viewer: wants a film suggestion or a fact about a film.
- U-02 Person with an IT problem: wants steps to solve it.
- U-03 Document reader: asks questions about a PDF, DOCX or TXT file.
- U-04 Operator (team member or examiner): installs the system, imports data and runs it.

Data: `movies.csv`, `support_questions.csv` and a documents folder with `.pdf`, `.docx` and `.txt` files.

## 3. Scope
**In scope:** top 5 movie recommendations and facts, IT support answers, document answers, greeting, chat history, console chat, data import.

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
| F-03 Assistant and operation | Import, start, greeting, history, statistics | US-05, US-06 |

- **US-01** (F-01) As a movie viewer, I want to describe what I feel like watching, so that I get fitting films without knowing titles.
- **US-02** (F-01) As a movie viewer, I want to ask a fact about a film, so that I get it directly.
- **US-03** (F-02) As a person with an IT problem, I want to describe it in my own words, so that I get steps to solve it.
- **US-04** (F-02) As a document reader, I want to ask about a file, so that I do not have to read all of it.
- **US-05** (F-03) As an operator, I want to import the data from `.csv`, `.pdf`, `.docx` and `.txt` files and start the system easily, so that I can show it on my machine.
- **US-06** (F-03) As a chat user (U-01, U-02 or U-03), I want to be greeted and to see my last messages, so that I know what the assistant can do and what was already said.

## 6. Requirements (EARS)
"Score" means the Jev relevance score from 0.00 to 1.00, or the vector similarity when the films are ranked without Jev.

| ID | Story | Requirement | Priority |
|---|---|---|---|
| REQ-01 | US-01 | When the viewer asks for a recommendation, the system shall show at most 5 films, highest score first, each with title, year, genre, rating and score. | Must |
| REQ-02 | US-01 | The system shall include every stored item of the chosen data set in each search. | Must |
| REQ-03 | US-01 | When the movie search has found candidates, the system shall order the best 20 of them by their Jev relevance score. | Must |
| REQ-04 | US-01 | If Jev returns no scores within 3 seconds, then the system shall order the candidates by vector similarity. | Must |
| REQ-05 | US-01 | If no candidate has a Jev relevance score of at least 0.50, then the system shall show a message that nothing suitable was found instead of any film. | Must |
| REQ-06 | US-01 | When a recommendation question names a genre, language, country or year, the system shall show only films that match every named value. | Must |
| REQ-07 | US-01 | When a question contains "movie" or "film" and names no file, the system shall treat it as a movie question. | Must |
| REQ-08 | US-02 | When the viewer asks for a fact about a title, the system shall answer from the record with exactly that title. | Must |
| REQ-09 | US-02 | If no record has the title that the viewer asks about, then the system shall say that the film is not in its data. | Must |
| REQ-10 | US-03 | When the user describes an IT problem, the system shall show the ticket with the highest similarity, with its problem, causes and resolution steps. | Must |
| REQ-11 | US-04 | When a question names a stored file, the system shall answer only from the content of that file. | Must |
| REQ-12 | US-04 | If the named file does not contain the answer, then the system shall say that the information is not in the file. | Must |
| REQ-13 | US-05 | When the operator runs the import, the system shall store every film, every support ticket and every readable document of the data sources. | Must |
| REQ-14 | US-05 | When the import runs again, the system shall update every stored item whose source content has changed. | Should |
| REQ-15 | US-05 | If the database connection setting or an API key is missing at start, then the system shall stop with a message that names the missing setting. | Must |
| REQ-16 | US-06 | When the input is only a greeting, the system shall introduce itself without searching. | Should |
| REQ-17 | US-05 | When the operator asks how many items are stored, the system shall show the count per data set. | Should |
| REQ-18 | US-06 | When the user asks for the chat history, the system shall show the last 10 messages. | Should |
| REQ-19 | US-01 | If the films are ordered without Jev scores, then the system shall say so in the answer. | Must |
| REQ-20 | US-02 | If the record of a film does not contain the requested fact, then the system shall say that the fact is not in its data. | Must |
| REQ-21 | US-04 | If a question names a file that is not stored, then the system shall say that the file is not in its data. | Must |
| REQ-22 | US-04 | When the system answers from a document, the system shall name the source file in the answer. | Must |
| REQ-23 | US-05 | The system shall store each embedding exactly once, as `VECTOR(1536)`. | Must |
| REQ-24 | US-05 | When the import runs again, the system shall add every source item that is not stored yet. | Should |
| REQ-25 | US-05 | When the import runs again, the system shall keep exactly one stored copy of each source item. | Should |

### Non-functional requirements
| ID | Requirement |
|---|---|
| NFR-01 | The system shall show the answer within 5 seconds for at least 90 % of the benchmark questions. |
| NFR-02 | The repository shall contain no password and no API key. |
| NFR-03 | The system shall run on the professor's Azure server instead of the local SQL Server 2025 database after a change of only the connection setting. |

## 7. Scenarios (Gherkin) – Acceptance Criteria
```gherkin
@F-01
Feature: F-01 Movies
  US-01: As a movie viewer, I want to describe what I feel like watching, so that I get fitting films without knowing titles.
  US-02: As a movie viewer, I want to ask a fact about a film, so that I get it directly.

  Background:
    Given the file "movies.csv" is imported

  @REQ-01
  Rule: REQ-01 – At most 5 films, best first
    @S-01.1
    Scenario: S-01.1 Thriller recommendation
      Given Jev gives six thrillers the scores 0.60, 0.91, 0.72, 0.85, 0.66 and 0.78
      And Jev gives every other candidate the score 0.10
      When the viewer asks "Give me a thriller movie"
      Then exactly 5 films are shown with title, year, genre, rating and score
      And their scores from top to bottom are 0.91, 0.85, 0.78, 0.72 and 0.66

  @REQ-02
  Rule: REQ-02 – All items are searched
    @S-02.1
    Scenario: S-02.1 Last record can be found
      Given 1001 films are stored
      And the film "Blind Child" was stored last and is the best match for the question
      When the viewer asks "Recommend a movie about a blind child"
      Then "Blind Child" is among the candidates

  @REQ-03
  Rule: REQ-03 – Jev decides the order
    @S-03.1
    Scenario: S-03.1 Jev changes the order
      Given vector search returns "Alien" before "Blade Runner"
      And Jev scores "Alien" with 0.60 and "Blade Runner" with 0.90
      When the viewer asks "Recommend a sci-fi movie"
      Then "Blade Runner" is shown above "Alien"

    @S-03.2
    Scenario: S-03.2 More than 20 candidates
      Given vector search finds 21 films for the question
      When the viewer asks "Give me a thriller movie"
      Then Jev scores the 20 films with the highest vector similarity
      And the film in place 21 is not shown

  @REQ-04
  Rule: REQ-04 – Fallback without Jev
    @S-04.1
    Scenario Outline: S-04.1 Jev does not answer
      Given Jev <failure>
      And "Alien" has vector similarity 0.62 and "Blade Runner" has 0.58
      When the viewer asks "Recommend a sci-fi movie"
      Then "Alien" is shown above "Blade Runner"

      Examples:
        | failure                             |
        | gives no answer for 3 seconds       |
        | returns an error after 1 second     |

  @REQ-05
  Rule: REQ-05 – Nothing is made up
    @S-05.1
    Scenario: S-05.1 No suitable film
      Given the best candidate has the Jev score 0.49
      When the viewer asks "Recommend a movie about underwater chess"
      Then the answer says "No suitable film found"
      And no film title is shown

    @S-05.2
    Scenario: S-05.2 Score exactly at the minimum
      Given the only candidate is "Alien" with the Jev score 0.50
      When the viewer asks "Recommend a sci-fi movie"
      Then "Alien" is shown

  @REQ-06
  Rule: REQ-06 – Named filters are respected
    @S-06.1
    Scenario Outline: S-06.1 Filtered recommendation
      Given Jev scores every candidate with 0.80
      When the viewer asks "<question>"
      Then 5 films are shown
      And every shown film has <field> "<value>"

      Examples:
        | question                          | field    | value      |
        | Recommend a Korean thriller       | language | Korean     |
        | Best movies in 2010               | year     | 2010       |
        | Recommend a sci-fi movie          | genre    | Sci-Fi     |
        | Recommend a movie from Bangladesh | country  | Bangladesh |

    @S-06.2
    Scenario: S-06.2 Two filters together
      Given the only action films of 2010 are "Inception", "The Man from Nowhere", "The Yellow Sea" and "Rakta Charitra"
      And Jev scores every candidate with 0.80
      When the viewer asks "Best action movies in 2010"
      Then exactly these 4 films are shown

    @S-06.3
    Scenario: S-06.3 No film matches the filter
      Given the data contains no film from 1901
      When the viewer asks "Recommend a movie from 1901"
      Then the answer says "No suitable film found"

  @REQ-07
  Rule: REQ-07 – Movie words win over IT words
    @S-07.1
    Scenario: S-07.1 Title with an IT word
      When the viewer asks "Recommend a movie like The Social Network"
      Then only the movie data set is searched

    @S-07.2
    Scenario: S-07.2 A file name wins over the word "movie"
      Given the file "german_a1_weekly_study_plan.pdf" is imported
      When the viewer asks "Is there a movie in german_a1_weekly_study_plan.pdf?"
      Then the movie data set is not searched

  @REQ-08
  Rule: REQ-08 – Exact title
    @S-08.1
    Scenario: S-08.1 Director of a film
      When the viewer asks "Who is the director of Kill Bill: Vol. 1?"
      Then the answer is "Quentin Tarantino"

    @S-08.2
    Scenario: S-08.2 Similar titles
      Given the data contains "The Godfather" from 1972 and "The Godfather Part II" from 1974
      When the viewer asks "What year is The Godfather?"
      Then the answer is "1972"

  @REQ-09
  Rule: REQ-09 – Unknown title
    @S-09.1
    Scenario: S-09.1 Film not in the data
      Given no film is called "Blue Harbour 9"
      When the viewer asks "Who is the director of Blue Harbour 9?"
      Then the answer says "Blue Harbour 9 is not in the data"

  @REQ-19
  Rule: REQ-19 – The fallback is visible
    @S-19.1
    Scenario: S-19.1 Message when Jev does not answer
      Given Jev gives no answer for 3 seconds
      When the viewer asks "Give me a thriller movie"
      Then the answer says "ranked without Jev"

    @S-19.2
    Scenario: S-19.2 No message when Jev answers
      Given Jev scores every candidate with 0.80 after 1 second
      When the viewer asks "Give me a thriller movie"
      Then the answer does not contain "ranked without Jev"

  @REQ-20
  Rule: REQ-20 – Unknown fact
    @S-20.1
    Scenario: S-20.1 Budget is not stored
      Given the record of "Alien" contains no budget
      When the viewer asks "What was the budget of Alien?"
      Then the answer says "The budget of Alien is not in the data"
      And no amount of money is shown
```

```gherkin
@F-02
Feature: F-02 Support and documents
  US-03: As a person with an IT problem, I want to describe it in my own words, so that I get steps to solve it.
  US-04: As a document reader, I want to ask about a file, so that I do not have to read all of it.

  Background:
    Given the file "support_questions.csv" is imported
    And the files "german_a1_weekly_study_plan.pdf", "AI_Models_Comparison_2026.docx" and "5 business Idea.txt" are imported

  @REQ-10
  Rule: REQ-10 – Best ticket
    @S-10.1
    Scenario: S-10.1 Wi-Fi problem
      Given the ticket "Cannot Connect to Wi-Fi" has the highest similarity to the question
      When the user asks "How to fix WiFi connection issue?"
      Then the ticket "Cannot Connect to Wi-Fi" is shown
      And the problem is "Device fails to join the wireless network"
      And the causes contain "Incorrect Wi-Fi password"
      And the resolution steps contain "Verify Wi-Fi password"

  @REQ-11
  Rule: REQ-11 – Only the named file
    @S-11.1
    Scenario: S-11.1 Study plan question
      When the user asks "What is in week 8 of german_a1_weekly_study_plan.pdf?"
      Then the answer contains "Review and A1 Practice"
      And it contains only content of that file

    @S-11.2
    Scenario Outline: S-11.2 DOCX and TXT files
      When the user asks "<question>"
      Then the answer contains "<text>"
      And it contains only content of that file

      Examples:
        | question                                                       | text                                             |
        | Which company makes Claude in AI_Models_Comparison_2026.docx?  | Anthropic                                        |
        | What is the title of idea 5 in 5 business Idea.txt?            | Digital Marketing Service for Local Businesses   |

  @REQ-12
  Rule: REQ-12 – Missing information
    @S-12.1
    Scenario: S-12.1 Answer not in the file
      When the user asks "What is the price of a car in german_a1_weekly_study_plan.pdf?"
      Then the answer says "The information is not in german_a1_weekly_study_plan.pdf"
      And no price is shown

  @REQ-21
  Rule: REQ-21 – Unknown file
    @S-21.1
    Scenario: S-21.1 File was never imported
      Given no file called "holiday_plan.pdf" is stored
      When the user asks "What is on page 1 of holiday_plan.pdf?"
      Then the answer says "holiday_plan.pdf is not in the data"
      And no content of another file is shown

  @REQ-22
  Rule: REQ-22 – The source is named
    @S-22.1
    Scenario: S-22.1 File name in the answer
      When the user asks "What is in week 8 of german_a1_weekly_study_plan.pdf?"
      Then the answer names the source "german_a1_weekly_study_plan.pdf"
```

```gherkin
@F-03
Feature: F-03 Assistant and operation
  US-05: As an operator, I want to import the data from .csv, .pdf, .docx and .txt files and start the system easily, so that I can show it on my machine.
  US-06: As a chat user, I want to be greeted and to see my last messages, so that I know what the assistant can do and what was already said.

  @REQ-13
  Rule: REQ-13 – Complete import
    @S-13.1
    Scenario: S-13.1 First import
      Given an empty database
      And a "movies.csv" with 3 films and a "support_questions.csv" with 2 tickets
      And a documents folder with "plan.pdf", "models.docx" and "ideas.txt"
      When the operator runs the import
      Then 3 films, 2 tickets and 3 documents are stored

  @REQ-14
  Rule: REQ-14 – Changed items are updated
    @S-14.1
    Scenario: S-14.1 One description changed
      Given an imported database with 3 films
      And the description of "Alien" in "movies.csv" was changed to "A crew meets a deadly creature."
      When the operator runs the import again
      Then "Alien" is stored with the description "A crew meets a deadly creature."
      And the embedding of "Alien" was created from the new description

  @REQ-15
  Rule: REQ-15 – Clear setup errors
    @S-15.1
    Scenario: S-15.1 No connection string
      Given no connection string is configured
      When the operator starts the system
      Then it stops with a message that contains "ConnectionStrings:SqlServer"

    @S-15.2
    Scenario: S-15.2 No OpenAI key
      Given the connection string is configured
      But the API key "OPENAI_API_KEY" is not configured
      When the operator starts the system
      Then it stops with a message that contains "OPENAI_API_KEY"

  @REQ-16
  Rule: REQ-16 – Greeting
    @S-16.1
    Scenario: S-16.1 Hello
      When the user writes "hello"
      Then the answer contains "AI Recommendation Agent"
      But no search is run

    @S-16.2
    Scenario: S-16.2 Greeting with a question
      When the user writes "hello, recommend a thriller movie"
      Then the movie data set is searched

  @REQ-17
  Rule: REQ-17 – Statistics
    @S-17.1
    Scenario: S-17.1 Count per data set
      Given 3 films, 2 tickets and 1 document are stored
      When the operator asks "How many items are stored?"
      Then the answer shows 3 for movies, 2 for IT support and 1 for documents

  @REQ-18
  Rule: REQ-18 – History
    @S-18.1
    Scenario: S-18.1 Long history
      Given 12 messages with the texts "message 1" to "message 12" were exchanged
      When the user asks "show chat history"
      Then exactly the messages "message 3" to "message 12" are shown

    @S-18.2
    Scenario: S-18.2 Short history
      Given 4 messages with the texts "message 1" to "message 4" were exchanged
      When the user asks "show chat history"
      Then exactly the messages "message 1" to "message 4" are shown

  @REQ-23
  Rule: REQ-23 – One embedding per stored text
    @S-23.1
    Scenario: S-23.1 No second copy of an embedding
      Given an empty database
      When the operator imports a "movies.csv" with 3 films
      Then exactly 3 embeddings are stored
      And each one is a VECTOR(1536) value with no copy in another format

  @REQ-24
  Rule: REQ-24 – New items are added
    @S-24.1
    Scenario: S-24.1 One new film
      Given an imported database with 3 films
      And the film "Inception" was added to "movies.csv" as the fourth film
      When the operator runs the import again
      Then 4 films are stored
      And "Inception" is one of them

  @REQ-25
  Rule: REQ-25 – No duplicates
    @S-25.1
    Scenario: S-25.1 Import without changes
      Given an imported database with 3 films, 2 tickets and 3 documents
      And no source file was changed
      When the operator runs the import again
      Then 3 films, 2 tickets and 3 documents are stored
```

## 8. Open points
### Questions
- [QUESTION] How does the system choose the data set when a question has no "movie" or "film" and names no file, for example "Who is the director of Kill Bill: Vol. 1?" or "Printer is not working"? (REQ-07, REQ-08, REQ-10)
- [QUESTION] What does the system answer when a question fits none of the three data sets, for example "What is the weather tomorrow?"?
- [QUESTION] Which minimum score applies when films are ranked by vector similarity? In last year's benchmark the best movie similarity was between 0.31 and 0.48, so 0.50 would reject every recommendation. (REQ-04, REQ-05)
- [QUESTION] If some films reach 0.50 and others do not, are the lower ones left out or still shown? (REQ-01, REQ-05)
- [QUESTION] What does the system answer when no ticket fits the IT problem, and below which similarity is that the case? (REQ-10)
- [QUESTION] Is the item count (REQ-17) still wanted? "Data statistics" is not in the scope of section 3. If yes, does one document count as one item?
- [QUESTION] Does a missing Jev key stop the system (REQ-15) or start the ranking without Jev (REQ-04)?
- [QUESTION] What does the system do when the input is empty, or when the database or the embedding service fails while it is running?
- [QUESTION] What does the import do with a missing CSV file, an incomplete row or an unreadable document, and with stored items that were removed from the source? (REQ-13, REQ-14)
- [QUESTION] `movies.csv` has the ID `tt0353969` twice, as "Salinui chueok" and as "Memories of Murder". Are both rows kept, or is this one film? (REQ-13, REQ-25)
- [QUESTION] Does a word like "German", "Korean" or "Indian" filter by language or by country? The data stores German as "Deutsch". (REQ-06)
- [QUESTION] Does the chat history cover only the current run or also earlier runs? (REQ-18)
- [QUESTION] Which questions are the benchmark for NFR-01? Last year's list has 27 questions, and 5 of them took longer than 5 seconds.
- [QUESTION] What does "start the system easily" in US-05 mean in numbers, for example the maximum number of setup steps?

### Assumptions
- [ASSUMPTION] Minimum Jev score is 0.50. Test with real questions and adjust.
- [ASSUMPTION] 20 candidates go to Jev, 5 are shown, Jev timeout is 3 seconds.
- [ASSUMPTION] Time limit of 5 seconds (NFR-01).
- [ASSUMPTION] Jev re-ranks only the movie search. Support tickets and documents are ordered by vector similarity.
- [ASSUMPTION] Jev scores are between 0.00 and 1.00.
- [ASSUMPTION] An error from Jev is handled like no answer within 3 seconds (REQ-04).
- [ASSUMPTION] Titles are compared without looking at capital letters (REQ-08).
- [ASSUMPTION] A fact is any value in the film record: year, genre, director, actors, description, rating, runtime, language or country (REQ-08, REQ-20).
- [ASSUMPTION] User messages and assistant answers both count as messages. The history request itself does not count (REQ-18).
- [ASSUMPTION] The quoted answer texts in section 7, for example "No suitable film found", are proposed wordings.

### Where last year's code differs from this spec
| Requirement | Last year's code |
|---|---|
| REQ-02 | The fallback search reads at most 1000 embedding rows. |
| REQ-03, REQ-04, REQ-19 | Jev is not used. |
| REQ-07 | IT words are checked first, so "network" sends a movie question to support. |
| REQ-08 | A title is also matched anywhere in the record text, so another film can be picked. |
| REQ-23 | Each embedding is stored up to three times (binary, JSON, vector). |
| REQ-14 | The import is skipped when the item count is unchanged. |
| NFR-02 | A database password is in the configuration files and README. |
