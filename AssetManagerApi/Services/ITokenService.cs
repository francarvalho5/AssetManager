namespace AssetManagerApi.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) GerarToken(string username, string role = "User");
}
