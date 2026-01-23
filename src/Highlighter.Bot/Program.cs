using Highlighter.Bot;
using Highlighter.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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

builder.Services.AddDbContextFactory<HighlighterDbContext>(builder =>
{
    builder.UseSqlite("Data Source=hightlighter.db");
});

// Services
builder.Services.AddSingleton<IPendingNotificationService, PendingNotificationService>();
builder.Services.AddSingleton<UserActivityGatewayHandler>();
builder.Services.AddSingleton<ITypingStartGatewayHandler>(sp => sp.GetRequiredService<UserActivityGatewayHandler>());
builder.Services.AddSingleton<IMessageReactionAddGatewayHandler>(sp => sp.GetRequiredService<UserActivityGatewayHandler>());
builder.Services.AddSingleton<IMessageCreateGatewayHandler>(sp => sp.GetRequiredService<UserActivityGatewayHandler>());

builder.Services.AddHostedService<WordCache>();
builder.Services.AddSingleton<IReadOnlyWordCache>(sp => sp.GetRequiredService<WordCache>());
builder.Services.AddSingleton<IWriteableWordCache>(sp => sp.GetRequiredService<WordCache>());

var host = builder.Build();

host.AddModules(typeof(Program).Assembly);

using var dbContext = host.Services.GetRequiredService<IDbContextFactory<HighlighterDbContext>>().CreateDbContext();
await dbContext.Database.MigrateAsync();

await host.RunAsync();
