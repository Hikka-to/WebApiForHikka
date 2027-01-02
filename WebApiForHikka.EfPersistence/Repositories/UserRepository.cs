using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Application.Users;
using WebApiForHikka.Constants.Models.Users;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.EfPersistence.Data;

namespace WebApiForHikka.EfPersistence.Repositories;

public class UserRepository(
    HikkaDbContext dbContext,
    UserManager<User> userManager
) : CrudRepository<User>(dbContext), IUserRepository
{
    protected override IQueryable<User> ApplyIncludes(IQueryable<User> query)
    {
        return query
            .Include(u => u.UserSetting)
            .Include(u => u.Roles);
    }

    public async Task<User?> AuthenticateUserAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
            return null;

        if (await userManager.IsLockedOutAsync(user))
            return null;

        if (await userManager.IsInRoleAsync(user, UserStringConstants.BannedRole))
            return null;

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return user;
    }

    public async Task<User?> AuthenticateUserWithAdminRoleAsync(string email, string password,
        CancellationToken cancellationToken)
    {
        var user = await AuthenticateUserAsync(email, password, cancellationToken);
        if (user is null)
            return null;

        if (!await userManager.IsInRoleAsync(user, UserStringConstants.AdminRole))
            return null;

        return user;
    }

    public async Task<Guid> RegisterAsync(User model, string password, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var now = DateTime.UtcNow;
        model.UpdatedAt = now;
        model.CreatedAt = now;
        model.LastSeenAt = now;
        model.PasswordHash = null;

        var result = await userManager.CreateAsync(model, password);
        if (!result.Succeeded)
            throw CreateIdentityException("registration", result);

        return model.Id;
    }

    public override async Task<Guid> AddAsync(User model, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        model.UpdatedAt = now;
        model.CreatedAt = now;
        model.LastSeenAt = now;

        var result = await userManager.CreateAsync(model);
        if (!result.Succeeded)
            throw CreateIdentityException("creation", result);

        return model.Id;
    }

    public override async Task UpdateAsync(User model, CancellationToken cancellationToken)
    {
        var entity = await DbContext.Set<User>()
            .FirstOrDefaultAsync(e => e.Id == model.Id, cancellationToken);
        if (entity is null)
            return;

        entity.Email = model.Email;
        entity.Name = model.Name;
        entity.AvatarPath = model.AvatarPath;
        entity.BackdropPath = model.BackdropPath;
        entity.TelegramId = model.TelegramId;
        entity.Description = model.Description;
        entity.TelegramUrl = model.TelegramUrl;
        entity.StatusIcon = model.StatusIcon;
        entity.StatusText = model.StatusText;
        entity.AllowAdult = model.AllowAdult;
        entity.LastSeenAt = model.LastSeenAt;
        entity.UpdatedAt = DateTime.UtcNow;

        var result = await userManager.UpdateAsync(entity);
        if (!result.Succeeded)
            throw CreateIdentityException("update", result);
    }

    private static InvalidOperationException CreateIdentityException(string operation, IdentityResult result)
    {
        var errors = string.Join("; ", result.Errors.Select(e => e.Description));
        return new InvalidOperationException(
            string.IsNullOrWhiteSpace(errors)
                ? $"User {operation} failed."
                : $"User {operation} failed: {errors}");
    }

    public async Task<bool> CheckIfUserWithTheEmailIsAlreadyExistAsync(string email,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = userManager.NormalizeEmail(email);
        return await DbContext.Set<User>()
            .AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
    }

    public bool CheckIfUserWithTheEmailIsAlreadyExist(string email)
    {
        var normalizedEmail = userManager.NormalizeEmail(email);
        return DbContext.Set<User>()
            .Any(u => u.NormalizedEmail == normalizedEmail);
    }

    public async Task<bool> CheckIfUserWithTheUserNameIsAlreadyExistAsync(string username,
        CancellationToken cancellationToken)
    {
        var normalizedUserName = userManager.NormalizeName(username);
        return await DbContext.Set<User>()
            .AnyAsync(u => u.NormalizedUserName == normalizedUserName, cancellationToken);
    }

    public bool CheckIfUserWithTheUserNameIsAlreadyExist(string username)
    {
        var normalizedUserName = userManager.NormalizeName(username);
        return DbContext.Set<User>()
            .Any(u => u.NormalizedUserName == normalizedUserName);
    }
}