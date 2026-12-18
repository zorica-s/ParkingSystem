using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Bank.Api.Services;

// IPS QR code in the NBS format ("IPS skeniraj"), type PR (payment order), so any mBanking app can read it.
// Example: K:PR|V:01|C:1|R:160000000000000949|N:Parking Novi Sad|I:RSD60,00|SF:221|S:Parking|RO:0012345678901234567890
//   K  - type of the code (PR)        V  - version (01)         C  - character set (1 = UTF-8)
//   R  - payee account (18 digits)    N  - payee name           I  - currency and amount (only RSD, decimal comma)
//   P  - payer name (optional)        SF - payment code (3 digits)
//   S  - payment purpose (optional)   RO - payment reference: model (2 digits) + reference (optional)
public static class IpsQrCode
{
    // Tags must be in this order.
    private static readonly string[] TagOrder = ["K", "V", "C", "R", "N", "I", "P", "SF", "S", "RO"];
    private static readonly string[] RequiredTags = ["K", "V", "C", "R", "N", "I", "SF"];

    public class QrData
    {
        public string AccountNumber { get; set; } = "";
        public string PayeeName { get; set; } = "";
        public decimal AmountRsd { get; set; }
        public string PaymentCode { get; set; } = "";
        public string? Purpose { get; set; }
        public string? Reference { get; set; }     // without the model, the model is always 00
    }

    public class ValidationResult
    {
        public List<string> Errors { get; set; } = new();
        public bool IsValid => Errors.Count == 0;
        public QrData? Data { get; set; }
    }

    // Generator: makes the text that is put into the QR image.
    public static string Create(QrData data)
    {
        var amount = data.AmountRsd.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');

        var parts = new List<string>
        {
            "K:PR", "V:01", "C:1",
            $"R:{data.AccountNumber}",
            $"N:{data.PayeeName}",
            $"I:RSD{amount}",
            $"SF:{data.PaymentCode}"
        };
        if (!string.IsNullOrEmpty(data.Purpose))
        {
            parts.Add($"S:{data.Purpose}");
        }
        if (!string.IsNullOrEmpty(data.Reference))
        {
            parts.Add($"RO:00{data.Reference}");
        }

        return string.Join("|", parts);
    }

    // Validator: checks a scanned text with the same rules as the NBS format.
    public static ValidationResult Validate(string? text)
    {
        var result = new ValidationResult();
        if (string.IsNullOrWhiteSpace(text))
        {
            result.Errors.Add("QR code is empty.");
            return result;
        }

        // 1. Split into TAG:value pairs, check that tags are known, not repeated and in the right order.
        var values = new Dictionary<string, string>();
        var lastIndex = -1;
        foreach (var part in text.Split('|'))
        {
            var colon = part.IndexOf(':');
            if (colon <= 0)
            {
                result.Errors.Add($"Wrong part \"{part}\" (expected TAG:value).");
                return result;
            }

            var tag = part[..colon];
            var index = Array.IndexOf(TagOrder, tag);
            if (index < 0)
            {
                result.Errors.Add($"Unknown tag {tag}.");
                return result;
            }
            if (index <= lastIndex)
            {
                result.Errors.Add($"Tag {tag} is repeated or in the wrong order.");
                return result;
            }

            lastIndex = index;
            values[tag] = part[(colon + 1)..];
        }

        foreach (var tag in RequiredTags.Where(t => !values.ContainsKey(t)))
        {
            result.Errors.Add($"Tag {tag} is missing.");
        }
        if (!result.IsValid)
        {
            return result;
        }

        // 2. Check each value.
        if (values["K"] != "PR") result.Errors.Add("K must be PR.");
        if (values["V"] != "01") result.Errors.Add("V must be 01.");
        if (values["C"] != "1") result.Errors.Add("C must be 1.");
        if (!IsValidAccount(values["R"])) result.Errors.Add("R is not a valid account number (18 digits, control number).");
        if (values["N"].Length is < 1 or > 70) result.Errors.Add("N must have 1 to 70 characters.");
        if (values.TryGetValue("P", out var payer) && payer.Length > 70) result.Errors.Add("P can have at most 70 characters.");
        if (!Regex.IsMatch(values["SF"], "^[12][0-9]{2}$")) result.Errors.Add("SF must be a 3-digit payment code.");
        if (values.TryGetValue("S", out var purpose) && purpose.Length > 35) result.Errors.Add("S can have at most 35 characters.");

        var amountMatch = Regex.Match(values["I"], "^RSD([0-9]{1,15}),([0-9]{0,2})$");
        decimal amount = 0;
        if (!amountMatch.Success)
        {
            result.Errors.Add("I must be RSD and an amount with a decimal comma (e.g. RSD60,00).");
        }
        else
        {
            // The decimal part can be empty (e.g. "RSD60,"), then it is 0.
            var decimals = amountMatch.Groups[2].Value;
            amount = decimal.Parse($"{amountMatch.Groups[1].Value}.{(decimals == "" ? "0" : decimals)}", CultureInfo.InvariantCulture);
            if (amount <= 0) result.Errors.Add("The amount must be greater than 0.");
        }

        string? reference = null;
        if (values.TryGetValue("RO", out var ro))
        {
            if (!Regex.IsMatch(ro, "^00[0-9]{1,23}$"))
            {
                result.Errors.Add("RO must be model 00 and a reference of up to 23 digits.");
            }
            else
            {
                reference = ro[2..];
            }
        }

        if (result.IsValid)
        {
            result.Data = new QrData
            {
                AccountNumber = values["R"],
                PayeeName = values["N"],
                AmountRsd = amount,
                PaymentCode = values["SF"],
                Purpose = purpose,
                Reference = reference
            };
        }
        return result;
    }

    // Serbian account number: 3 digits bank + 13 digits account + 2 control digits (ISO 7064, mod 97).
    public static bool IsValidAccount(string account)
    {
        if (!Regex.IsMatch(account, "^[0-9]{18}$"))
        {
            return false;
        }

        var control = 98 - (int)(BigInteger.Parse(account[..16]) * 100 % 97);
        return control == int.Parse(account[16..]);
    }
}
