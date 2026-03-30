using GSTM.Dtos;
using GSTM.Models;

namespace GSTM.IService
{
    public interface ITokenService
    {
        Task<string> GenerateAccessToken(Member user);
        Task<string> GenerateRefreshToken(Member user, string deviceInfo);
        Task<(string AccessToken, string RefreshToken)?> RefreshAccessToken(string refreshToken, string deviceInfo);
        Task RevokeAllRefreshTokens(string userId);
        string GetUsernameFromToken();
    }
}