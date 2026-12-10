using System.Text.RegularExpressions;

namespace Bank.Api.Services;

// Checks of the card payment form (specification, card payment step 4).
public static class CardValidator
{
    public class Result
    {
        public List<string> Errors { get; } = new();
        public string Pan { get; set; } = "";
        public int ExpMonth { get; set; }
        public int ExpYear { get; set; }
        public bool IsValid => Errors.Count == 0;
    }

    public static Result Validate(string? pan, string? holderName, string? expiry, string? cvv, DateTime now)
    {
        var result = new Result();

        // Card number: digits only (spaces allowed while typing), 13-19 digits, Luhn check.
        result.Pan = (pan ?? "").Replace(" ", "");
        if (!Regex.IsMatch(result.Pan, @"^\d{13,19}$") || !PassesLuhn(result.Pan))
        {
            result.Errors.Add("Card number is not valid.");
        }

        if (string.IsNullOrWhiteSpace(holderName))
        {
            result.Errors.Add("Card holder name is required.");
        }

        // Expiry date: MM/YY, and the card must not be expired.
        var match = Regex.Match(expiry ?? "", @"^(0[1-9]|1[0-2])/(\d{2})$");
        if (!match.Success)
        {
            result.Errors.Add("Expiry date must be in MM/YY format.");
        }
        else
        {
            result.ExpMonth = int.Parse(match.Groups[1].Value);
            result.ExpYear = 2000 + int.Parse(match.Groups[2].Value);

            // A card is valid until the end of its expiry month.
            if (result.ExpYear < now.Year || (result.ExpYear == now.Year && result.ExpMonth < now.Month))
            {
                result.Errors.Add("The card has expired.");
            }
        }

        if (!Regex.IsMatch(cvv ?? "", @"^\d{3}$"))
        {
            result.Errors.Add("Security code (CVV) must have 3 digits.");
        }

        return result;
    }

    // Luhn formula: from the right, double every second digit (subtract 9 if it is over 9),
    // add all digits together. The card number is valid if the sum ends with 0.
    public static bool PassesLuhn(string digits)
    {
        var sum = 0;
        var doubleIt = false;

        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var digit = digits[i] - '0';
            if (doubleIt)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }
            sum += digit;
            doubleIt = !doubleIt;
        }

        return sum % 10 == 0;
    }
}
