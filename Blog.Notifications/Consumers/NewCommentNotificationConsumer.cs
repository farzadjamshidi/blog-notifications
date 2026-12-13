using Blog.Contracts;
using Blog.Notifications.Hubs;
using MassTransit;
using Microsoft.AspNetCore.SignalR;

namespace Blog.Notifications.Consumers;

public class NewCommentNotificationConsumer(
    ILogger<NewCommentNotificationConsumer> logger,
    IHubContext<MessageHub, IMessageHubClient> hubContext)
    : IConsumer<NewCommentNotification>
{
    public Task Consume(ConsumeContext<NewCommentNotification> context)
    {
        var message = context.Message;

        logger.LogInformation(
            "Received NewCommentNotification: recipient {RecipientUserProfileId}, post {PostId}, comment {CommentText}",
            message.RecipientUserProfileId,
            message.PostId,
            message.CommentText);

        // Old-token connections are keyed by UserProfileId, Keycloak ones by sub (K5); send to both.
        var userIds = new List<string> { message.RecipientUserProfileId.ToString() };
        if (!string.IsNullOrEmpty(message.RecipientSubject)) userIds.Add(message.RecipientSubject);

        return hubContext.Clients
            .Users(userIds)
            .NewComment(message.PostId, message.CommentText);
    }
}
