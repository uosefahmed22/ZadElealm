using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Options;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;

namespace ZadElealm.Service.IdentityService
{
    public class TokenService : ITokenService
    {
        private readonly JwtOptions _jwtOptions;
        private readonly UserManager<AppUser> _userManager;
        private readonly TokenValidationParameters _tokenValidationParameters;
        private readonly IRefreshTokenRepository _refreshTokens;

        public TokenService(IOptions<JwtOptions> jwtOptions,
            UserManager<AppUser> userManager,
            TokenValidationParameters tokenValidationParameters,
            IRefreshTokenRepository refreshTokens)
        {
            _jwtOptions = jwtOptions.Value;
            _userManager = userManager;
            _tokenValidationParameters = tokenValidationParameters;
            _refreshTokens = refreshTokens;
        }

        public async Task<UserDTO> CreateToken(AppUser user)
        {
            var jwtTokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_jwtOptions.Key);

            var roles = await _userManager.GetRolesAsync(user);

            //var csrfToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
               // new Claim("csrf-token", csrfToken)
            };

            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                Expires = DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenExpirationInMinutes),
                Issuer = _jwtOptions.Issuer,
                Audience = _jwtOptions.Audience
            };

            var token = jwtTokenHandler.CreateToken(tokenDescriptor);
            var jwtToken = jwtTokenHandler.WriteToken(token);

            var refreshToken = new RefreshToken
            {
                JwtId = token.Id,
                UserId = user.Id,
                CreationDate = DateTime.UtcNow,
                ExpiryDate = DateTime.UtcNow.AddMonths(6),
                Token = GenerateRefreshToken()
            };

            await _refreshTokens.AddAsync(refreshToken);

            return new UserDTO
            {
                DisplayName = user.DisplayName,
                Token = jwtToken,
                Email = user.Email,
                RefreshToken = refreshToken.Token,
                //CsrfToken = csrfToken
            };
        }
        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Base64UrlEncoder.Encode(randomNumber);
        }
        public async Task<AuthResult> RefreshToken(string Token, string RefreshToken)
        {
            var jwtTokenHandler = new JwtSecurityTokenHandler();

            try
            {
                var refreshValidationParameters = _tokenValidationParameters.Clone();
                refreshValidationParameters.ValidateLifetime = false;

                var tokenInVerification = jwtTokenHandler.ValidateToken(
                    Token,
                    refreshValidationParameters,
                    out var validatedToken);

                if (tokenInVerification == null)
                {
                    return new AuthResult { Result = false, message = "رمز غير صالح." };
                }

                var jti = tokenInVerification.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                if (string.IsNullOrWhiteSpace(jti))
                {
                    return new AuthResult { Result = false, message = "رمز غير صالح." };
                }

                var now = DateTime.UtcNow;
                var storedToken = await _refreshTokens.FindAsync(RefreshToken);

                if (storedToken == null ||
                    storedToken.Used ||
                    storedToken.IsRevoked ||
                    storedToken.Invalidated ||
                    storedToken.ExpiryDate < now)
                {
                    return new AuthResult { Result = false, message = "رمز تحديث غير صالح." };
                }
                var user = await _userManager.FindByIdAsync(storedToken.UserId);
                if (user == null || user.IsDeleted)
                {
                    return new AuthResult { Result = false, message = "رمز تحديث غير صالح." };
                }

                if (storedToken.JwtId != jti)
                {
                    return new AuthResult { Result = false, message = "رمز غير صالح." };
                }

                var newToken = await _refreshTokens.RedeemAsync(storedToken.Id, now, () => CreateToken(user));
                if (newToken == null)
                {
                    return new AuthResult { Result = false, message = "رمز تحديث غير صالح." };
                }

                return new AuthResult { Result = true, message = "تم تحديث الرمز.", UserData = newToken };

            }
            catch (Exception exception) when (
                exception is SecurityTokenException or ArgumentException)
            {
                return new AuthResult { Result = false, message = "رمز غير صالح." };
            }
        }
        public async Task<AuthResult> RevokeToken(string Token, string RefreshToken)
        {
            try
            {
                var storedToken = await _refreshTokens.FindAsync(RefreshToken);
                if (storedToken == null)
                {
                    return new AuthResult
                    {
                        Result = false,
                        message = "رمز تحديث غير صالح."
                    };
                }

                if (storedToken.IsRevoked)
                {
                    return new AuthResult
                    {
                        Result = false,
                        message = "تم إلغاء الرمز بالفعل."
                    };
                }

                await _refreshTokens.RevokeAsync(storedToken);

                return new AuthResult
                {
                    Result = true,
                    message = "تم إلغاء الرمز."
                };
            }
            catch (Exception)
            {
                return new AuthResult
                {
                    Result = false,
                    message = "حدث خطأ أثناء إلغاء الرمز."
                };
            }
        }
    }
}
