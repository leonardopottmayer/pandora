namespace Pottmayer.Pandora.Modules.Files.Domain.Entities;

/// <summary>One of the user's tags in Files (fil010). Library files carry them now; catalog entries later.</summary>
public sealed class Tag
{
    public const int NameMaxLength = 50;
    public const int ColorMaxLength = 20;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Color { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Tag() { }

    public static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= NameMaxLength;

    public static bool IsValidColor(string? color) => color is null || color.Length <= ColorMaxLength;

    public static Tag Create(Guid userId, string name, string? color, DateTimeOffset createdAt) =>
        new() { Id = Guid.CreateVersion7(), UserId = userId, Name = name.Trim(), Color = color, CreatedAt = createdAt };

    public void Update(string name, string? color)
    {
        Name = name.Trim();
        Color = color;
    }
}
