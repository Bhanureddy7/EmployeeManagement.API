using System.Security.Cryptography;
using EmployeeManagement.BusinessLogic.Exceptions;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace EmployeeManagement.BusinessLogic.Services.Implementations;

public class PasswordService : IPasswordService
{
    public const int MinimumPasswordLength = 8;
    public const int MaximumPasswordLength = 128;

    private const string UppercaseChars = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string LowercaseChars = "abcdefghijkmnopqrstuvwxyz";
    private const string DigitChars = "23456789";
    private const string SpecialChars = "!@#$%^&*()-_=+";
    private const string AllAllowedChars = UppercaseChars + LowercaseChars + DigitChars + SpecialChars;

    private readonly IPasswordHasher<User> _passwordHasher;

    public PasswordService(IPasswordHasher<User> passwordHasher)
    {
        _passwordHasher = passwordHasher;
    }

    public string HashPassword(User user, string password)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new BadRequestException("Password is required.");
        }

        return _passwordHasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string password, out bool needsRehash)
    {
        ArgumentNullException.ThrowIfNull(user);
        needsRehash = false;

        if (string.IsNullOrWhiteSpace(user.PasswordHash) || string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        try
        {
            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                needsRehash = true;
                return true;
            }

            return result == PasswordVerificationResult.Success;
        }
        catch (FormatException)
        {
            // Non-Identity or corrupted hashes fail verification cleanly instead of throwing 500.
            return false;
        }
    }

    public void ValidatePasswordComplexity(string password)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < MinimumPasswordLength ||
            password.Length > MaximumPasswordLength)
        {
            throw new BadRequestException(
                $"Password must be between {MinimumPasswordLength} and {MaximumPasswordLength} characters.");
        }

        if (!password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) ||
            !password.Any(ch => !char.IsLetterOrDigit(ch)))
        {
            throw new BadRequestException(
                "Password must contain at least one uppercase letter, one lowercase letter, one digit, and one special character.");
        }
    }

    public string GenerateTemporaryPassword()
    {
        const int length = 12;
        var chars = new char[length];
        chars[0] = UppercaseChars[RandomNumberGenerator.GetInt32(UppercaseChars.Length)];
        chars[1] = LowercaseChars[RandomNumberGenerator.GetInt32(LowercaseChars.Length)];
        chars[2] = DigitChars[RandomNumberGenerator.GetInt32(DigitChars.Length)];
        chars[3] = SpecialChars[RandomNumberGenerator.GetInt32(SpecialChars.Length)];

        for (var i = 4; i < length; i++)
        {
            chars[i] = AllAllowedChars[RandomNumberGenerator.GetInt32(AllAllowedChars.Length)];
        }

        for (var i = length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }
}
