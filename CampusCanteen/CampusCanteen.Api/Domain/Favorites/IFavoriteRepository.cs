namespace CampusCanteen.Api.Domain.Favorites;

public sealed record FavoriteDish(Guid Id, string Title);

public interface IFavoriteRepository
{
    Task<List<FavoriteDish>> ListAsync(Guid studentId, CancellationToken token);
    Task<bool> SaveAsync(Guid studentId, Guid itemId, CancellationToken token);
    Task RemoveAsync(Guid studentId, Guid itemId, CancellationToken token);
}
