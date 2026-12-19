using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>A language, framework, tool or practice (car006); its name is unique per user, ignoring case.</summary>
public sealed class Technology : AggregateRoot<Guid>
{
    public const int NameMaxLength = 60;

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Technology() { }

    /// <summary>The caller checks the name is not taken.</summary>
    public static Result<Technology> Create(Guid userId, string name, string category, TimeProvider time)
    {
        var technology = new Technology { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow() };
        var applied = technology.Apply(name, category);
        return applied.IsSuccess ? Result<Technology>.Success(technology) : Result<Technology>.Failure(applied.Errors);
    }

    public Result Update(string name, string category, TimeProvider time)
    {
        var applied = Apply(name, category);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    private Result Apply(string name, string category)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length is 0 or > NameMaxLength || !TechnologyCategories.All.Contains(category))
            return Result.Failure([CareerErrors.InvalidTechnology]);
        (Name, Category) = (trimmed, category);
        return Result.Success();
    }
}
