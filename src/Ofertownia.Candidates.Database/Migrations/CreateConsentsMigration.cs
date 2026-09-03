using FluentMigrator;
using FluentMigrator.Postgres;

namespace Ofertownia.Candidates.Database.Migrations;

[Migration(2026090302)]
public sealed class CreateConsentsMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Table("consents")
            .WithColumn("candidate_id").AsInt32().NotNullable().PrimaryKey("pk_consents")
                .ForeignKey("fk_consents_candidate_id", "candidates", "id")
            .WithColumn("type").AsString(30).NotNullable().PrimaryKey("pk_consents")
            .WithColumn("granted").AsBoolean().NotNullable()
            .WithColumn("changed_at").AsDateTimeOffset().NotNullable();

        Create.Table("consent_changes")
            .WithColumn("id").AsInt64().NotNullable().PrimaryKey("pk_consent_changes")
                .Identity(PostgresGenerationType.ByDefault)
            .WithColumn("candidate_id").AsInt32().NotNullable()
                .ForeignKey("fk_consent_changes_candidate_id", "candidates", "id")
            .WithColumn("type").AsString(30).NotNullable()
            .WithColumn("granted").AsBoolean().NotNullable()
            .WithColumn("changed_at").AsDateTimeOffset().NotNullable();

        Create.Index("ix_consent_changes_candidate_id")
            .OnTable("consent_changes")
            .OnColumn("candidate_id").Ascending();
    }
}
