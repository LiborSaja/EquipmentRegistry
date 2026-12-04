namespace EquipmentRegistry.DataAccess.Entities;

/// <summary>
/// Equipment category as stored in categories.json. Immutable, like <see cref="Equipment"/>.
/// </summary>
public sealed record Category
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;
}
