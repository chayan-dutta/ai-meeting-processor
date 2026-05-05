using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Domain.Interfaces;

/// <summary>
/// 
/// </summary>
public interface ISummarizer
{
    /// <summary>
    /// 
    /// </summary>
    /// <param name="context"></param>
    /// <returns></returns>
    Task<string> SummarizeAsync(ProcessingContext context);
}