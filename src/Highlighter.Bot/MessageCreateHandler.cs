using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Highlighter.Domain;
using Highlighter.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;
using NetCord.Rest;

namespace Highlighter.Bot;

public class MessageCreateHandler(
    ILogger<MessageCreateHandler> logger,
    GatewayClient gatewayClient,
    RestClient restClient,
    IReadOnlyWordCache wordCache,
    IDbContextFactory<HighlighterDbContext> dbContextFactory,
    IPendingNotificationService pendingNotificationService
)
    : IMessageCreateGatewayHandler
{
    public async ValueTask HandleAsync(Message message)
    {
        if (message.Guild is null)
        {
            return;
        }

        if (message.Author.IsBot)
        {
            return;
        }

        HashSet<ulong> notifiedUsers = [];
        List<Task> tasks = [];
        if (wordCache.GuildWords.TryGetValue(message.Guild.Id, out var userWordRegexes))
        {
            foreach (var (userGuildWord, regex) in userWordRegexes)
            {
                if (notifiedUsers.Contains(userGuildWord.UserId))
                    continue;

                var match = regex.Match(message.Content);
                if (match.Success)
                {
                    // Notify user logic here (e.g., send a DM)
                    notifiedUsers.Add(userGuildWord.UserId);
                    tasks.Add(Task.Run(async () =>
                    {
                        await NotifyUser(message, userGuildWord, match.Groups[1]);
                        // Simulate notification
                        Console.WriteLine($"Notified user {userGuildWord} about message {message.Id} in guild {message.Guild.Id}");
                    }));
                }
            }
        }

        await Task.WhenAll(tasks);
    }

    private async Task NotifyUser(Message message, UserGuildWord userGuildWord, Group matchedGroup)
    {
        if (!gatewayClient.Cache.Guilds.TryGetValue(message.Guild!.Id, out var guild))
            return;

        if (!guild.Users.TryGetValue(userGuildWord.UserId, out var guildUser))
        {
            logger.LogWarning("User {UserId} not found in guild {GuildId} for word notification.", userGuildWord.UserId, message.Guild.Id);
            return;
        }

        // Reasons to not highlight
        // Avoid notifying if the user is already mentioned in the message
        if (message.MentionedUsers.Any(u => u.Id == userGuildWord.UserId))
        {
            return;
        }
        // Avoid notifying if the user cannot view the channel
        else if (!guildUser.GetResolvedChannelPermissions(guild, message.ChannelId).HasFlag(Permissions.ViewChannel))
        {
            return;
        }
        // Avoid notifying if the user sent the message
        else if (message.Author.Id == userGuildWord.UserId)
        {
            return;
        }

        using var dbContext = dbContextFactory.CreateDbContext();
        var settings = await dbContext.Settings.AsNoTracking().SingleAsync(us => us.UserId == userGuildWord.UserId);
        var channel = await restClient.GetDMChannelAsync(userGuildWord.UserId);
        if (settings.Disabled)
        {
            return;
        }
        // Avoid notifying if the channel or user is blocked
        else if (
            settings.BlockedChannels.Contains(message.ChannelId) ||
            settings.BlockedUsers.Contains(message.Author.Id)
            )
        {
            return;
        }
        // Avoid notifying if the category is blocked
        else if (message.Channel is TextGuildChannel textGuildChannel &&
            textGuildChannel.ParentId is not null &&
            settings.BlockedChannels.Contains(textGuildChannel.ParentId.Value)
            )
        {
            return;
        }

        var initialDescription = $"""
            In <@{message.ChannelId}> for `{EscapeUtils.Markdown(guild.Name)}` you were highlighted with the word **{EscapeUtils.Markdown(userGuildWord.Word)}**


            """;

        var embed = new EmbedProperties()
            .WithDescription("")
            .WithTimestamp(message.CreatedAt)
            .WithColor(new Color(0x5865F2)) // blurple
            .WithAuthor(new EmbedAuthorProperties()
                .WithName(message.Author.GlobalName)
                .WithIconUrl(message.Author.GetAvatarUrl()?.ToString())
            )
            .WithFooter(new EmbedFooterProperties()
                .WithText("Triggered")
            );

        string content;
        if (message.Content.Length > 2000)
        {
            //
            content = "not yet implemented";
        }
        else
        {
            content = EscapeUtils.Markdown(message.Content[..matchedGroup.Index]);
            content += $"**{EscapeUtils.Markdown(matchedGroup.Value)}**";
            content += EscapeUtils.Markdown(message.Content[(matchedGroup.Index + matchedGroup.Length)..]);
        }

        embed.Description = $"<t:{message.CreatedAt.ToUnixTimeSeconds()}:t> {EscapeUtils.Markdown(message.Author.Username)}: {message.Content}";

        // Schedule the notification, cancellable by user activity
        await pendingNotificationService.ScheduleNotificationAsync(
            userGuildWord.UserId,
            message.ChannelId,
            message.Id,
            async (ct) =>
            {
                await channel.SendMessageAsync(
                    new MessageProperties().WithEmbeds([embed]),
                    cancellationToken: ct);
            }
        );
    }
}

// Intentinally internal so it's not discorvered as three separate handlers
internal class UserActivityGatewayHandler(
    IPendingNotificationService pendingNotificationService
) : IMessageReactionAddGatewayHandler, ITypingStartGatewayHandler, IMessageCreateGatewayHandler
{
    ValueTask ITypingStartGatewayHandler.HandleAsync(TypingStartEventArgs arg)
    {
        // Cancel any pending notification when user starts typing
        pendingNotificationService.CancelNotification(arg.UserId, arg.ChannelId);

        return ValueTask.CompletedTask;
    }

    ValueTask IMessageReactionAddGatewayHandler.HandleAsync(MessageReactionAddEventArgs arg)
    {
        // Cancel notification only if the user reacts in the channel
        pendingNotificationService.CancelNotification(arg.UserId, arg.ChannelId);

        return ValueTask.CompletedTask;
    }

    ValueTask IMessageCreateGatewayHandler.HandleAsync(Message arg)
    {
        // Cancel any pending notification when user sends a message
        pendingNotificationService.CancelNotification(arg.Author.Id, arg.ChannelId);

        return ValueTask.CompletedTask;
    }
}
