using Microsoft.AspNetCore.Identity;
using NorthPole.Data.Entities;

namespace NorthPole.Api.Security;

/// <summary>PBKDF2 hashing via ASP.NET Core Identity's hasher (no full Identity stack needed).</summary>
public sealed class PasswordService
{
    private readonly PasswordHasher<object> _hasher = new();
    private static readonly object Subject = new();

    public string Hash(string password) => _hasher.HashPassword(Subject, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(Subject, hash, password) != PasswordVerificationResult.Failed;

    public static string? ValidatePassword(string? password) =>
        string.IsNullOrWhiteSpace(password) || password.Length < 8 ? "Password must be at least 8 characters." : null;

    public static string NormalizeUsername(string? username) => (username ?? "").Trim().ToLowerInvariant();

    public static bool IsValidUsername(string username) =>
        username.Length is >= 3 and <= 64 && username.All(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' or '@');
}
