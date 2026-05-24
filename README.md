# AI Meeting Processor (MOM Generation)

## Project Overview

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

- mp4
- mkv
- mov
- mp3
- wav

---

## 2. Audio Extraction

FFmpeg extracts audio from the uploaded video.

Example:

```bash
ffmpeg -i input.mp4 -vn -acodec pcm_s16le -ar 16000 -ac 1 output.wav
```

---

## 3. Transcription

Whisper converts the extracted audio into meeting transcripts.

---

## 4. Summarization

The transcript is sent to a local LLM through Ollama.

Generated outputs:

- Meeting summary
- Action items
- Key discussion points
- Decisions and risks

---

## 5. Persistence

Processed meeting data is stored in PostgreSQL.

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

Choose: ffmpeg-n7.1-latest-win64-gpl-7.1.zip and download.

Extract to:

```
C:\ffmpeg
```

Add to PATH:

```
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