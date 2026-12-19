using System.Security.Claims;

namespace TaskManagement.Business.Services.Interfaces;

public interface IAccessTokenIssuer
{
    string Issue(IEnumerable<Claim> claims, DateTime expiresAt);
}
