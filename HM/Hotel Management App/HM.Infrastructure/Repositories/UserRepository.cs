using System.Linq.Expressions;
using HM.Domain.Abstractions;
using HM.Domain.Users;
using HM.Domain.Users.Abstractions;
using HM.Domain.Users.Entities;
using HM.Domain.Users.Value_Objects;
using Microsoft.EntityFrameworkCore;

namespace HM.Infrastructure.Repositories;

/// <summary>
///     Repository for managing user entities.
/// </summary>
internal sealed class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _dbContext;

    public UserRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<User>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (user is null)
            return Result.Failure<User>(UserErrors.NotFound);

        return Result.Success(user);
    }

    public async Task<bool> IsEmailUniqueAsync(Email email, CancellationToken cancellationToken = default)
    {
        return !await _dbContext.Users.AnyAsync(HasEmail(email), cancellationToken);
    }

    public async Task<Result<User>> GetByEmailAsync(Email email, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(HasEmail(email), cancellationToken);

        if (user is null)
            return Result.Failure<User>(UserErrors.NotFound);

        return Result.Success(user);
    }

    public void Add(User user)
    {
        _dbContext.Users.Add(user);
    }

    /// <summary>
    ///     Matches users with exactly this email address. <see cref="Email" /> is stored as two columns, the part
    ///     before the @ and the domain, so both must be compared: "ion@gmail.com" and "ion@yahoo.com" are different.
    /// </summary>
    private static Expression<Func<User, bool>> HasEmail(Email email)
    {
        return u => u.Contact.Email.Value == email.Value && u.Contact.Email.Domain == email.Domain;
    }
}