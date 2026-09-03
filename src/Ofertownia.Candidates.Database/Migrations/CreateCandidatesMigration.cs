using FluentMigrator;
using FluentMigrator.Postgres;

namespace Ofertownia.Candidates.Database.Migrations;

[Migration(2026090301)]
public sealed class CreateCandidatesMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Table("candidates")
            .WithColumn("id").AsInt32().NotNullable().PrimaryKey("pk_candidates")
                .Identity(PostgresGenerationType.ByDefault)
            .WithColumn("first_name").AsString(60).NotNullable()
            .WithColumn("last_name").AsString(60).NotNullable()
            .WithColumn("email").AsString(120).Nullable()
            .WithColumn("phone").AsString(30).Nullable()
            .WithColumn("city").AsString(60).Nullable()
            .WithColumn("headline").AsString(120).Nullable()
            .WithColumn("experience").AsString(4000).Nullable()
            .WithColumn("skills").AsCustom("text[]").NotNullable().WithDefaultValue("{}")
            .WithColumn("created_at").AsDateTimeOffset().NotNullable()
            .WithColumn("updated_at").AsDateTimeOffset().NotNullable()
            .WithColumn("last_activity_at").AsDateTimeOffset().NotNullable()
            .WithColumn("anonymized_at").AsDateTimeOffset().Nullable();

        Execute.Sql("alter table candidates alter column id set start with 5001 restart");
    }
}
