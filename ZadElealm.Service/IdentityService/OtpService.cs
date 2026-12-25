using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OtpNet;
using ZadElealm.Core.Service;
using ZadElealm.Core.Localization;

namespace ZadElealm.Service.IdentityService
{
    public class OtpService : IOtpService
    {
        /// <summary>Six digits are quickly guessed without a limit, so the code dies after this many mistakes.</summary>
        private const int MaxWrongAttempts = 5;

        private readonly IMemoryCache _cache;
        private readonly ILogger<OtpService> _logger;
        private readonly IConfiguration _configuration;

        public OtpService(IMemoryCache cache, ILogger<OtpService> logger, IConfiguration configuration)
        {
            _cache = cache;
            _logger = logger;
            _configuration = configuration;
        }

        public string GenerateOtp(string email)
        {
            try
            {
                var key = KeyGeneration.GenerateRandomKey(32);
                StoreKeyInCache(email, key);
                var step = int.Parse(_configuration["OtpSettings:Step"]);
                var totp = new Totp(key, step: step);
                return totp.ComputeTotp();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "فشل في إنشاء OTP للبريد الإلكتروني {Email}", email);
                throw;
            }
        }
        private void StoreKeyInCache(string email, byte[] key)
        {
            _cache.Set(KeyFor(email), new IssuedCode(key), TimeSpan.FromMinutes(double.Parse(_configuration["OtpSettings:KeyExpirationMinutes"])));
        }
        public bool IsValidOtp(string email, string otp)
        {
            try
            {
                var issuedCode = FindIssuedCode(email);
                if (issuedCode is null)
                {
                    _logger.LogWarning("لم يتم العثور على مفتاح OTP للبريد الإلكتروني {Email}", email);
                    return false;
                }

                if (issuedCode.CountAttempt() > MaxWrongAttempts)
                {
                    _cache.Remove(KeyFor(email));
                    _logger.LogWarning("تجاوز عدد محاولات OTP المسموح بها");
                    return false;
                }

                var step = int.Parse(_configuration["OtpSettings:Step"]);
                var totp = new Totp(issuedCode.Key, step: step);
                var normalizedOtp = ArabicNumerals.Normalize(otp);
                var isValidOtp = totp.VerifyTotp(normalizedOtp, out _, new VerificationWindow(1, 1));
                if (!isValidOtp)
                {
                    _logger.LogWarning("OTP غير صالح للبريد الإلكتروني {Email}", email);
                    return false;
                }

                _cache.Remove(KeyFor(email));

                return isValidOtp;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "فشل في التحقق من صحة OTP للبريد الإلكتروني {Email}", email);
                throw;
            }
        }
        private IssuedCode? FindIssuedCode(string email)
        {
            return _cache.TryGetValue(KeyFor(email), out IssuedCode? code) ? code : null;
        }

        private static string KeyFor(string email) => $"otp-key:{email.Trim().ToUpperInvariant()}";

        private sealed class IssuedCode
        {
            private int _attempts;

            public IssuedCode(byte[] key)
            {
                Key = key;
            }

            public byte[] Key { get; }

            /// <summary>Counted before checking, so guesses sent at the same moment are all counted.</summary>
            public int CountAttempt() => Interlocked.Increment(ref _attempts);
        }
    }
}
