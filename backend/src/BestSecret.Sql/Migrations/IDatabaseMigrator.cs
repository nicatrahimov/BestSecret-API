namespace BestSecret.Sql.Migrations;

public interface IDatabaseMigrator
{
    /// <summary>Applies pending migrations. Throws <see cref="InvalidOperationException"/> with the DbUp error when a script fails.</summary>
    void Migrate();
}
