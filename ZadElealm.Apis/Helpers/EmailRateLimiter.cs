using System.Collections.Concurrent;
using ZadElealm.Core.Localization;

namespace ZadElealm.Apis.Helpers
{
    /// <summary>Makes each further email to the same address wait longer, and starts over after a quiet day.</summary>
    public class EmailRateLimiter
    {
        private static readonly TimeSpan ResetAfter = TimeSpan.FromDays(1);
        private static readonly ConcurrentDictionary<string, EmailAttempt> _attemptTracker =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly TimeProvider _time;

        public EmailRateLimiter(TimeProvider? time = null)
        {
            _time = time ?? TimeProvider.System;
        }

        public (bool CanSend, TimeSpan? WaitTime) CanSendEmail(string email)
        {
            var now = _time.GetUtcNow().UtcDateTime;
            if (!_attemptTracker.TryGetValue(email, out var attempt))
                return (true, null);

            var allowedAt = attempt.LastAttempt.Add(GetWaitingTime(attempt.AttemptCount));
            return allowedAt > now ? (false, allowedAt - now) : (true, null);
        }

        public void RecordAttempt(string email)
        {
            var now = _time.GetUtcNow().UtcDateTime;
            _attemptTracker.AddOrUpdate(
                email,
                _ => new EmailAttempt { LastAttempt = now, AttemptCount = 1 },
                (_, existing) => new EmailAttempt
                {
                    LastAttempt = now,
                    AttemptCount = now - existing.LastAttempt >= ResetAfter ? 1 : existing.AttemptCount + 1
                }
            );
        }

        /// <summary>How long the reader still has to wait, in Arabic.</summary>
        public static string DescribeWait(TimeSpan waitTime)
        {
            var (amount, unit) = waitTime switch
            {
                { TotalDays: >= 1 } => (waitTime.TotalDays, "يوم"),
                { TotalHours: >= 1 } => (waitTime.TotalHours, "ساعة"),
                _ => (waitTime.TotalMinutes, "دقيقة")
            };

            return $"يرجى الانتظار {ArabicNumerals.Format(Math.Ceiling(amount), 0)} {unit} قبل المحاولة مرة أخرى";
        }

        private static TimeSpan GetWaitingTime(int attemptCount)
        {
            return attemptCount switch
            {
                0 => TimeSpan.Zero,
                1 => TimeSpan.FromMinutes(1),
                2 => TimeSpan.FromMinutes(5),
                3 => TimeSpan.FromHours(1),
                _ => ResetAfter
            };
        }
    }
}
