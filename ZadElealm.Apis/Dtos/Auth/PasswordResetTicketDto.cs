namespace ZadElealm.Apis.Dtos.Auth;

/// <summary>Given to whoever typed the right code; the new password is accepted only together with it.</summary>
public sealed record PasswordResetTicketDto(string ResetToken);
