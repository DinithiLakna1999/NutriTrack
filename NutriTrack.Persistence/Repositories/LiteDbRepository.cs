using System.Linq.Expressions;
using LiteDB;
using NutriTrack.Domain.Common;

namespace NutriTrack.Persistence.Repositories;

public sealed class LiteDbRepository<TEntity> : IRepository<TEntity>
    where TEntity : class, IEntity
{
    private readonly ILiteCollection<TEntity> _collection;

    public LiteDbRepository(ILiteDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);

        BsonMapper.Global.Entity<TEntity>().Id(entity => entity.Id);
        _collection = database.GetCollection<TEntity>(typeof(TEntity).Name);
    }

    public Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<TEntity>>(
            () => _collection.FindAll().ToList(),
            cancellationToken);
    }

    public Task<TEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        return Task.Run<TEntity?>(
            () => _collection.FindById(new BsonValue(id)),
            cancellationToken);
    }

    public Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        return Task.Run(() => _collection.Insert(entity), cancellationToken);
    }

    public Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        return Task.Run(
            () =>
            {
                if (!_collection.Update(entity))
                {
                    throw new InvalidOperationException($"Entity '{entity.Id}' was not found.");
                }
            },
            cancellationToken);
    }

    public Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        return Task.Run(() => _collection.Delete(new BsonValue(id)), cancellationToken);
    }

    public Task<IReadOnlyList<TEntity>> FindAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        return Task.Run<IReadOnlyList<TEntity>>(
            () => _collection.Find(predicate).ToList(),
            cancellationToken);
    }
}
