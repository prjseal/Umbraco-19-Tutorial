using CleanBean.Site.Services;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;

namespace CleanBean.Site.Composing;

/// <summary>
/// Registers the services over Clean Bean's own tables (contact, orders,
/// messages), and deletes a member's orders and messages when their member
/// record is deleted, which is what the privacy policy promises for a closed
/// account.
/// </summary>
public class CafeServicesComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddSingleton<ContactService>();
        builder.Services.AddSingleton<OrderService>();
        builder.Services.AddSingleton<MessageService>();
        builder.AddNotificationHandler<MemberDeletedNotification, DeleteMemberCafeDataHandler>();
    }
}

public class DeleteMemberCafeDataHandler : INotificationHandler<MemberDeletedNotification>
{
    private readonly OrderService _orderService;
    private readonly MessageService _messageService;
    private readonly ILogger<DeleteMemberCafeDataHandler> _logger;

    public DeleteMemberCafeDataHandler(OrderService orderService, MessageService messageService, ILogger<DeleteMemberCafeDataHandler> logger)
    {
        _orderService = orderService;
        _messageService = messageService;
        _logger = logger;
    }

    public void Handle(MemberDeletedNotification notification)
    {
        foreach (IMember member in notification.DeletedEntities)
        {
            int orders = _orderService.DeleteForMember(member.Key);
            int messages = _messageService.DeleteForMember(member.Key);
            _logger.LogInformation(
                "Member {MemberKey} deleted: removed {Orders} orders and {Messages} messages.", member.Key, orders, messages);
        }
    }
}
