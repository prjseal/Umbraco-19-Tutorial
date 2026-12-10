using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace CleanBean.Site.Persistence;

// Clean Bean's own tables. They live in the same database as Umbraco (SQLite
// here) and are created by the migration plan in Migrations/. Each class is
// both the table definition (Create.Table<T>() reads these attributes) and
// the row type NPoco reads and writes.

/// <summary>A message sent through the Contact page's form.</summary>
[TableName(TableName)]
[PrimaryKey("id", AutoIncrement = true)]
[ExplicitColumns]
public class ContactSubmissionDto
{
    public const string TableName = "cleanBeanContactSubmission";

    [Column("id")]
    [PrimaryKeyColumn(AutoIncrement = true)]
    public int Id { get; set; }

    [Column("name")]
    [Length(200)]
    public string Name { get; set; } = string.Empty;

    [Column("email")]
    [Length(254)]
    public string Email { get; set; } = string.Empty;

    [Column("message")]
    [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
    public string Message { get; set; } = string.Empty;

    [Column("createdUtc")]
    public DateTime CreatedUtc { get; set; }
}
