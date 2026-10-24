namespace CampusCanteen.Api.Common.Cqrs;

public interface ICommandHandler<TCommand, TResult>
{
    TResult Handle(TCommand command, CancellationToken cancellationToken = default);
}
