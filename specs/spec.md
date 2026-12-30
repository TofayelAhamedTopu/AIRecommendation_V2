# Specification – AI Recommendation Agent v2

Status: Draft · Version: 0.2 · Last update: 2026-12-30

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
**In scope:** top 5 movie recommendations and facts, IT support answers, document answers, greeting, chat history, console chat, data import, result log.

**Non-goals:** user accounts, personal profiles, streaming or buying films, live web search, languages other than English for questions.

## 4. Clarifications
| # | Date | Question | Answer (decision) |
|---|---|---|---|
| Q1 | 2026-12-28 | New project or last year's? | Last year's project, now with spec-driven development. |
| Q2 | 2026-12-28 | What is Jev used for? | Re-ranking the search results. |
| Q3 | 2026-12-28 | Which parts are kept? | All: movies, IT support and documents. |
| Q4 | 2026-12-28 | Which database? | SQL Server 2025 locally first, then the professor's provided Azure server. |
| Q5 | 2026-12-30 | How does the system choose the data set when a question has no "movie" or "film" and names no file, for example "Who is the director of Kill Bill: Vol. 1?" or "Printer is not working"? (REQ-07, REQ-08, REQ-10) | The system uses intent recognition: it decides from the meaning of the question, not from keywords. **Movie:** questions about films, directors, actors, genres or recommendations use the movie data set (example: Kill Bill). **IT support:** technical problems use the IT support data set and return the resolution steps (example: printer). **Documents:** questions about document content search all documents. **Unclear:** if the question fits more than one data set, the system asks one short question back. **Out of scope:** if it fits no data set, the system does not search and replies: "Hey, I am your AI recommendation agent. You can ask me about movies, IT support resolution steps, and different types of documents." If the data set has no answer, the system says that it found nothing and does not invent one. |
| Q6 | 2026-12-30 | What does the system answer when a question fits none of the three data sets, for example "What is the weather tomorrow?"? | The system does not search and gives the fixed reply from Q5: "Hey, I am your AI recommendation agent. You can ask me about movies, IT support resolution steps, and different types of documents." It never answers from general AI knowledge. (REQ-28) |
| Q7 | 2026-12-30 | Which minimum score applies when films are ranked by vector similarity? In last year's benchmark the best movie similarity was between 0.31 and 0.48, so 0.50 would reject every recommendation. (REQ-04, REQ-05) | The minimum score is 0.50 for the Jev relevance score and 0.30 for vector similarity. 0.30 is a start value and must be tested with real questions. If no candidate reaches the minimum score, the system says that nothing suitable was found. |
| Q8 | 2026-12-30 | If some films reach 0.50 and others do not, are the lower ones left out or still shown? (REQ-01, REQ-05) | The lower ones are left out. Only films that reach the minimum score from Q7 are shown (0.50 for Jev, 0.30 for vector similarity), at most 5, highest score first. A score exactly at the minimum is included. If fewer than 5 films reach the minimum score, the system shows only those and does not fill the list with lower ones. The score is compared before rounding, so a Jev score of 0.496 is left out. |
| Q9 | 2026-12-30 | What does the system answer when no ticket fits the IT problem, and below which similarity is that the case? (REQ-10) | If the highest similarity is below 0.50, the system shows no ticket and replies: "Sorry, I found no suitable ticket for this problem. Please describe it in more detail." A similarity of exactly 0.50 counts as suitable. The similarity is compared before rounding. The system does not invent resolution steps. |
| Q10 | 2026-12-30 | Is the item count (REQ-17) still wanted? "Data statistics" is not in the scope of section 3. If yes, does one document count as one item? | No, it is not wanted. REQ-17 is deleted. |
| Q11 | 2026-12-30 | Does a missing Jev key stop the system (REQ-15) or start the ranking without Jev (REQ-04)? | It does not stop the system. The films are ranked by vector similarity, and the answer says so (REQ-19). Only a missing connection string or OpenAI key stops the system. |
| Q12 | 2026-12-30 | What does the system do when the input is empty, or when the database or the embedding service fails while it is running? | If the input is empty, the system does not search and replies: "Please ask a question." If the database or embedding service fails, the system stops with a message that names the failing component. |
| Q13 | 2026-12-30 | What does the import do with a missing CSV file, an incomplete row or an unreadable document, and with stored items that were removed from the source? (REQ-13, REQ-14) | **Missing CSV file:** the import checks all files first. If one is missing, it stops before it changes any data and shows a message that names the missing file. **Incomplete row:** a row is incomplete if a required field is empty. It is skipped, and a warning with file name and row number is logged. **Unreadable document:** it is skipped, and a warning with the file name is logged. If a skipped item is already stored, the old version stays. **Removed from the source:** the stored items remain in the database. At the end, the import shows how many items were stored, updated and skipped. |
| Q14 | 2026-12-30 | movies.csv has the ID tt0353969 twice, as "Salinui chueok" and as "Memories of Murder". Are both rows kept, or is this one film? (REQ-13, REQ-25) | I remove the duplicate row for "Salinui chueok" and keep the one for "Memories of Murder". |
| Q15 | 2026-12-30 | Does a word like "German", "Korean" or "Indian" filter by language or by country? The data stores German as "Deutsch". (REQ-06) | If the word is the name of a language, the system filters by language: "German" and "Korean" filter by language. If it is not the name of a language, the system filters by country: "Indian" filters by the country India. If the question names the country itself, for example "films from Germany", the system filters by country. The system translates the word to the value stored in the data, for example "German" to "Deutsch", before it filters. |
| Q16 | 2026-12-30 | Does the chat history cover only the current run or also earlier runs? (REQ-18) | Only the current run. The history starts empty at each start. User messages and assistant answers both count as messages, and the history request itself does not count. The last 10 messages are shown, oldest first. The log file (REQ-26) keeps the data of all runs for the evaluation, but it is not shown in the chat history. |
| Q17 | 2026-12-30 | Which questions are the benchmark for NFR-01? Last year's list has 27 questions, and 5 of them took longer than 5 seconds. | The benchmark is last year's list of 27 questions, unchanged. At least 25 of them must be answered within 5 seconds, so at most 2 may take longer. The time is measured from sending the question until the complete answer is shown. Each question is asked once, after the system has started. |
| Q18 | 2026-12-30 | What does "start the system easily" in US-05 mean in numbers, for example the maximum number of setup steps? | At most 5 steps, all described in the README: (1) install .NET 11 and SQL Server 2025, (2) set the connection string, (3) set the OpenAI key and, if available, the Jev key, (4) run the import, (5) start the console application. The import creates the database tables itself. The operator does not change any code. The operator must not install any software other than .NET 11 and SQL Server 2025. |


