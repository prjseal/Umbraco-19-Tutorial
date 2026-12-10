using Umbraco.Cms.Infrastructure.Migrations;

namespace CleanBean.Site.Persistence.Migrations;

public class AddContactSubmissionTable : AsyncMigrationBase
{
    public AddContactSubmissionTable(IMigrationContext context) : base(context) { }

    protected override Task MigrateAsync()
    {
        if (!TableExists(ContactSubmissionDto.TableName))
        {
            Create.Table<ContactSubmissionDto>().Do();
        }

        return Task.CompletedTask;
    }
}
