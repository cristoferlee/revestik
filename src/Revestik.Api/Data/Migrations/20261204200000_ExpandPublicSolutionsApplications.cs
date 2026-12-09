using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Revestik.Api.Data;

#nullable disable
namespace Revestik.Api.Data.Migrations;

[DbContext(typeof(RevestikDbContext))]
[Migration("20261204200000_ExpandPublicSolutionsApplications")]
public partial class ExpandPublicSolutionsApplications : Migration
{
    private const string Table = "PublicSolutionsSections";
    private const string Constraint = "CK_PublicSolutionsSections_Key";

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(name: Constraint, table: Table);
        migrationBuilder.AddCheckConstraint(name: Constraint, table: Table,
            sql: "[Key] IN ('hero','approach','applications','interior-flooring','exterior-flooring','walls-facades','kitchen-furniture','stone-surfaces','cta')");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Do not remove editorial content to make a rollback succeed. SQL Server
        // will also validate every row when the original constraint is restored.
        migrationBuilder.Sql("""
            IF EXISTS (SELECT 1 FROM [PublicSolutionsSections]
                       WHERE [Key] IN ('kitchen-furniture','stone-surfaces'))
                THROW 51001, 'Rollback blocked: expanded Solutions sections contain saved content.', 1;
            """);
        migrationBuilder.DropCheckConstraint(name: Constraint, table: Table);
        migrationBuilder.AddCheckConstraint(name: Constraint, table: Table,
            sql: "[Key] IN ('hero','approach','applications','interior-flooring','exterior-flooring','walls-facades','cta')");
    }
}
