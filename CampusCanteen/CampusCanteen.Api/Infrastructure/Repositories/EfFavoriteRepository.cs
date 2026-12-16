using CampusCanteen.Api.Domain.Favorites;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfFavoriteRepository(CampusCanteenDbContext db) : IFavoriteRepository
{
    public Task<List<FavoriteDish>> ListAsync(Guid studentId, CancellationToken token) =>
        (from favorite in db.StudentFavorites
         join item in db.MenuItems on favorite.MenuItemId equals item.Id
         where favorite.StudentId == studentId
         orderby item.Title, item.Id
         select new FavoriteDish(item.Id, item.Title)).ToListAsync(token);

    public async Task<bool> SaveAsync(Guid studentId, Guid itemId, CancellationToken token)
    {
        var inserted = await db.Database.ExecuteSqlAsync($"""
            INSERT INTO StudentFavorites (StudentId, MenuItemId)
            SELECT {studentId}, Id FROM MenuItems WHERE Id = {itemId}
            ON CONFLICT(StudentId, MenuItemId) DO NOTHING
            """, token);

        return inserted == 1 || await db.StudentFavorites.AnyAsync(
            f => f.StudentId == studentId && f.MenuItemId == itemId, token);
    }

    public Task RemoveAsync(Guid studentId, Guid itemId, CancellationToken token) =>
        db.StudentFavorites.Where(f => f.StudentId == studentId && f.MenuItemId == itemId)
            .ExecuteDeleteAsync(token);
}
