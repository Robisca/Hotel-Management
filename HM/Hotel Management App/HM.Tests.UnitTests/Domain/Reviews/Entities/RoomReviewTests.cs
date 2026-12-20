using FluentAssertions;
using HM.Domain.Reviews;
using HM.Domain.Reviews.Entities;
using HM.Domain.Reviews.Events;
using HM.Domain.Reviews.Value_Objects;
using Xunit;

namespace HM.Tests.UnitTests.Domain.Reviews.Entities;

public class RoomReviewTests
{
    private static readonly Comment DefaultComment = new("Title", "Content");

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Create_Should_ReturnFailure_When_RatingIsOutOfRange(int rating)
    {
        // Act
        var result = RoomReview.Create(Guid.NewGuid(), Guid.NewGuid(), DefaultComment, rating, DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ReviewErrors.InvalidRating);
    }

    [Theory]
    [InlineData(RoomReview.MinRating)]
    [InlineData(RoomReview.MaxRating)]
    public void Create_Should_ReturnSuccess_When_RatingIsWithinRange(int rating)
    {
        // Act
        var result = RoomReview.Create(Guid.NewGuid(), Guid.NewGuid(), DefaultComment, rating, DateTime.UtcNow);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Rating.Should().Be(rating);
        result.Value.GetDomainEvents().Should().ContainSingle(e => e is ReviewCreatedDomainEvent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Update_Should_ReturnFailureAndKeepReview_When_RatingIsOutOfRange(int rating)
    {
        // Arrange
        var review = RoomReview.Create(Guid.NewGuid(), Guid.NewGuid(), DefaultComment, 3, DateTime.UtcNow).Value;
        review.ClearDomainEvents();

        // Act
        var result = review.Update(rating, new Comment("New", "New"), DateTime.UtcNow);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ReviewErrors.InvalidRating);
        review.Rating.Should().Be(3);
        review.Comment.Should().Be(DefaultComment);
        review.UpdatedAtUtc.Should().BeNull();
        review.GetDomainEvents().Should().BeEmpty();
    }

    [Fact]
    public void Update_Should_ChangeRatingAndRaiseEvent_When_RatingIsWithinRange()
    {
        // Arrange
        var review = RoomReview.Create(Guid.NewGuid(), Guid.NewGuid(), DefaultComment, 3, DateTime.UtcNow).Value;
        review.ClearDomainEvents();

        // Act
        var result = review.Update(5, new Comment("New", "New"), DateTime.UtcNow);

        // Assert
        result.IsSuccess.Should().BeTrue();
        review.Rating.Should().Be(5);
        review.GetDomainEvents().Should().ContainSingle(e => e is ReviewUpdatedDomainEvent);
    }
}