## 5. Features and user stories
| Feature | Description | User stories |
|---|---|---|
| F-01 Movies | Recommends films and answers facts about them | US-01, US-02 |
| F-02 Support and documents | Answers IT problems and questions about files | US-03, US-04 |
| F-03 Assistant and operation | Import, start, greeting, history, result log | US-05, US-06, US-07 |

- **US-01** (F-01) As a movie viewer, I want to describe what I feel like watching, so that I get fitting films without knowing titles.
- **US-02** (F-01) As a movie viewer, I want to ask a fact about a film, so that I get it directly.
- **US-03** (F-02) As a person with an IT problem, I want to describe it in my own words, so that I get steps to solve it.
- **US-04** (F-02) As a document reader, I want to ask about a file, so that I do not have to read all of it.
- **US-05** (F-03) As an operator, I want to import the data from `.csv`, `.pdf`, `.docx` and `.txt` files and start the system easily, so that I can show it on my machine.
- **US-06** (F-03) As a chat user (U-01, U-02 or U-03), I want to be greeted and to see my last messages, so that I know what the assistant can do and what was already said.
- **US-07** (F-03) As an operator, I want every answer saved with its scores in a log file, so that I can show and check the results in the paper.

## 6. Requirements (EARS)
"Score" means the Jev relevance score from 0.00 to 1.00, or the vector similarity when the films are ranked without Jev. For tickets and documents, it always means the vector similarity. The minimum score for films is set in REQ-05.

