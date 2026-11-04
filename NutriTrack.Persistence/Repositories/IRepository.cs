using System.Linq.Expressions;
using NutriTrack.Domain.Common;

namespace NutriTrack.Persistence.Repositories;

/// <summary>
/// Transitional generic persistence port. Downstream features should introduce
/// aggregate-specific repository interfaces rather than expanding this contract.
/// </summary>
public interface IRepository<TEntity>
    where TEntity : class, IEntity
{
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<TEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);

    Task DeleteAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TEntity>> FindAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default);
}
