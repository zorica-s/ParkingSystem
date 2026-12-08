# ParkingSystem

Three services and a React frontend:

| Project | Address |
|---|---|
| Parking.Api | https://localhost:7174 |
| Psp.Api | https://localhost:7175 |
| Bank.Api | https://localhost:7176 |
| parking-web | http://localhost:5173 |

## Running locally

Requirements: .NET 10 SDK, SQL Server on `localhost` and Node.js.

1. Set the secrets (only once). Secrets are not kept in the repository, they are saved in user secrets on your machine:

   ```
   dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>" --project Parking.Api
   dotnet user-secrets set "Bank:CardEncryptionKey" "<32 random bytes, base64>" --project Bank.Api
   dotnet user-secrets set "Bank:CardHashKey" "<32 random bytes, base64>" --project Bank.Api
   dotnet user-secrets set "Bank:CvvKey" "<32 random bytes, base64>" --project Bank.Api
   ```

   A random base64 key can be made in PowerShell with:
   `[Convert]::ToBase64String((1..32 | ForEach-Object { Get-Random -Maximum 256 }) -as [byte[]])`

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

## Test cards

Bank.Api creates test accounts and cards the first time it starts. The CVV is not stored, it is calculated from the card and a secret key, so the CVVs are written to the Bank.Api console when it starts.

| Card number | Expiry | Owner | Account |
|---|---|---|---|
| 4111 1111 1111 1111 | 12/28 | Marko Markovic | 10 000 RSD |
| 4000 0566 5566 5556 | 01/24 (expired) | Marko Markovic | 10 000 RSD |
| 5555 5555 5555 4444 | 12/28 | Jelena Jovanovic | 100 RSD |
| 4012 8888 8888 1881 | 06/29 | Petar Petrovic | 200 EUR |