| ID | Story | Requirement | Priority |
|---|---|---|---|
| REQ-01 | US-01 | When the viewer asks for a recommendation, the system shall show at most 5 films that reach the minimum score, highest score first, each with title, year, genre, rating and score. | Must |
| REQ-02 | US-01 | The system shall include every stored item of the chosen data set in each search. | Must |
| REQ-03 | US-01 | When the movie search has found candidates, the system shall order the best 20 of them by their Jev relevance score. | Must |
| REQ-04 | US-01 | If Jev returns no scores within 3 seconds, then the system shall order the candidates by vector similarity. | Must |
| REQ-05 | US-01 | If no candidate reaches the minimum score (0.50 for Jev, 0.30 for vector similarity), then the system shall show a message that nothing suitable was found instead of any film. | Must |
| REQ-06 | US-01 | When a recommendation question names a genre, language, country or year, the system shall show only films that match every named value. | Must |
| REQ-07 | US-01 | When a question names no file, the system shall choose the data set from the intent of the question, also when it does not contain "movie" or "film". | Must |
| REQ-08 | US-02 | When the viewer asks for a fact about a title, the system shall answer from the record with exactly that title. | Must |
| REQ-09 | US-02 | If no record has the title that the viewer asks about, then the system shall say that the film is not in its data. | Must |
| REQ-10 | US-03 | When the user describes an IT problem, the system shall show the ticket with the highest similarity, with its problem, causes and resolution steps, if that similarity is at least 0.50. Otherwise, the system shall say that it found no suitable ticket. | Must |
| REQ-11 | US-04 | When a question names a stored file, the system shall answer only from the content of that file. | Must |
| REQ-12 | US-04 | If the named file does not contain the answer, then the system shall say that the information is not in the file. | Must |
| REQ-13 | US-05 | When the operator runs the import, the system shall store every complete film, every complete support ticket and every readable document of the data sources. It shall skip all other items and log a warning for each. If a CSV file is missing, it shall stop before it changes any data and show a message that names the missing file. | Must |
| REQ-14 | US-05 | When the import runs again, the system shall update every stored item whose source content has changed. | Should |
| REQ-15 | US-05 | If the database connection setting or the OpenAI key is missing at start, then the system shall stop with a message that names the missing setting. | Must |
| REQ-16 | US-06 | When the input is only a greeting, the system shall introduce itself without searching. | Should |
| REQ-18 | US-06 | When the user asks for the chat history, the system shall show the last 10 messages of the current run. | Should |
| REQ-19 | US-01 | If the films are ordered without Jev scores, then the system shall say so in the answer. | Must |
| REQ-20 | US-02 | If the record of a film does not contain the requested fact, then the system shall say that the fact is not in its data. | Must |
| REQ-21 | US-04 | If a question names a file that is not stored, then the system shall say that the file is not in its data. | Must |
| REQ-22 | US-04 | When the system answers from a document, the system shall name the source file in the answer. | Must |
| REQ-23 | US-05 | The system shall store each embedding exactly once, as `VECTOR(1536)`. | Must |
| REQ-24 | US-05 | When the import runs again, the system shall add every source item that is not stored yet. | Should |
| REQ-25 | US-05 | When the import runs again, the system shall keep exactly one stored copy of each source item. | Should |
| REQ-26 | US-07 | When the system answers a question, it shall save to a log file (CSV): date and time, question, chosen data set, title, ticket or file name, score and kind of score of the 5 best results (also those below the minimum score), answer time in seconds, and the reply. | Must |
| REQ-27 | US-06 | If a question fits more than one data set, then the system shall ask one short question back before it answers. | Should |
| REQ-28 | US-06 | If a question fits no data set, then the system shall show the fixed reply from Q5 without searching. | Must |
| REQ-29 | US-06 | If the input is empty, then the system shall reply "Please ask a question." without searching. | Must |
| REQ-30 | US-05 | If the database or the embedding service fails while the system is running, then the system shall stop with a message that names the failing component. | Must |
| REQ-31 | US-04 | When a question about document content names no file, the system shall search all documents. | Must |
| REQ-32 | US-04 | If a question names no file and no document contains the answer, then the system shall say that it found nothing in the documents. | Must |
| REQ-33 | US-05 | When the import runs again, the system shall keep every stored item that was removed from the source. | Should |
| REQ-34 | US-05 | When the import ends, the system shall show how many items were stored, updated and skipped. | Should |

REQ-17 was deleted (Q10). Its number is not used again.

