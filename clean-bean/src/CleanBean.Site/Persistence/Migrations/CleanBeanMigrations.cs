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

public class AddOrderTable : AsyncMigrationBase
{
    public AddOrderTable(IMigrationContext context) : base(context) { }

    protected override Task MigrateAsync()
    {
        if (!TableExists(OrderDto.TableName))
        {
            Create.Table<OrderDto>().Do();
        }

        return Task.CompletedTask;
    }
}

public class AddMessageTable : AsyncMigrationBase
{
    public AddMessageTable(IMigrationContext context) : base(context) { }

    protected override Task MigrateAsync()
    {
        if (!TableExists(MessageDto.TableName))
        {
            Create.Table<MessageDto>().Do();
        }

        return Task.CompletedTask;
    }
}
