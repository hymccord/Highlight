using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Highlighter.Domain;
using Highlighter.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Highlighter.Bot;

public interface IWriteableWordCache
{
    Task AddAsync(ulong guildId, ulong userId, string word);
}

public interface IReadOnlyWordCache
{
    FrozenDictionary<ulong, ImmutableList<(UserGuildWord, Regex)>> GuildWords { get; }
}

public class WordCache(
    IDbContextFactory<HighlighterDbContext> dbContextFactory
    ) : BackgroundService, IReadOnlyWordCache, IWriteableWordCache
{
    private readonly ConcurrentDictionary<ulong, List<(UserGuildWord, Regex)>> _guildWordRegexes = new();
    private readonly FrozenDictionary<ulong, ImmutableList<(UserGuildWord, Regex)>> _emptyFrozenDictionary = FrozenDictionary.Create<ulong, ImmutableList<(UserGuildWord, Regex)>>();
    private FrozenDictionary<ulong, ImmutableList<(UserGuildWord, Regex)>>? _frozenGuildWordRegexes;

    public FrozenDictionary<ulong, ImmutableList<(UserGuildWord, Regex)>> GuildWords => _frozenGuildWordRegexes ?? _emptyFrozenDictionary;

    public Task AddAsync(ulong guildId, ulong userId, string word)
    {
        var userGuildWord = new UserGuildWord
        {
            GuildId = guildId,
            UserId = userId,
            Word = word
        };
        var compileRegex = new Regex(@$"^(?:.+ )?(?:\W*)({userGuildWord.Word})(?:[{userGuildWord.Word}]*)(?:\W+|[(?:'|\"")s]*)(?: .+)?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        //var compileRegex = new Regex($"\b{Regex.Escape(userGuildWord.Word)}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        _guildWordRegexes.AddOrUpdate(
            key: guildId,
            addValueFactory: _ => [(userGuildWord, compileRegex)],
            updateValueFactory: (_, list) =>
            {
                list.Add((userGuildWord, compileRegex));
                return list;
            });
        _frozenGuildWordRegexes = _guildWordRegexes.ToFrozenDictionary(
            keySelector: kvp => kvp.Key,
            elementSelector: kvp => kvp.Value.ToImmutableList());

        try
        {
            using var dbContext = dbContextFactory.CreateDbContext();
            dbContext.Words.Add(userGuildWord);
            dbContext.SaveChanges();
        } catch
        {
            // Ignore errors for now
        }

        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var dbContext = dbContextFactory.CreateDbContext();

        var userGuildWords = await dbContext.Words.AsNoTracking().ToListAsync(stoppingToken);

        foreach (var userGuildWord in userGuildWords)
        {
            var compileRegex = new Regex(@$"^(?:.+ )?(?:\W*)({userGuildWord.Word})(?:[{userGuildWord.Word}]*)(?:\W+|[(?:'|\"")s]*)(?: .+)?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            //var compileRegex = new Regex($"\b{Regex.Escape(userGuildWord.Word)}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            _guildWordRegexes.AddOrUpdate(
                key: userGuildWord.GuildId,
                addValueFactory: _ => [(userGuildWord, compileRegex)],
                updateValueFactory: (_, list) =>
                {
                    list.Add((userGuildWord, compileRegex));
                    return list;
                });
        }

        _frozenGuildWordRegexes = _guildWordRegexes.ToFrozenDictionary(
            keySelector: kvp => kvp.Key,
            elementSelector: kvp => kvp.Value.ToImmutableList());
    }

    private void LoadFromDatabase()
    {

    }
}