### Non-functional requirements
| ID | Requirement |
|---|---|
| NFR-01 | The system shall show the answer within 5 seconds for at least 90 % of the benchmark questions. |
| NFR-02 | The repository shall contain no password and no API key. |
| NFR-03 | The system shall run on the professor's Azure server instead of the local SQL Server 2025 database after a change of only the connection setting. |
| NFR-04 | An operator who follows only the README shall be able to start the system in at most 5 steps, without changing code. |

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

    @S-01.2
    Scenario: S-01.2 Low scores are left out
      Given Jev gives five thrillers the scores 0.82, 0.61, 0.50, 0.496 and 0.30
      And Jev gives every other candidate the score 0.10
      When the viewer asks "Give me a thriller movie"
      Then exactly 3 films are shown
      And their scores from top to bottom are 0.82, 0.61 and 0.50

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
      And "Alien" has vector similarity 0.45 and "Blade Runner" has 0.40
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
        | Recommend a German movie          | language | German     |
        | Recommend an Indian movie         | country  | India      |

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
  Rule: REQ-07 – The intent decides the data set
    @S-07.1
    Scenario: S-07.1 Title with an IT word
      When the viewer asks "Recommend a movie like The Social Network"
      Then only the movie data set is searched

    @S-07.2
    Scenario: S-07.2 A file name wins over the word "movie"
      Given the file "german_a1_weekly_study_plan.pdf" is imported
      When the viewer asks "Is there a movie in german_a1_weekly_study_plan.pdf?"
      Then the movie data set is not searched

    @S-07.3
    Scenario Outline: S-07.3 Question without the word "movie"
      Given the file "support_questions.csv" is imported
      When the user asks "<question>"
      Then only the <data set> data set is searched

      Examples:
        | question                                  | data set   |
        | Who is the director of Kill Bill: Vol. 1? | movie      |
        | Printer is not working                    | IT support |
        | My film scanner is not working            | IT support |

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
      Given the ticket "Cannot Connect to Wi-Fi" has the highest similarity to the question, 0.70
      When the user asks "How to fix WiFi connection issue?"
      Then the ticket "Cannot Connect to Wi-Fi" is shown
      And the problem is "Device fails to join the wireless network"
      And the causes contain "Incorrect Wi-Fi password"
      And the resolution steps contain "Verify Wi-Fi password"

    @S-10.2
    Scenario: S-10.2 No suitable ticket
      Given the highest ticket similarity to the question is 0.49
      When the user asks "The projector in my office shows no picture"
      Then the answer says "Sorry, I found no suitable ticket for this problem"
      And no resolution steps are shown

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

  @REQ-31
  Rule: REQ-31 – Question without a file name
    @S-31.1
    Scenario: S-31.1 All documents are searched
      When the user asks "What do I learn in week 8 of the German study plan?"
      Then all 3 documents are searched
      And the answer names the source "german_a1_weekly_study_plan.pdf"

  @REQ-32
  Rule: REQ-32 – Nothing found in the documents
    @S-32.1
    Scenario: S-32.1 No document has the answer
      Given no document contains the opening hours of the city library
      When the user asks "What do my documents say about the opening hours of the city library?"
      Then the answer says "I found nothing about this in the documents"
      And no opening hours are shown
