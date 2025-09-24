namespace capy_api.Services;

public interface IJwtService
{
    string GenerateToken(string userId);
}