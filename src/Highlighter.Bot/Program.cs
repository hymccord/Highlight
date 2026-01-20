using Microsoft.Extensions.Hosting;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;
using NetCord.Hosting.Services;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Hosting.Services.Commands;

var builder = Host.CreateApplicationBuilder();

builder.Services.AddDiscordGateway(options =>
{
    options.Intents = GatewayIntents.AllNonPrivileged | GatewayIntents.MessageContent;
});

builder.Services.AddApplicationCommands(); // slash commands
builder.Services.AddCommands(); // text commands
builder.Services.AddGatewayHandlers(typeof(Program).Assembly);

var host = builder.Build();

host.AddModules(typeof(Program).Assembly);

await host.RunAsync();
