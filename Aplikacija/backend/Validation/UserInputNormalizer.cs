using System.Text.RegularExpressions;

namespace TrenboloneAPI.Validation;

public static class UserInputNormalizer
{
    public static string NormalizePhoneNumber(string? phoneNumber)
    {
        var digits = Regex.Replace(phoneNumber ?? string.Empty, @"\D", string.Empty);

        if (digits.StartsWith("381", StringComparison.Ordinal))
            digits = digits[3..];

        if (digits.StartsWith('0'))
            digits = digits[1..];

        if (digits.Length is < 8 or > 9 || digits[0] != '6')
            throw new ArgumentException("Broj telefona mora biti u formatu +381 6X XXX XXX ili +381 6X XXX XXXX.");

        return $"+381 {digits[..2]} {digits[2..5]} {digits[5..]}";
    }

    public static string NormalizeAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
            return string.Empty;

        var trimmed = address.Trim();

        if (trimmed.Length > 200)
            throw new ArgumentException("Adresa moze imati najvise 200 karaktera.");

        return trimmed;
    }
}
