using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace CleanBean.Site.Composing;

/// <summary>
/// Provisions the Customers member group and the Public Access entries
/// gating the member area, idempotently, on every boot. In code rather than
/// uSync because uSync has no MemberGroup or PublicAccess handlers, so
/// protection set in the backoffice would not survive a fresh clone.
/// Runs on UmbracoApplicationStarted, which
/// fires after uSync's first-boot import (an ApplicationStarting handler),
/// so the protected nodes provably exist by then on the same boot.
/// </summary>
public class MembershipProvisioningComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, MembershipProvisioningHandler>();
}

public class MembershipProvisioningHandler : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private static readonly (string Name, Guid Key)[] ProtectedPages =
    [
        ("Dashboard", Constants.CleanBeanContent.DashboardPage),
        ("Messages", Constants.CleanBeanContent.MessagesPage),
        ("Your Usual", Constants.CleanBeanContent.UsualOrderPage),
        ("Place Order", Constants.CleanBeanContent.PlaceOrderPage),
    ];

    private readonly IRuntimeState _runtimeState;
    private readonly IMemberGroupService _memberGroupService;
    private readonly IPublicAccessService _publicAccessService;
    private readonly IContentService _contentService;
    private readonly ILogger<MembershipProvisioningHandler> _logger;

    public MembershipProvisioningHandler(
        IRuntimeState runtimeState,
        IMemberGroupService memberGroupService,
        IPublicAccessService publicAccessService,
        IContentService contentService,
        ILogger<MembershipProvisioningHandler> logger)
    {
        _runtimeState = runtimeState;
        _memberGroupService = memberGroupService;
        _publicAccessService = publicAccessService;
        _contentService = contentService;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (_runtimeState.Level != Umbraco.Cms.Core.RuntimeLevel.Run)
        {
            _logger.LogInformation(
                "Membership provisioning skipped: runtime level is {Level}, not Run.", _runtimeState.Level);
            return;
        }

        // On a fresh-install boot (Umbraco 19, SQLite) the startup rebuild of the
        // Umbraco Search indexes can hold the database write lock for ~30s, and a
        // write here then fails with "database is locked". Measured on 1 of 10
        // cold boots, which left the member area unprotected until the next
        // restart. Both steps are idempotent, so retry the
        // whole thing on a lock error until the lock is free.
        // Never let provisioning take the site down: log and move on.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await EnsureCustomersGroupAsync();
                await EnsurePublicAccessAsync();
                return;
            }
            catch (Exception ex) when (StartupDatabase.IsLocked(ex) && attempt < MaxAttempts)
            {
                _logger.LogWarning(
                    "Membership provisioning hit a locked database (attempt {Attempt} of {MaxAttempts}); retrying in {Delay}s.",
                    attempt, MaxAttempts, RetryDelay.TotalSeconds);
                await Task.Delay(RetryDelay, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Membership provisioning failed: member-area protection may be incomplete.");
                return;
            }
        }
    }

    private const int MaxAttempts = 12;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    private async Task EnsureCustomersGroupAsync()
    {
        IMemberGroup? group = await _memberGroupService.GetByNameAsync(Constants.CleanBeanContent.CustomersGroup);
        if (group is not null)
        {
            _logger.LogInformation("Membership provisioning: member group '{Group}' already exists.", group.Name);
            return;
        }

        var created = await _memberGroupService.CreateAsync(new MemberGroup { Name = Constants.CleanBeanContent.CustomersGroup });
        if (created.Success)
        {
            _logger.LogInformation("Membership provisioning: created member group '{Group}'.", Constants.CleanBeanContent.CustomersGroup);
        }
        else
        {
            _logger.LogError(
                "Membership provisioning: creating member group '{Group}' failed with {Status}.",
                Constants.CleanBeanContent.CustomersGroup, created.Status);
        }
    }

    private async Task EnsurePublicAccessAsync()
    {
        // Resolved via IContentService (the database, not NuCache) so this
        // is safe right after a first-boot uSync import, before the
        // published cache is warm.
        if (_contentService.GetById(Constants.CleanBeanContent.LoginPage) is null)
        {
            _logger.LogWarning(
                "Membership provisioning: login page {Key} not found, skipping Public Access entries.",
                Constants.CleanBeanContent.LoginPage);
            return;
        }

        foreach ((string name, Guid key) in ProtectedPages)
        {
            if (_contentService.GetById(key) is null)
            {
                _logger.LogWarning(
                    "Membership provisioning: protected page '{Name}' ({Key}) not found, skipping.", name, key);
                continue;
            }

            // Treats both a failed attempt and a null entry as "no entry yet".
            var existing = await _publicAccessService.GetEntryByContentKeyWithoutAncestorsAsync(key);
            if (existing.Success && existing.Result is not null)
            {
                _logger.LogInformation("Membership provisioning: '{Name}' is already protected.", name);
                continue;
            }

            var entry = new PublicAccessEntrySlim
            {
                ContentId = key,
                MemberGroupNames = [Constants.CleanBeanContent.CustomersGroup],
                LoginPageId = Constants.CleanBeanContent.LoginPage,
                ErrorPageId = Constants.CleanBeanContent.LoginPage,
            };

            Attempt<PublicAccessEntry?, PublicAccessOperationStatus> created = await _publicAccessService.CreateAsync(entry);
            if (created.Success)
            {
                _logger.LogInformation(
                    "Membership provisioning: protected '{Name}' for group '{Group}'.",
                    name, Constants.CleanBeanContent.CustomersGroup);
            }
            else
            {
                _logger.LogError(
                    "Membership provisioning: protecting '{Name}' failed with {Status}.", name, created.Status);
            }
        }
    }
}
