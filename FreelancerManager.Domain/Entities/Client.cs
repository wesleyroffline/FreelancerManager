using System.Net.Mail;
using FreelancerManager.Domain.Exceptions;

namespace FreelancerManager.Domain.Entities;

public sealed class Client
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; } // Freelancer dono deste cliente
    public string Name { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string Document { get; private set; } = null!; // CPF ou CNPJ, apenas dígitos
    public DateTime CreatedAt { get; private set; }

    private Client() { }

    public Client(Guid userId, string name, string email, string document)
    {
        ValidateUserId(userId);
        ValidateName(name);
        var normalizedEmail = ValidateEmail(email);
        var normalizedDocument = ValidateDocument(document);

        Id = Guid.NewGuid();
        UserId = userId;
        Name = name.Trim();
        Email = normalizedEmail;
        Document = normalizedDocument;
        CreatedAt = DateTime.UtcNow;
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new DomainException("O ID do usuário é obrigatório.");
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do cliente é obrigatório.");
    }

    private static string ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("O e-mail informado é inválido.");

        var trimmed = email.Trim();
        try
        {
            var address = new MailAddress(trimmed);
            if (!string.Equals(address.Address, trimmed, StringComparison.OrdinalIgnoreCase))
                throw new DomainException("O e-mail informado é inválido.");
        }
        catch (FormatException)
        {
            throw new DomainException("O e-mail informado é inválido.");
        }

        return trimmed.ToLowerInvariant();
    }

    private static string ValidateDocument(string document)
    {
        if (string.IsNullOrWhiteSpace(document))
            throw new DomainException("O documento (CPF/CNPJ) é inválido.");

        var digits = new string(document.Where(char.IsDigit).ToArray());

        if (digits.Length is not (11 or 14) || digits.Distinct().Count() == 1)
            throw new DomainException("O documento (CPF/CNPJ) é inválido.");

        if (!HasValidCheckDigits(digits))
            throw new DomainException("O documento (CPF/CNPJ) é inválido.");

        return digits;
    }

    private static bool HasValidCheckDigits(string digits)
        => digits.Length == 11 ? IsValidCpf(digits) : IsValidCnpj(digits);

    private static bool IsValidCpf(string digits)
    {
        var first = CalculateCheckDigit(digits[..9], [10, 9, 8, 7, 6, 5, 4, 3, 2]);
        if (first != digits[9] - '0')
            return false;

        var second = CalculateCheckDigit(digits[..10], [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);
        return second == digits[10] - '0';
    }

    private static bool IsValidCnpj(string digits)
    {
        var first = CalculateCheckDigit(digits[..12], [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
        if (first != digits[12] - '0')
            return false;

        var second = CalculateCheckDigit(digits[..13], [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
        return second == digits[13] - '0';
    }

    private static int CalculateCheckDigit(string digits, int[] weights)
    {
        var sum = 0;
        for (var i = 0; i < weights.Length; i++)
            sum += (digits[i] - '0') * weights[i];

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
