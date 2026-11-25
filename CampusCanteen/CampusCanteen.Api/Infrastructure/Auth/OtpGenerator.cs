using System.Security.Cryptography;
using CampusCanteen.Api.Domain.Auth;

namespace CampusCanteen.Api.Infrastructure.Auth;

public sealed class OtpGenerator : IOtpGenerator
{
    public string Generate() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
}
