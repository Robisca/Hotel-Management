using HM.Domain.Abstractions;
using HM.Domain.Reviews;
using HM.Domain.Reviews.Abstractions;
using HM.Domain.Reviews.Entities;
using Microsoft.EntityFrameworkCore;

namespace HM.Infrastructure.Repositories;

/// <summary>
///     Repository for managing review entities.
/// </summary>
public sealed class ReviewRepository : IReviewRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ReviewRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void AddReview(RoomReview review, CancellationToken cancellationToken = default)
    {
        _dbContext.Reviews.Add(review);
    }

    public async Task<Result<List<RoomReview>>> GetRoomReviews(Guid roomId,
        CancellationToken cancellationToken = default)
    {
        var reviews = await _dbContext.Reviews
            .Where(r => r.RoomId == roomId)
            .ToListAsync(cancellationToken);

        // Domain events are published before the changes are saved (see ApplicationDbContext.SaveChangesAsync),
        // so a review added in this unit of work is not in the database yet and the query above misses it.
        // The room rating is recalculated from this list in that window, so the new review must be included.
        // (Modified reviews need nothing: the query returns the tracked instances with their new values.)
        var addedReviews = _dbContext.ChangeTracker.Entries<RoomReview>()
            .Where(entry => entry.State == EntityState.Added && entry.Entity.RoomId == roomId)
            .Select(entry => entry.Entity);
        reviews.AddRange(addedReviews);

        return Result.Success(reviews);
    }

    public async Task<Result<RoomReview>> GetReview(Guid reviewId, CancellationToken cancellationToken = default)
    {
        var review = await _dbContext.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
        if (review is null) return Result.Failure<RoomReview>(ReviewErrors.NotFound);

        return Result.Success(review);
    }

    public async Task<Result<List<RoomReview>>> GetUserReviews(Guid userId,
        CancellationToken cancellationToken = default)
    {
        var reviews = await _dbContext.Reviews
            .Where(r => r.UserId == userId)
            .ToListAsync(cancellationToken);

        return Result.Success(reviews);
    }
}