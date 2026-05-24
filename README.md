````markdown
# AI Meeting Processor (MOM Generation)

## Table of Contents

- [Project Overview](#project-overview)
- [Tech Stack](#tech-stack)
- [High Level Architecture](#high-level-architecture)
- [Project Flow](#project-flow)
- [Fault Tolerance & Resume Capability](#fault-tolerance--resume-capability)
- [API Endpoints](#api-endpoints)
- [Local Development Setup](#local-development-setup)
  - [Install Visual Studio 2022](#install-visual-studio-2022)
  - [Install PostgreSQL](#install-postgresql)
  - [Install FFmpeg](#install-ffmpeg)
  - [Install Ollama](#install-ollama)
  - [Install Whisper](#install-whisper)
- [Configure Database](#configure-database)
- [Apply Database Migrations](#apply-database-migrations)
- [Run the Application](#run-the-application)
- [Current Limitations](#current-limitations)
- [Future Enhancements](#future-enhancements)
- [Sample Output](#sample-output)
- [License](#license)

---

# Project Overview

AI Meeting Processor is a local AI-powered Meeting Minutes (MOM) generation system.

The application processes meeting recordings by:

1. Extracting audio from video files
2. Transcribing speech into text using Whisper
3. Generating summaries and action items using local LLMs through Ollama
4. Storing processed data in PostgreSQL

The project is designed to work fully on local machines without relying on cloud AI services.

---

# Tech Stack

| Layer | Technology |
|---|---|
| Backend | .NET 8 |
| Database | PostgreSQL |
| AI Runtime | Ollama |
| Transcription | Whisper |
| Media Processing | FFmpeg |
| ORM | Entity Framework Core |

---

# High Level Architecture

```text
Meeting Recording
        ↓
   File Watcher
        ↓
  Audio Extraction
      (FFmpeg)
        ↓
   Transcription
     (Whisper)
        ↓
    Summarization
      (Ollama)
        ↓
    PostgreSQL
```

---

# Project Flow

## 1. File Detection

The worker continuously watches configured folders for new meeting recordings.

Supported formats:

- mp4 (as of now)

Every detected file creates a processing job entry in PostgreSQL.

---

## 2. Audio Extraction

FFmpeg extracts audio from the uploaded video.

Example:

```bash
ffmpeg -i input.mp4 -vn -acodec pcm_s16le -ar 16000 -ac 1 output.wav
```

The extraction status is stored in the database.

---

## 3. Transcription

Whisper converts the extracted audio into meeting transcripts.

Generated transcripts are persisted in PostgreSQL.

The transcription status is continuously updated in the database.

---

## 4. Summarization

The transcript is sent to a local LLM through Ollama.

Generated outputs:

- Meeting summary
- Action items
- Key discussion points
- Decisions and risks

The summarization status and generated MOM are stored in PostgreSQL.

---

## 5. Persistence

Processed meeting data is stored in PostgreSQL.

Stored data includes:

- Processing status
- Transcript
- Summary
- Action items
- Error information
- Processing timestamps

---

# Fault Tolerance & Resume Capability

The application supports resumable processing.

Each processing step updates its status in PostgreSQL.  
If the service crashes or stops unexpectedly, processing resumes from the last successful stage during the next execution.

Example:

```text
Video Uploaded
    ↓
Audio Extracted Successfully
    ↓
Application Crashed
```

On the next startup:

```text
Worker detects unfinished job
    ↓
Starts directly from Transcription
```

This prevents reprocessing already completed stages and improves reliability for long-running jobs.

---

# API Endpoints

## Upload Recording

```http
POST /api/meetings/upload
```

Uploads a meeting recording for processing.

---

## Get Job Status

```http
GET /api/meetings/{jobId}/status
```

Returns the current processing status.

Example statuses:

- Pending
- AudioExtracted
- Transcribing
- Summarizing
- Completed
- Failed

---

## Get Transcript

```http
GET /api/meetings/{jobId}/transcript
```

Returns the generated transcript for the meeting.

---

## Get Meeting Summary

```http
GET /api/meetings/{jobId}/summary
```

Returns the generated MOM summary and action items.

---

# Local Development Setup

## Prerequisites

Install the following:

- Visual Studio 2022
- .NET 8 SDK
- PostgreSQL
- FFmpeg
- Ollama
- Python
- Whisper

---

# Install Visual Studio 2022

Download:

https://visualstudio.microsoft.com/vs/

Required workloads:

- ASP.NET and web development
- .NET desktop development

Verify:

```bash
dotnet --version
```

---

# Install PostgreSQL

Download:

https://www.postgresql.org/download/

Keep default port:

```text
5432
```

Verify:

```bash
psql --version
```

---

# Install FFmpeg

Download:

https://github.com/BtbN/FFmpeg-Builds/releases

Choose:

```text
ffmpeg-n7.1-latest-win64-gpl-7.1.zip
```

Extract to:

```text
C:\ffmpeg
```

Add to PATH:

```text
C:\ffmpeg\bin
```

Verify:

```bash
ffmpeg -version
```

---

# Install Ollama

Download:

https://ollama.com/

Verify:

```bash
ollama --version
```

Pull model:

```bash
ollama pull qwen2.5:3b
```

Run:

```bash
ollama serve
```

---

# Install Whisper

Install Python first:

https://www.python.org/downloads/

Install Whisper:

```bash
pip install openai-whisper
pip install torch
```

Verify:

```bash
whisper --help
```

---

# Configure Database

Update `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=AIMeetingProcessor;Username=postgres;Password=yourpassword"
  }
}
```

---

# Apply Database Migrations

```bash
dotnet ef database update
```

---

# Run the Application

## Start API

```bash
dotnet run --project AIMeetingProcessor.API
```

## Start Worker

```bash
dotnet run --project AIMeetingProcessor.Worker
```

---

# Current Limitations

- Long transcripts may reduce summary quality on smaller local models
- No speaker diarization yet
- CPU-based transcription can be slow
- Large meetings require transcript chunking
- No real-time transcription support
- Limited UI/dashboard support

---

# Future Enhancements

- Speaker diarization
- Real-time meeting processing
- Better chunking and summary merging
- Multi-language support
- Web dashboard
- Email notifications
- Vector search and RAG support
- Docker deployment
- Distributed background processing

---

# Sample Output

```text
Meeting Summary:
Sprint progress was reviewed and authentication issues were identified.

Action Items:
- Fix token management issue
- Review authentication flow
- Prepare release checklist
```

---


