using FluentMigrator;

namespace Ofertownia.Candidates.Database.Migrations;

[Migration(2026110501)]
public sealed class AddCandidatesLastActivityIndexMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Index("ix_candidates_last_activity_at")
            .OnTable("candidates")
            .OnColumn("last_activity_at").Ascending();
    }
}
