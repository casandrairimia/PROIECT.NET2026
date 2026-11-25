namespace CampusCanteen.Api.Domain.Auth;

// Separated from the handlers so tests can supply a known code.
public interface IOtpGenerator
{
    string Generate();
}
