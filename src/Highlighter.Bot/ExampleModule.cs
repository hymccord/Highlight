using System;
using System.Collections.Generic;
using System.Text;
using Highlighter.Bot;
using NetCord;
using NetCord.Rest;
using NetCord.Services;
using NetCord.Services.ApplicationCommands;
using NetCord.Services.Commands;

namespace Highlight.Bot;

public class ExampleCommandModule : CommandModule<CommandContext>
{
    [Command("square")]
    public static string Square(int a)
    {
        return $"{a}² = {a * a}";
    }
}

public class ExampleApplicationCommand : ApplicationCommandModule<ApplicationCommandContext>
{
    [SlashCommand("pong", "Pong!")]
    public static string Pong() => "Ping!";

    [UserCommand("Get user ID")]
    public static string Id(User user) => user.Id.ToString();

    [MessageCommand("Get message timestamp")]
    public static string Timestamp(RestMessage message) => message.CreatedAt.ToString();
}

[SlashCommand("highlight", "Manage highlights",
    Contexts = [InteractionContextType.Guild],
    DefaultGuildPermissions = Permissions.SendMessages,
    IntegrationTypes = [ApplicationIntegrationType.GuildInstall])]
public class HighlightCommandModule(
    IWriteableWordCache wordCache
    ) : ApplicationCommandModule<ApplicationCommandContext>
{
    [SubSlashCommand("add", "Adds a highlight word or phrase.")]
    public async Task AddAsync([SlashCommandParameter(Description = "The trigger to add, not case-sensitive")] string trigger)
    {
        try
        {
            var dmChanel = await Context.User.GetDMChannelAsync();
            await dmChanel.SendMessageAsync(new MessageProperties());
        } catch (RestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            await RespondAsync(InteractionCallback.Message(new()
            {
                Content = "You need to have DMs enabled for highlight notifications to work.",
                Flags = MessageFlags.Ephemeral
            }));
            await Task.Delay(TimeSpan.FromSeconds(10));
            await DeleteResponseAsync();
        }

        trigger = trigger.ToLower();

        if (EscapeUtils.Mentions(trigger) != trigger)
        {

        }

        async Task RespondThenDelete(string content, int deleteAfter = 5)
        {
            await RespondAsync(InteractionCallback.Message(new()
            {
                Content = content,
                Flags = MessageFlags.Ephemeral
            }));
            await Task.Delay(TimeSpan.FromSeconds(deleteAfter));
            await DeleteResponseAsync();
        }
    }
}
