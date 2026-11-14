# AI-Recommendation-Agent-Plugin
## Team Name: NextGen_AI
### Team Members: 
 - Tofayel Ahamed Topu (1504956)
  - Md Anwar Hossain (1502543)
  - Md Salman Hossain (1504451)

## Project Overview
The **AI Recommendation Agent Plugin using Embedding-Based Retrieval** is a modular. NET-based system designed to provide intelligent, semantic recommendations from structured datasets and documents.
Unlike traditional keyword-based systems, this project leverages **vector embeddings** and **cosine similarity** to understand the *meaning* of user queries and retrieve the most relevant results.

The system follows a **dual architecture**:

- **Import Mode** → Data ingestion, preprocessing, embedding generation, and storage  
- **Recommendation Agent Mode** → Query understanding, ranking, and response generation
- **UnitTest Mode** → Testing, validation, and verification of system components to ensure correctness and robustness
- **WebAPI Mode** → Additional Features for WebAPI HTTP interface, request handling, and communication with Core module
- **UnitTest Mode** → Testing, validation, and verification of system components to ensure correctness and robustness


---
## Table of Contents
1. [Goal of the Experiment](#1-goal-of-the-experiment)
2. [Features](#2-features)
3. [System Requirements](#3-system-requirements)
4. [Environment Setup and Installation](#4-environment-setup-and-installation)
5. [System Architecture Visualization](#5-System-Architecture-Visualization)
6. [Clone the repository and discover the project](#6-clone-the-repository-and-discover-the-project)
    - [Clone the repository](#1-clone-the-repository)
    - [Find project folder](#2-find-project-folder)
    - [project structure](#3-project-structure)
    - [Build the solution to restore dependencies and drive the project](#4-build-the-solution-to-restore-dependencies-and-drive-the-project)
      - [Step 1: Dotnet Restore and Build](#step-1-dotnet-restore-and-build)
      - [Step 2: Run the ImportMode](#step-2-run-the-importmode)
      - [Step 3: Run the AIRecommendation Mode](#step-3-run-the-airecommendation-mode)
      - [Step 4: Additionall feature to Run the WebAPI](#step-4-additionall-feature-to-run-the-webapi)
      - [Step 5: Run the UnitTest](#step-5-run-the-unittest)
7. [Dependencies & NuGet Packages](#7-dependencies--nuget-packages)  
8. [Troubleshooting](#8-troubleshooting)

---

## 1 Goal of the Experiment
- **System Development** – Build a high-performance AI recommendation system that can answer user queries from multiple datasets (**Movies**, **Technical Support**, **Documents**).
- **Semantic Search** – Leverage vector embeddings so the system understands the meaning of queries instead of only keyword matching.
- **Intent Classification** – Implement a deterministic intent router to detect user intent and select the correct dataset quickly without using an LLM.
- **Data Architecture** – Architect a scalable persistence layer in a SQL database and perform **cosine similarity search** for fast and relevant information retrieval.
- **RAG Methodology** – Utilize a Retrieval-Augmented Generation (RAG) approach where the AI model generates answers **only** from retrieved data.
- **Efficiency Optimization** – Minimize LLM dependency by using the AI model only for final response generation, summarization, and formatting.
- **Performance Targets** – Achieve low response time and high retrieval accuracy.
- **Multi-Dataset Querying** – Facilitate querying across different datasets within a single unified system.
- **User Interaction** – Incorporate chat history and dataset statistics features for better user interaction and system monitoring.
- **System Benchmarking** – Benchmark the system based on latency, routing accuracy, retrieval accuracy, and system stability.
- **Hybrid Efficacy** – Demonstrate that a hybrid architecture (**Deterministic + Semantic Search + AI**) is faster and more efficient than a fully LLM-based system.

---

## 2 Features
- **Multi-Dataset Support** – The system works with multiple datasets including Movies, Technical Support, and Documents (PDF, DOCX, TXT).
- **Semantic Search (Vector Search)** – Uses embeddings and cosine similarity to find results based on meaning, not just keywords.
- **Metadata Search (Exact Search)** – Supports exact search using structured fields such as title, rating, year, language, country, and genre.
- **Router Agent (Intent Detection)** – A deterministic router that detects user intent and routes queries to the correct search method without using an LLM.
- **Retrieval-Augmented Generation (RAG)** – Retrieves relevant data first, then uses AI to generate the final response.
- **AI Response Generation** – Uses OpenAI to generate summaries, recommendations, and structured responses.
- **Document Summary & Insights** – Can summarize PDF/DOCX/TXT documents and extract key insights.
- **Top-5 Recommendation System** – Retrieves and ranks the most relevant 5 results.
- **Chat History Tracking** – Stores and retrieves previous user queries.
- **Dataset Statistics** – Shows database statistics such as number of movies, documents, and support records.

---

## 3. System Requirements
- **OS**: Windows recommended, but Linux/macOS are possible with a reachable SQL Server.
- **.NET SDK**: **.NET 10**
- **OpenAI API key**:
  - Provided via environment variable (default: `OPENAI_API_KEY`).
- **OCR native dependencies** (for TEXT/PDFs/DOCX parsing in ImportMode):
  - Tesseract + Leptonica native binaries (used by Daenet.DocumentParser)
    
---

## 4. Environment Setup and Installation
### Prerequisites
1. Install **.NET 10 SDK**. 
 - Download: [dotnet.microsoft.com](https://dotnet.microsoft.com/en-us/download)
2. Set your OpenAI key in an environment variable as a User Variable:
   - Windows Search (sysdm.cpl):
     - Variable Name: OPENAI_API_KEY
     - Variable Value: YOUR_KEY_HERE
3. Database Setup
   - The system supports two ways to initialize the database:
     1. Manual setup (recommended for deployment)
       - Run `database_setup.sql` using SQL Server Management Studio or Azure Data Studio.
     2. Automatic setup (development mode)
       - The application will create tables automatically using DbStore.EnsureSchemaAsync().
     
4. Install Tesseract OCR native binaries for document parsing, Set environment variable as a System Variable :
   - Download Windows Installer: [UB-Mannheim Tesseract Wiki](https://github.com/UB-Mannheim/tesseract/wiki)
   - Install Path: `C:\Program Files\Tesseract-OCR`
   - Windows (sysdm.cpl):
     - System Variables > Path > New > C:\Program Files\Tesseract-OCR
5.  Optional if you want to access sql database Install [SQL Server Management Studio](https://learn.microsoft.com/en-us/ssms/install/install)
      - Connect to server using the same connection string details.
      - Name of the database is `embeddingdb` as per the connection string.
        - Tabel Name: *dbo.Documents* & *dbo.Embeddings*
        - Connecting String: Data Source=tcp:fra-uas-server.database.windows.net,1433;Initial Catalog=embeddingdb;Persist Security Info=True;User ID=user4;Password=Db,,S4-123!;Pooling=False;MultipleActiveResultSets=False;Connect Timeout=30;Encrypt=True;TrustServerCertificate=False;Command Timeout=0
  
### Verify Setup 
  Restart your pc after completing install sdk and  setting environment variables to ensure they are loaded in your session. Then run Windows terminal:
  ```
  dotnet --version
  tesseract --version
   ```
It show `dotnet + tesseracr + leptonica version` if installed correctly
## 5. System Architecture Visualization
<p align="center">
  <img src="Outputs/Visualization/System Architecture.png" width="750"/>
  <br/>
  <em>Figure: System Architecture.png</em>
</p>

## 6  Clone the repository and discover the project
### 1. Clone the repository
   ```
  git clone https://github.com/UniversityOfAppliedSciencesFrankfurt/se-cloud-2025-2026.git
  cd se-cloud-2025-2026
  git checkout NextGen_AI
   ```
### 2. Find project folder
   - `se-cloud-2025-2026\Source\ML-25-26-03-AI-Recommendation-Agent-Plugin\AIRecommendation`
   - Open with `AIRecommendation.slnx` in Microsoft Visual Studio
### 3. project structure
   - `Documentation` (Project documentation and guides)
   - `AIRecommendation` (main agent + query mode)
   - `AIRecommendation.Core` (Core logic and processing)
   - `ImportMode` (data folder for dataset, Responsible for: Data Extract, Load, Transform into database )
   - `UnitTest` (tests for All modes)
   - `WebAPI` ( Additional feature to connect Web View via`http://localhost:5252`)
  
### 4. Build the solution to restore dependencies and drive the project: 

   ### Step 1: Dotnet Restore and Build
   ```
  dotnet restore
  dotnet build
   ```
   Make sure all the NuGet packages and dependencies are loaded. This project build in X64 architecture, so ensure your terminal is set to x64 before running the build command.

   ### Step 2: Run the ImportMode
   ```
  dotnet run --project ImportMode
   ```
   The Import Mode is responsible for preparing and structuring all data required by the recommendation system. It acts as the data ingestion and preprocessing pipeline of the project.

   This module reads input from multiple sources, including:
   CSV datasets (Movies, Support Questions)
   Documents (TXT, PDF, DOCX)
      It then performs the following steps:
      - Parsing & Extraction – Uses document parsers (including OCR via Tesseract) to extract raw text.
      - Data Transformation – Converts structured data (CSV rows) into unified text representations.
      - Chunking Preparation – Organizes content for downstream embedding generation.
      - Standardization – Ensures consistent formatting across all data sources.
  The processed output is then passed to the embedding pipeline, where semantic vectors are generated and stored in the database.

  - You can find more details about the Import Mode output here: [ImportModeReadme](ImportModeReadme.md)

   ### Step 3: Run the AIRecommendation Mode
   ```
   dotnet run --project AIRecommendation
   ```
  The AIRecommendation Mode is the interactive execution layer of the project. It is responsible for receiving user queries, understanding their intent, and returning the most relevant results using embedding-based    retrieval.
    This mode works with the processed and stored data generated by Import Mode and performs the following steps:
    - Query Handling – Accepts natural language input from the user.
    - Intent Routing – Uses the AgentRouter to determine which tool or action should handle the request.
    - Embedding Generation – Converts the user query into a semantic vector.
    - Similarity Search – Compares the query vector with stored embeddings using cosine similarity.
    - Response Formatting – Returns ranked recommendations or dataset-based answers in a structured format.

  The AIRecommendation.Core project contains the main logic, including routing, similarity calculation, database access, document formatting, and tool execution.
    
   - You can find more details about the AIRecommendation Mode output here: [AIRecommendationReadme](AIRecommendationReadme.md)

  ### Step 4: Additional feature to Run the WebAPI
   ```
   Select WebAPI from Startup Project/Profile and then click the run button 
   ```
<p align="center">
  <img src="Outputs/Visualization/WebAPI_run_step1.png" width="750"/>
  <br/>
</p>

 - When you run the Web API, it redirects the web browser and opens automatically or opens a browser window in the search box:  http://localhost:5252 
 
   WebAPI and Cloud SQL Server Integration:
   The WebAPI exposes a GET /api/recommend endpoint implemented using ASP.NET Core Controllers, which accepts user queries and processes them through an agent-based architecture. The query is routed via the AgentRouter to the appropriate tool, where it is transformed into a vector using embedding models and compared against stored embeddings using cosine similarity.
   The system retrieves relevant data from a cloud-hosted SQL Server database via DbStore and returns structured results to the client, enabling accurate semantic retrieval beyond traditional keyword-based approachesthe API processes the request, opens a secure connection to the cloud SQL Server, fetches the required data, and returns the result to the client as a JSON response. This design allows the application logic to run locally while using centralised cloud-based data storage.
<p align="center">
  <img src="Outputs/Visualization/WebAPI_Ariceture.png" width="750"/>
  <br/>
  <em>Figure: WebAPI Architecture.png</em>
</p>
    
   - You can find more details about the WebAPI output here: [WebAPIReadme](WebAPIReadme.md)


  ### Step 5: Run the UnitTest
  ```
  dotnet test
  ```
  The UnitTest project contains comprehensive tests for both ImportMode and AIRecommendationMode. It validates the correctness of core components such as cosine similarity calculations, database interactions, routing logic, and resilience behaviors. Running these tests ensures that the system functions as expected under various scenarios and edge cases.
     
   ### Key Testing Areas
   #### Core Logic Testing
   - **AgentRouterTests** → Verifies correct routing of user queries to appropriate tools  
   - **CosineSimilarityTests** → Ensures accurate similarity calculations between vectors  
   - **ChunkerTests** → Validates sentence-aware chunking and overlap behavior  

   #### Data & Import Testing
   - **ImportModelDbStoreTests** → Tests database storage and retrieval operations  
   - **ImportModelImporterTests** → Validates CSV import and data transformation pipeline  

   #### System Integration Testing
   - **IntegrationTests** → Ensures end-to-end system functionality  
   - **RecommendationToolTests** → Validates recommendation output and ranking logic  

   #### Routing & Environment Testing
   - **MetadataRoutingTests** → Tests routing logic for metadata-based queries  
   - **EnvironmentAndServerTests** → Verifies environment setup and server connectivity
   - **BenchmarkTest** → Real query testing, performance evaluation, latency measurement, and retrieval accuracy analysis (Top-1 and Top-5 similarity scores)
   
   - You can find more details about the UnitTest Result output here: [UnitTestReadme](UnitTestReadme.md)

## 7. Dependencies & NuGet Packages
---
| Package                                                     | Version | Purpose                                                        |
| ----------------------------------------------------------- | ------- | -------------------------------------------------------------- |
| **CsvHelper**                                               | 33.1.0  | Reads and parses CSV datasets (Movies, Support Questions)      |
| **Daenet.DocumentParser**                                   | 1.0.4   | Extracts text from documents (TXT, PDF, DOCX) with OCR support |
| **Microsoft.Data.SqlClient**                                | 7.0.0   | Enables connection to SQL Server (including cloud database)    |
| **Microsoft.Extensions.Configuration**                      | 10.0.5  | Core configuration system                                      |
| **Microsoft.Extensions.Configuration.Binder**               | 10.0.5  | Binds configuration to strongly typed objects (AppOptions)     |
| **Microsoft.Extensions.Configuration.EnvironmentVariables** | 10.0.5  | Loads configuration from environment variables                 |
| **Microsoft.Extensions.Configuration.Json**                 | 10.0.5  | Reads configuration from `appsettings.json`                    |
| **Microsoft.Extensions.DependencyInjection**                | 10.0.5  | Provides dependency injection for modular architecture         |
| **Microsoft.Extensions.Logging.Abstractions**               | 10.0.5  | Supports logging interfaces used across the application        |
| **Microsoft.AspNetCore.OpenApi**                            | 10.0.5  | Generates OpenAPI specification for API documentation          |
| **MSTest**                                                  | 4.1.0   | Unit testing framework for validating system components        |

---

## Examples Queries for Testing the AI Recommendation Agent Plugin:
  - Movies Specific Question : You can ask questions like these to get recommendations or information about movies:
    - `Tell me about Gladiator Movies`
    - `Who is the actor of Gladiator Movies`
- Recommendations: You can ask for recommendations based on different datasets:
- `Suggest 5 action movies`
- Support: `My Laptop wifi is not working`
- Documents: `what about Online Tutoring or Skills Coaching`
- File-specific: `What is AI_Models_Comparison_2026.docx?`
---

## 8. Troubleshooting

### Missing OCR native libraries (PDF/DOCX parsing)
- **Symptom:** ImportMode throws an error about missing native OCR libraries (Tesseract/Leptonica).
- **Checks:**
  - Confirm the native libraries are installed and reachable on PATH (or in the expected folder).
  - Ensure `TESSDATA_PREFIX` points to the folder that contains the `tessdata` directory.
  
### Missing OpenAI API Key
- **Symptom:** Runtime exception like `Missing env var: OPENAI_API_KEY`.
- **Checks:**
  - Set the environment variable defined by `OPENAI_API_KEY`.
### .NET 10 preview / SDK mismatch
- **Symptom:** Build fails because the target framework is preview-only or SDK not installed.
- **Checks:**
  - Install the required .NET SDK version matching the project’s target frameworks.
