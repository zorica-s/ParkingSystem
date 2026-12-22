# ParkingSystem

Three services, a React frontend and the bank mobile app:

| Project | Address |
|---|---|
| Parking.Api | https://localhost:7174 |
| Psp.Api | https://localhost:7175 |
| Bank.Api | https://localhost:7176 |
| parking-web | http://localhost:5173 |
| bank-mobile | Expo app (phone), or http://localhost:8081 in the browser |

## Running locally

Requirements: .NET 10 SDK, SQL Server on `localhost` and Node.js.

1. Create the secrets (only once per computer). Secrets are not kept in the repository, they are saved in .NET user secrets on your machine. The script creates the JWT key, the bank card keys and the API keys between the services:

   ```
   powershell -ExecutionPolicy Bypass -File scripts\setup-secrets.ps1
   ```

2. Create the databases:

   ```
   dotnet ef database update --project Parking.Api
   dotnet ef database update --project Psp.Api
   dotnet ef database update --project Bank.Api
   ```

3. Run each service in its own terminal:

   ```
   dotnet run --project Parking.Api
   dotnet run --project Psp.Api
   dotnet run --project Bank.Api
   ```

4. Run the frontend in another terminal (in PowerShell use `npm.cmd`):

   ```
   cd parking-web
   npm install
   npm run dev
   ```

   Then open http://localhost:5173.

   After pulling changes with new migrations, run step 2 again.

## Bank mobile app (QR payment)

The buyer's bank app (React Native, Expo) in `bank-mobile`: log in, scan the QR code on the bank payment page, confirm. The money is taken from the logged-in user's account.

The address of the bank is set in one place, `bank-mobile/app.json` → `expo.extra.bankUrl`.

**In the browser (no phone):**

```
cd bank-mobile
npm install
npx expo start --web
```

Opens http://localhost:8081. There is no camera scanning here, paste the text from "QR code text" on the bank payment page instead.

**On a phone:**

The phone can't call `localhost` of the computer, and the development HTTPS certificate is valid only for `localhost`. So the bank is made reachable through a tunnel (a public HTTPS address that forwards requests to the bank on this computer):

1. Visual Studio: in the start button menu choose **Dev Tunnels → Create a Tunnel** (sign in, type *Persistent*, access *Public*), then start Bank.Api. The tunnel address (e.g. `https://abc123-7176.euw.devtunnels.ms`) is shown in the **Dev Tunnels** window.
2. Put that address in `bank-mobile/app.json` → `expo.extra.bankUrl`.
3. Install **Expo Go** on the phone, run `npx expo start` in `bank-mobile` and scan the QR code from the terminal (Android: in Expo Go, iPhone: with the camera). If the phone and the computer are not on the same Wi-Fi, use `npx expo start --tunnel`.

Test users: `marko` / `Marko123!` (10 000 RSD), `jelena` / `Jelena123!` (100 RSD), `petar` / `Petar123!` (EUR account, can't pay with IPS QR).

## Expiry e-mails

Parking.Api sends an e-mail before the parking ends (default 5 minutes, the user can change it on the Settings page).
A background job checks every 30 seconds.

In development no mail server is needed: e-mails are saved as `.eml` files in `Parking.Api/emails`
(open them with Outlook or Mail). To use a real SMTP server, set `Email:PickupDirectory` to empty,
set `Email:SmtpHost`, `Email:SmtpPort` and `Email:User` in `appsettings.json`, and keep the password in user secrets:

```powershell
dotnet user-secrets set "Email:Password" "<password>" --project Parking.Api
```

## Test cards

Bank.Api creates test accounts and cards the first time it starts. The CVV is not stored, it is calculated from the card and a secret key, so the CVVs are written to the Bank.Api console when it starts.

| Card number | Expiry | Owner | Account |
|---|---|---|---|
| 4111 1111 1111 1111 | 12/28 | Marko Markovic | 10 000 RSD |
| 4000 0566 5566 5556 | 01/24 (expired) | Marko Markovic | 10 000 RSD |
| 5555 5555 5555 4444 | 12/28 | Jelena Jovanovic | 100 RSD |
| 4012 8888 8888 1881 | 06/29 | Petar Petrovic | 200 EUR |
