# ParkingSystem

## Running locally

Requirements: .NET 10 SDK and SQL Server on `localhost`.

1. Set the JWT key (only once). Secrets are not kept in the repository, they are saved in user secrets on your machine:

   ```
   dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>" --project Parking.Api
   ```

2. Create the database:

   ```
   dotnet ef database update --project Parking.Api
   ```

3. Run the API:

   ```
   dotnet run --project Parking.Api
   ```

4. Run the frontend (needs Node.js), in another terminal:

   ```
   cd parking-web
   npm install
   npm run dev
   ```

   Then open http://localhost:5173.
