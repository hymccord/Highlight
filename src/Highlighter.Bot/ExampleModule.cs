using System;
using System.Collections.Generic;
using System.Text;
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
