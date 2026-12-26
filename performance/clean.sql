-- Deletes the payments of the previous performance test. The users, vehicles and cards stay.
-- Only the *_Perf databases are used.
SET NOCOUNT ON;
DELETE ParkingDb_Perf.dbo.SessionStatusHistory;
DELETE ParkingDb_Perf.dbo.ParkingOrders;
DELETE ParkingDb_Perf.dbo.ParkingSessions;
DELETE PspDb_Perf.dbo.PaymentTransactions;
DELETE PspDb_Perf.dbo.AuditLogs;
DELETE BankDb_Perf.dbo.PaymentRequests;
DELETE BankDb_Perf.dbo.AuditLogs;
UPDATE BankDb_Perf.dbo.Accounts SET Reserved = 0;
