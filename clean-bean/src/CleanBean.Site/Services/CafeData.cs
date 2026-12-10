using CleanBean.Site.Persistence;
using NPoco;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace CleanBean.Site.Services;

// Small services over Clean Bean's own tables. Each call opens an Umbraco
// scope (a unit of work on Umbraco's own database connection and
// transaction) and completes it when it writes. Every member-facing method
// takes the member's key and only ever touches that member's rows.

public class ContactService
{
    private readonly IScopeProvider _scopeProvider;

    public ContactService(IScopeProvider scopeProvider) => _scopeProvider = scopeProvider;

    public ContactSubmissionDto Add(string name, string email, string message)
    {
        var row = new ContactSubmissionDto
        {
            Name = name,
            Email = email,
            Message = message,
            CreatedUtc = DateTime.UtcNow,
        };

        using IScope scope = _scopeProvider.CreateScope();
        scope.Database.Insert(row);
        scope.Complete();
        return row;
    }
}
