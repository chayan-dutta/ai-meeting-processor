using AIMeetingProcessor.Worker.Application;
using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;
using AIMeetingProcessor.Worker.Infrastructure.Audio;
using AIMeetingProcessor.Worker.Infrastructure.FileHandling;
using AIMeetingProcessor.Worker.Infrastructure.Summarization;
using AIMeetingProcessor.Worker.Infrastructure.Transcription;
using AIMeetingProcessor.Worker.Services;

var builder = WebApplication.CreateBuilder(args);

// -------------------------------------
// Configuration Binding
// -------------------------------------

/*builder.Services.Configure<StoragePaths>(
    builder.Configuration.GetSection("StoragePaths"));

builder.Services.Configure<TranscriptionOptions>(
    builder.Configuration.GetSection("Transcription"));*/

// -------------------------------------
// Logging (default is fine for MVP)
// -------------------------------------

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// -------------------------------------
// HttpClient (for Ollama)
// -------------------------------------

builder.Services.AddHttpClient<ISummarizer, OllamaSummarizer>(client =>
{
    client.BaseAddress = new Uri("http://localhost:11434");
    client.Timeout = TimeSpan.FromMinutes(5);
});

// -------------------------------------
// Dependency Injection
// -------------------------------------

builder.Services.AddSingleton<IFileHandler, FileHandler>();
builder.Services.AddSingleton<IAudioExtractor, FfmpegAudioExtractor>();
builder.Services.AddSingleton<ITranscriber, WhisperTranscriber>();

builder.Services.AddSingleton<IPipelineOrchestrator, PipelineOrchestrator>();

// -------------------------------------
// Background Service
// -------------------------------------

builder.Services.AddHostedService<FileWatcherService>();

// -------------------------------------
// Controllers (optional but ready)
// -------------------------------------

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// -------------------------------------
// Build App
// -------------------------------------

var app = builder.Build();

// -------------------------------------
// Middleware Pipeline
// -------------------------------------

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();