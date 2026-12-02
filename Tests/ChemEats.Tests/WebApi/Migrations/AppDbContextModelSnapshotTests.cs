using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using WebApi.Routes.Obligations;

namespace ChemEats.Tests.WebApi.Migrations;

// Like "dotnet ef migrations has-pending-model-changes", limited to the obligation tables: the snapshot has an
// older, unrelated difference on Meals.Price_Amount (EF 10 snapshot vs EF 11 model).
public class AppDbContextModelSnapshotTests
{
    [Fact]
    public void Snapshot_WhenComparedToFirebirdModel_ShouldHaveNoPendingObligationChanges()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseFirebird("database=localhost:unused.fdb;user=unused;password=unused")
            .Options;
        using AppDbContext context = new(options);

        Type snapshotType = typeof(AdminObligationTypesEndpoints).Assembly.GetType("WebApi.Migrations.AppDbContextModelSnapshot")
            ?? throw new InvalidOperationException("Model snapshot not found.");
        ModelSnapshot snapshot = (ModelSnapshot)Activator.CreateInstance(snapshotType, nonPublic: true)!;

        IModel snapshotModel = snapshot.Model;
        if (snapshotModel is IMutableModel mutableModel)
            snapshotModel = mutableModel.FinalizeModel();
        snapshotModel = context.GetService<IModelRuntimeInitializer>().Initialize(snapshotModel);

        IMigrationsModelDiffer differ = context.GetService<IMigrationsModelDiffer>();
        IModel currentModel = context.GetService<IDesignTimeModel>().Model;

        IReadOnlyList<MigrationOperation> differences = differ.GetDifferences(
            snapshotModel.GetRelationalModel(),
            currentModel.GetRelationalModel())
            .Where(TouchesObligationTables)
            .ToList();

        Assert.True(differences.Count == 0,
            "Pending model changes: " + string.Join(", ", differences.Select(Describe)));
    }

    private static readonly string[] ObligationTables = ["ObligationTypes", "OtherObligations", "EmployeeOblIdentifiers"];

    private static bool TouchesObligationTables(MigrationOperation operation) =>
        operation switch
        {
            ColumnOperation column => ObligationTables.Contains(column.Table),
            TableOperation table => ObligationTables.Contains(table.Name),
            CreateIndexOperation index => ObligationTables.Contains(index.Table),
            DropIndexOperation index => ObligationTables.Contains(index.Table ?? string.Empty),
            AddForeignKeyOperation foreignKey => ObligationTables.Contains(foreignKey.Table),
            DropForeignKeyOperation foreignKey => ObligationTables.Contains(foreignKey.Table),
            DropTableOperation table => ObligationTables.Contains(table.Name),
            _ => true
        };

    private static string Describe(MigrationOperation operation) =>
        operation switch
        {
            ColumnOperation column => $"{operation.GetType().Name} {column.Table}.{column.Name}",
            TableOperation table => $"{operation.GetType().Name} {table.Name}",
            _ => operation.GetType().Name
        };
}
