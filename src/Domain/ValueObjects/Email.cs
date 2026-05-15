using System.Text.RegularExpressions;
using CleanArchWithCQRS.Domain.Common;

namespace CleanArchWithCQRS.Domain.ValueObjects;

public sealed class Email : ValueObject
{
    private static readonly Regex EmailRegex =
        new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string Value { get; }

    private Email(string value) => Value = value;

    public static Result<Email> Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Result<Email>.Failure("Email cannot be empty.");

        if (!EmailRegex.IsMatch(email))
            return Result<Email>.Failure($"'{email}' is not a valid email address.");

        return Result<Email>.Success(new Email(email.ToLowerInvariant()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
