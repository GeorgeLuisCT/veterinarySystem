using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace VetSaas.Shared.Infrastructure.Persistence;

/// <summary>Genera el id al agregar la entidad (no en la base): UUID v7 de <see cref="Ids.New"/>.</summary>
public sealed class UuidV7ValueGenerator : ValueGenerator<Guid>
{
    public override bool GeneratesTemporaryValues => false;
    public override Guid Next(EntityEntry entry) => Ids.New();
}

public static class UuidV7Keys
{
    /// <summary>
    /// Toda clave primaria simple de tipo <see cref="Guid"/> que no sea a la vez clave foránea se genera en la aplicación con
    /// UUID v7 (ADR 0003 §8). Las tablas puente (clave compuesta) y las uno-a-uno que comparten id no se tocan.
    /// </summary>
    public static void Apply(ModelBuilder modelBuilder)
    {
        foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes().Where(t => !t.IsOwned()))
        {
            IMutableKey? key = entityType.FindPrimaryKey();
            if (key is null || key.Properties.Count != 1) continue;
            IMutableProperty property = key.Properties[0];
            if (property.ClrType != typeof(Guid) || property.IsForeignKey()) continue;
            property.ValueGenerated = ValueGenerated.OnAdd;
            property.SetValueGeneratorFactory((_, _) => new UuidV7ValueGenerator());
        }
    }
}
