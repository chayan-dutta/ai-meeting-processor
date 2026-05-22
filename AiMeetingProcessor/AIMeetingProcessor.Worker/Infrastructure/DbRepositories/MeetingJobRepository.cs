using AIMeetingProcessor.Worker.Domain.Entities;
using AIMeetingProcessor.Worker.Infrastructure.JobDatabaseContext;
using Microsoft.EntityFrameworkCore;

namespace AIMeetingProcessor.Worker.Infrastructure.DbRepositories;


public class MeetingJobRepository(MomGeneratorDbContext dbContext) 
    : IMeetingJobRepository
{
    private readonly MomGeneratorDbContext _dbContext = dbContext;

    public async Task AddAsync(MeetingJob job)
    {
        await _dbContext.MeetingJobs.AddAsync(job);
    }

    public async Task<MeetingJob?> GetByIdAsync(Guid id)
    {
        return await _dbContext.MeetingJobs
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<MeetingJob?> GetByStoredFileNameAsync(
        string storedFileName)
    {
        return await _dbContext.MeetingJobs
            .FirstOrDefaultAsync(x =>
                x.StoredFileName == storedFileName);
    }

    public Task UpdateAsync(MeetingJob job)
    {
        _dbContext.MeetingJobs.Update(job);

        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _dbContext.SaveChangesAsync();
    }
}
