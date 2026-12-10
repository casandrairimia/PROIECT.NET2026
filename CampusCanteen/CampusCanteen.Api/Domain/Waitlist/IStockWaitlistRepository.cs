namespace CampusCanteen.Api.Domain.Waitlist;

public interface IStockWaitlistRepository
{
    Task<StockWaitlistEntry?> GetByStudentAndEntryAsync(Guid studentId, Guid dailyMenuEntryId, CancellationToken cancellationToken);
    Task<List<StockWaitlistEntry>> GetAllForStudentAsync(Guid studentId, CancellationToken cancellationToken);
    Task<List<StockWaitlistEntry>> GetAllForEntryAsync(Guid dailyMenuEntryId, CancellationToken cancellationToken);
    Task AddAsync(StockWaitlistEntry entry, CancellationToken cancellationToken);
    Task RemoveAsync(StockWaitlistEntry entry, CancellationToken cancellationToken);
    Task<int> CountForEntryAsync(Guid dailyMenuEntryId, CancellationToken cancellationToken);
}
