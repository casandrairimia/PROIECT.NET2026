namespace CampusCanteen.Api.Common.Cqrs;

public interface IQueryHandler<TQuery, TResult>
{
    TResult Handle(TQuery query, CancellationToken cancellationToken = default);
}
