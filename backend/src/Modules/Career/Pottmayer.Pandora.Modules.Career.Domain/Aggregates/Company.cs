using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>A company the user worked at (car002); its positions hang from it.</summary>
public sealed class Company : AggregateRoot<Guid>
{
    public const int NameMaxLength = 120;

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Website { get; private set; }
    public string? Location { get; private set; }
    /// <summary>A Notes page with the long text; Notes owns it.</summary>
    public Guid? NotesPageId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Company() { }

    public static Result<Company> Create(Guid userId, CompanyFields fields, TimeProvider time)
    {
        var company = new Company { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow() };
        var applied = company.Apply(fields);
        return applied.IsSuccess ? Result<Company>.Success(company) : Result<Company>.Failure(applied.Errors);
    }

    public Result Update(CompanyFields fields, TimeProvider time)
    {
        var applied = Apply(fields);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    private Result Apply(CompanyFields fields)
    {
        var name = fields.Name?.Trim() ?? "";
        var website = Text.Optional(fields.Website);
        var location = Text.Optional(fields.Location);
        if (name.Length is 0 or > NameMaxLength || location?.Length > 120 || !Text.IsUrl(website))
            return Result.Failure([CareerErrors.InvalidCompany]);

        (Name, Website, Location, NotesPageId) = (name, website, location, fields.NotesPageId);
        return Result.Success();
    }
}

public sealed record CompanyFields(string Name, string? Website, string? Location, Guid? NotesPageId);
