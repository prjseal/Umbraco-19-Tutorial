using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace CleanBean.Site.Composing;

/// <summary>
/// Gives the backoffice's Café section (the staff inbox) to the people who
/// should see it, on every boot and idempotently: a "Café staff" user group
/// with the Café section only, plus the section on the Administrators group.
/// In code for the same reason as the Customers member group: uSync's core
/// handlers don't carry user groups, so a fresh install would lose them.
///
/// When CleanBean:DemoStaffUser is configured (appsettings.Development.json
/// only), it also creates a staff login in that group, so recordings and
/// tests never need the admin account.
/// </summary>
public class CafeStaffProvisioningComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, CafeStaffProvisioningHandler>();
}

public class CafeStaffProvisioningHandler : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private const int MaxAttempts = 12;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    private readonly IRuntimeState _runtimeState;
    private readonly IUserGroupService _userGroupService;
    private readonly IUserService _userService;
    private readonly IShortStringHelper _shortStringHelper;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CafeStaffProvisioningHandler> _logger;

    public CafeStaffProvisioningHandler(
        IRuntimeState runtimeState,
        IUserGroupService userGroupService,
        IUserService userService,
        IShortStringHelper shortStringHelper,
        IConfiguration configuration,
        ILogger<CafeStaffProvisioningHandler> logger)
    {
        _runtimeState = runtimeState;
        _userGroupService = userGroupService;
        _userService = userService;
        _shortStringHelper = shortStringHelper;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (_runtimeState.Level != RuntimeLevel.Run)
        {
            return;
        }

        // Same startup SQLite lock race as membership provisioning: retry the
        // whole (idempotent) job while the index rebuild holds the write lock.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                IUserGroup? staff = await EnsureStaffGroupAsync();
                await EnsureAdminsHaveSectionAsync();
                if (staff is not null)
                {
                    await EnsureDemoStaffUserAsync(staff);
                }

                return;
            }
            catch (Exception ex) when (StartupDatabase.IsLocked(ex) && attempt < MaxAttempts)
            {
                _logger.LogWarning(
                    "Café staff provisioning hit a locked database (attempt {Attempt} of {MaxAttempts}); retrying in {Delay}s.",
                    attempt, MaxAttempts, RetryDelay.TotalSeconds);
                await Task.Delay(RetryDelay, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Café staff provisioning failed. The Café section may not be visible to staff.");
                return;
            }
        }
    }

    private async Task<IUserGroup?> EnsureStaffGroupAsync()
    {
        IUserGroup? group = await _userGroupService.GetAsync(Constants.CafeSection.StaffGroupAlias);
        if (group is not null)
        {
            if (!group.AllowedSections.Contains(Constants.CafeSection.Alias))
            {
                group.AddAllowedSection(Constants.CafeSection.Alias);
                await _userGroupService.UpdateAsync(group, Umbraco.Cms.Core.Constants.Security.SuperUserKey);
            }

            _logger.LogInformation("Café staff provisioning: user group '{Group}' already exists.", group.Name);
            return group;
        }

        var created = new UserGroup(_shortStringHelper)
        {
            Alias = Constants.CafeSection.StaffGroupAlias,
            Name = Constants.CafeSection.StaffGroupName,
            Description = "Café staff: see orders and reply to member messages in the Café section. No access to content or settings.",
            Icon = "icon-coffee",
            HasAccessToAllLanguages = true,
        };
        created.AddAllowedSection(Constants.CafeSection.Alias);

        var result = await _userGroupService.CreateAsync(created, Umbraco.Cms.Core.Constants.Security.SuperUserKey);
        if (!result.Success)
        {
            _logger.LogError("Café staff provisioning: creating user group failed with {Status}.", result.Status);
            return null;
        }

        _logger.LogInformation("Café staff provisioning: created user group '{Group}'.", created.Name);
        return result.Result;
    }

    private async Task EnsureAdminsHaveSectionAsync()
    {
        IUserGroup? admins = await _userGroupService.GetAsync(Umbraco.Cms.Core.Constants.Security.AdminGroupKey);
        if (admins is null || admins.AllowedSections.Contains(Constants.CafeSection.Alias))
        {
            return;
        }

        admins.AddAllowedSection(Constants.CafeSection.Alias);
        await _userGroupService.UpdateAsync(admins, Umbraco.Cms.Core.Constants.Security.SuperUserKey);
        _logger.LogInformation("Café staff provisioning: gave the Administrators group the Café section.");
    }

    private async Task EnsureDemoStaffUserAsync(IUserGroup staff)
    {
        var email = _configuration["CleanBean:DemoStaffUser:Email"];
        var password = _configuration["CleanBean:DemoStaffUser:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (_userService.GetByEmail(email) is not null)
        {
            return;
        }

        var created = await _userService.CreateAsync(
            Umbraco.Cms.Core.Constants.Security.SuperUserKey,
            new UserCreateModel
            {
                Email = email,
                UserName = email,
                Name = _configuration["CleanBean:DemoStaffUser:Name"] ?? "Café staff",
                UserGroupKeys = new HashSet<Guid> { staff.Key },
            },
            approveUser: true);
        if (!created.Success || created.Result.CreatedUser is null)
        {
            _logger.LogError("Café staff provisioning: creating the demo staff user failed with {Status}.", created.Status);
            return;
        }

        var changed = await _userService.ChangePasswordAsync(
            Umbraco.Cms.Core.Constants.Security.SuperUserKey,
            new ChangeUserPasswordModel { UserKey = created.Result.CreatedUser.Key, NewPassword = password });
        _logger.LogInformation(
            "Café staff provisioning: created demo staff user {Email} (password set: {Status}).", email, changed.Status);
    }
}
