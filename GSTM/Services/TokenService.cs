using GSTM.Constants;
using GSTM.Data;
using GSTM.IService;
using GSTM.Models;
using GSTM.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace GSTM.Services
{
    public class TokenService : ITokenService
    {
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ITokenHasher _tokenHasher;

        public TokenService(IConfiguration configuration, ApplicationDbContext context, IHttpContextAccessor httpContextAccessor, ITokenHasher tokenHasher)
        {
            _configuration = configuration;
            _context = context;
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
            _tokenHasher = tokenHasher;
        }

        public async Task<string> GenerateAccessToken(Member user)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.MemberId),
                new Claim(ClaimTypes.Name, user.Email),
                new Claim("name", user.Name ?? ""),
                new Claim("memberId", user.MemberId),
                new Claim("image", user?.Image ?? "")
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"])),
                signingCredentials: creds
            );

            var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

            return accessToken;
        }

        public async Task<string> GenerateRefreshToken(Member user, string deviceInfo)
        {
            await RevokeAllRefreshTokens(user.MemberId);
            var refreshToken = TokenFactory.CreateRefreshToken();
            var hashedToken = _tokenHasher.Hash(refreshToken);

            var tokenEntity = new RefreshToken
            {
                Id = $"RFT_{Guid.NewGuid():N}",
                UserId = user.MemberId,
                Token = hashedToken,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.Now.AddDays(int.Parse(_configuration["Jwt:RefreshTokenExpirationDays"])),
                DeviceInfo = deviceInfo
            };

            _context.RefreshTokens.Add(tokenEntity);
            await _context.SaveChangesAsync();

            return refreshToken;
        }


        public async Task<(string AccessToken, string RefreshToken)?> RefreshAccessToken(string refreshToken, string deviceInfo)
        {
            try
            {

                var tokenEntities = await _context.RefreshTokens
                    .Include(t => t.User)
                    .Where(t => t.RevokedAt == null && t.ExpiresAt > DateTime.UtcNow)
                    .ToListAsync();

                var tokenEntity = tokenEntities.FirstOrDefault(t => _tokenHasher.Verify(refreshToken, t.Token));

                if (tokenEntity == null) return null;
                var user = tokenEntity.User;
                var newAccessToken = await GenerateAccessToken(user);
                var newRefreshToken = await GenerateRefreshToken(user, deviceInfo);

                return (newAccessToken, newRefreshToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null;
            }
        }

        public async Task RevokeAllRefreshTokens(string userId)
        {
            var tokens = await _context.RefreshTokens
                .Where(x => x.UserId == userId && x.RevokedAt == null)
                .ToListAsync();

            foreach (var token in tokens)
            {
                token.RevokedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
        }

        public string GetUsernameFromToken()
        {
            var authHeader = _httpContextAccessor.HttpContext?.Request.Headers["Authorization"].FirstOrDefault();
            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            {
                throw new UnauthorizedAccessException("Authorization header is missing or invalid");
            }

            var token = authHeader.Substring("Bearer ".Length).Trim();

            try
            {
                var handler = new JwtSecurityTokenHandler();
                var jwtToken = handler.ReadToken(token) as JwtSecurityToken;
                if (jwtToken == null)
                {
                    throw new UnauthorizedAccessException("Invalid token format");
                }

                var username = jwtToken.Claims.FirstOrDefault(claim => claim.Type == JwtRegisteredClaimNames.Sub)?.Value;
                if (string.IsNullOrEmpty(username))
                {
                    throw new UnauthorizedAccessException("Username not found in token");
                }

                return username;
            }
            catch (Exception ex)
            {
                throw new UnauthorizedAccessException($"Failed to parse token: {ex.Message}");
            }
        }
    }
}