```

```gherkin
@F-03
Feature: F-03 Assistant and operation
  US-05: As an operator, I want to import the data from .csv, .pdf, .docx and .txt files and start the system easily, so that I can show it on my machine.
  US-06: As a chat user, I want to be greeted and to see my last messages, so that I know what the assistant can do and what was already said.
  US-07: As an operator, I want every answer saved with its scores in a log file, so that I can show and check the results in the paper.

  @REQ-13
  Rule: REQ-13 – Complete import
    @S-13.1
    Scenario: S-13.1 First import
      Given an empty database
      And a "movies.csv" with 3 films and a "support_questions.csv" with 2 tickets
      And a documents folder with "plan.pdf", "models.docx" and "ideas.txt"
      When the operator runs the import
      Then 3 films, 2 tickets and 3 documents are stored

    @S-13.2
    Scenario: S-13.2 Missing CSV file
      Given an imported database with 3 films
      And the file "support_questions.csv" is missing
      When the operator runs the import
      Then it stops with a message that contains "support_questions.csv"
      And the stored data is unchanged

    @S-13.3
    Scenario: S-13.3 Incomplete row
      Given an empty database
      And a "movies.csv" with 3 films, one of them without a title
      And a "support_questions.csv" with 2 tickets
      When the operator runs the import
      Then 2 films and 2 tickets are stored
      And a warning names "movies.csv" and the row number

    @S-13.4
    Scenario: S-13.4 Unreadable document
      Given an empty database
      And a "movies.csv" with 3 films and a "support_questions.csv" with 2 tickets
      And a documents folder with "plan.pdf" and the damaged file "broken.pdf"
      When the operator runs the import
      Then 3 films, 2 tickets and 1 document are stored
      And a warning names "broken.pdf"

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

    @S-15.3
    Scenario: S-15.3 No Jev key
      Given the file "movies.csv" is imported
      And the connection string and the OpenAI key are configured
      But the Jev key is not configured
      When the operator starts the system
      Then it starts without stopping
      And the answer to "Give me a thriller movie" says "ranked without Jev"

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

    @S-18.3
    Scenario: S-18.3 New run starts empty
      Given 4 messages were exchanged in an earlier run
      And the system was started again
      When the user asks "show chat history"
      Then no message of the earlier run is shown

  @REQ-23
  Rule: REQ-23 – One embedding per stored text
    @S-23.1
    Scenario: S-23.1 No second copy of an embedding
      Given an empty database
      When the operator imports a "movies.csv" with 3 films and a "support_questions.csv" with 2 tickets
      Then exactly 5 embeddings are stored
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

  @REQ-26
  Rule: REQ-26 – Result log
    @S-26.1
    Scenario: S-26.1 One question is logged
      Given the file "support_questions.csv" is imported
      And the log file is empty
      When the user asks "Printer is not working"
      Then the log file contains exactly 1 question
      And the entry contains the date and time, the question, "IT support", the 5 best tickets with their scores, the kind of score "vector similarity", the answer time and the reply

  @REQ-27
  Rule: REQ-27 – Unclear question
    @S-27.1
    Scenario: S-27.1 The system asks back
      Given the question "Tell me about Network" fits movies and IT support
      When the user asks "Tell me about Network"
      Then the system asks one question back
      And no result is shown

  @REQ-28
  Rule: REQ-28 – Question outside the data
    @S-28.1
    Scenario: S-28.1 Weather question
      When the user asks "What is the weather tomorrow?"
      Then the answer contains "I am your AI recommendation agent"
      But no search is run

  @REQ-29
  Rule: REQ-29 – Empty input
    @S-29.1
    Scenario: S-29.1 Nothing is written
      When the user sends an empty input
      Then the answer is "Please ask a question."
      But no search is run

  @REQ-30
  Rule: REQ-30 – Failure while running
    @S-30.1
    Scenario Outline: S-30.1 A component fails
      Given the system is running
      And the <component> does not answer
      When the user asks "Give me a thriller movie"
      Then the system stops with a message that contains "<component>"

      Examples:
        | component         |
        | database          |
        | embedding service |

  @REQ-33
  Rule: REQ-33 – Removed items stay
    @S-33.1
    Scenario: S-33.1 One film removed from the file
      Given an imported database with 3 films, one of them "Alien"
      And the row of "Alien" was removed from "movies.csv"
      When the operator runs the import again
      Then 3 films are stored
      And "Alien" is one of them

  @REQ-34
  Rule: REQ-34 – Import summary
    @S-34.1
    Scenario: S-34.1 New, changed and incomplete rows
      Given an imported database with 3 films
      And the description of "Alien" in "movies.csv" was changed
      And the complete film "Inception" and one film without a title were added to "movies.csv"
      When the operator runs the import again
      Then the summary shows 1 item stored, 1 item updated and 1 item skipped
```

## 8. Open points
### Questions
None

### Assumptions
- [ASSUMPTION] The minimum Jev score for films is 0.50 (Q7). Test with real questions and adjust.
- [ASSUMPTION] The minimum vector similarity for films is 0.30 (Q7). This is a start value. Test with real questions and adjust.
- [ASSUMPTION] The minimum similarity for tickets is 0.50 (Q9). Measure it with real IT problems and adjust.
- [ASSUMPTION] Required fields (Q13, REQ-13): a film needs title, year, genre, rating and description. A ticket needs problem, causes and resolution steps.
- [ASSUMPTION] 20 candidates go to Jev (REQ-03) and the Jev timeout is 3 seconds (REQ-04).
- [ASSUMPTION] Documents are ordered by vector similarity, without Jev.
- [ASSUMPTION] Jev scores are between 0.00 and 1.00.
- [ASSUMPTION] An error from Jev is handled like no answer within 3 seconds (REQ-04).
- [ASSUMPTION] Titles are compared without looking at capital letters (REQ-08).
- [ASSUMPTION] A fact is any value in the film record: year, genre, director, actors, description, rating, runtime, language or country (REQ-08, REQ-20).
- [ASSUMPTION] Quoted answer texts in section 7 that are not in section 4, for example "No suitable film found", are proposed wordings.

### Where last year's code differs from this spec
| Requirement | Last year's code |
|---|---|
| REQ-02 | The fallback search reads at most 1000 embedding rows. |
| REQ-03, REQ-04, REQ-19 | Jev is not used. |
| REQ-07 | The data set is chosen by keywords, not by intent. IT words are checked first, so "network" sends a movie question to support. |
| REQ-08 | A title is also matched anywhere in the record text, so another film can be picked. |
| REQ-23 | Each embedding is stored up to three times (binary, JSON, vector). |
| REQ-14 | The import is skipped when the item count is unchanged. |
| NFR-02 | A database password is in the configuration files and README. |
