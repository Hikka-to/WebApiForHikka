using Microsoft.EntityFrameworkCore.Metadata;
using WebApiForHikka.Domain.Models;

namespace WebApiForHikka.SharedFunction.Filtering.Transforms;

public class SensitiveUserColumnsFilteringTransform : IFilteringTransform
{
    private static readonly HashSet<string> ExcludedUserProperties =
    [
        nameof(User.PasswordHash),
        nameof(User.SecurityStamp),
        nameof(User.ConcurrencyStamp),
        nameof(User.NormalizedEmail),
        nameof(User.NormalizedUserName),
        nameof(User.PhoneNumber),
        nameof(User.PhoneNumberConfirmed),
        nameof(User.TwoFactorEnabled),
        nameof(User.LockoutEnd),
        nameof(User.LockoutEnabled),
        nameof(User.AccessFailedCount),
        nameof(User.Email),
        nameof(User.EmailConfirmed),
        nameof(User.TelegramId),
        nameof(User.TelegramUrl)
    ];

    public IEnumerable<IEnumerable<FilteringItem>> Transform(IEntityType entityType,
        IEnumerable<IEnumerable<FilteringItem>> items)
    {
        return items.Where(path => !path.Any(item =>
            typeof(User).IsAssignableFrom(item.Property.DeclaringType.ClrType) &&
            ExcludedUserProperties.Contains(item.Property.Name)));
    }
}
