namespace Bank.Api.Services;

public interface ICardSecurityService
{
    // Encrypts the card number before it is saved (AES-GCM).
    byte[] EncryptPan(string pan);

    // Hash of the card number, used to find a card without decrypting all of them.
    string HashPan(string pan);

    // The CVV is not stored. It is calculated from the card data and a secret key,
    // the same way every time, so the bank can check what the user typed.
    string CalculateCvv(string pan, int expMonth, int expYear);
}
