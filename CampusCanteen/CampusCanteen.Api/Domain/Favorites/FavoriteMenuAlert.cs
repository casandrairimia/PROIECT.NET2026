namespace CampusCanteen.Api.Domain.Favorites;

// Email deliveries are removed after sending, so deduplication must outlive the queue.
public sealed record FavoriteMenuAlert(DateOnly MenuDate, Guid StudentId, Guid MenuItemId);
