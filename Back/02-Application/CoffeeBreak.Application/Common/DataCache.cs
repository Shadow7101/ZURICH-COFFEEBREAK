using CoffeeBreak.Domain.Model.DTO.Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace CoffeeBreak.Application.Common;

/// <summary>
/// Cache de dados dos serviços. Uma gravação invalida as entradas de todos os usuários e de todas as entidades,
/// porque os dados se cruzam (o nome da unidade aparece na equipe, o nome do autor aparece em tudo).
/// A autenticação grava apenas usuários e tokens, e por isso invalida somente esses (dados de sessão).
/// Vale para uma única instância da aplicação: com várias, é preciso um cache distribuído.
/// </summary>
public sealed class DataCache
{
    private static readonly TimeSpan SlidingExpiration = TimeSpan.FromMinutes(30);

    private readonly IMemoryCache _cache;
    private CancellationTokenSource _data = new();
    private CancellationTokenSource _sessions = new();

    public DataCache(IMemoryCache cache)
    {
        _cache = cache;
    }

    /// <summary>
    /// A chave inclui o alcance, a página e a ordem, pois o resultado depende deles. Buscas não são guardadas:
    /// cada termo digitado ocuparia uma entrada.
    /// </summary>
    public async Task<PagedResult<T>> GetPage<T>(string key, ListQuery query, Func<Task<PagedResult<T>>> load, bool sessionData = false)
    {
        if (query.Term != null)
            return await load();

        var scope = query.RequireScope();
        var pageKey = $"{key}_{scope.Scope}_{query.Page}_{query.PageSize}_{query.SortProperty<T>()}_{query.Descending}";
        return (await GetItem(pageKey, async () => (PagedResult<T>?)await load(), sessionData))!;
    }

    public async Task<T?> GetItem<T>(string key, Func<Task<T?>> load, bool sessionData = false) where T : class
    {
        if (_cache.TryGetValue(key, out T? item) && item != null)
            return item;

        var options = Options(sessionData);
        item = await load();
        if (item != null)
            _cache.Set(key, item, options);
        return item;
    }

    /// <summary>Executa a gravação e, só depois dela, descarta todos os dados.</summary>
    public async Task<T> Write<T>(Func<Task<T>> write)
    {
        try
        {
            return await write();
        }
        finally
        {
            Invalidate(ref _data);
        }
    }

    public Task Write(Func<Task> write)
        => Write(async () =>
        {
            await write();
            return true;
        });

    /// <summary>Descarta usuários e tokens, alterados por login, logout e troca de senha.</summary>
    public void InvalidateSessionData() => Invalidate(ref _sessions);

    private MemoryCacheEntryOptions Options(bool sessionData)
    {
        var options = new MemoryCacheEntryOptions()
            .SetSlidingExpiration(SlidingExpiration)
            .AddExpirationToken(new CancellationChangeToken(Volatile.Read(ref _data).Token));
        if (sessionData)
            options.AddExpirationToken(new CancellationChangeToken(Volatile.Read(ref _sessions).Token));
        return options;
    }

    // O anterior não é descartado (Dispose): leituras em andamento ainda podem consultar o seu Token.
    private static void Invalidate(ref CancellationTokenSource source)
        => Interlocked.Exchange(ref source, new CancellationTokenSource()).Cancel();
}
