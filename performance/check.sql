-- Checks after the performance test: nothing lost and nothing paid twice. Every row has to be OK.
SET NOCOUNT ON;

SELECT 'Parking orders' AS [What], Status, COUNT(*) AS Number, SUM(Amount) AS Amount FROM ParkingDb_Perf.dbo.ParkingOrders GROUP BY Status
UNION ALL SELECT 'PSP transactions', Status, COUNT(*), SUM(Amount) FROM PspDb_Perf.dbo.PaymentTransactions GROUP BY Status
UNION ALL SELECT 'Bank payments', Status, COUNT(*), SUM(Amount) FROM BankDb_Perf.dbo.PaymentRequests GROUP BY Status
UNION ALL SELECT 'Parking sessions', Status, COUNT(*), NULL FROM ParkingDb_Perf.dbo.ParkingSessions GROUP BY Status;

WITH Payments AS (
    SELECT o.Status AS OrderStatus, t.Status AS PspStatus, p.Status AS BankStatus, o.SessionId,
           o.Amount AS OrderAmount, t.Amount AS PspAmount, p.Amount AS BankAmount,
           o.Currency AS OrderCurrency, t.Currency AS PspCurrency, p.Currency AS BankCurrency
    FROM ParkingDb_Perf.dbo.ParkingOrders o
    LEFT JOIN PspDb_Perf.dbo.PaymentTransactions t ON t.MerchantOrderId = o.MerchantOrderId
    LEFT JOIN BankDb_Perf.dbo.PaymentRequests p ON p.PaymentId = t.PaymentId
)
SELECT 'Paid in the bank, but not PAID in PSP and Parking' AS [Check], COUNT(*) AS Number, IIF(COUNT(*) = 0, 'OK', 'ERROR') AS Result
FROM Payments WHERE BankStatus = 'SUCCESS' AND (PspStatus <> 'SUCCESS' OR OrderStatus <> 'PAID' OR SessionId IS NULL)
UNION ALL
SELECT 'PAID in Parking, but not paid in the bank', COUNT(*), IIF(COUNT(*) = 0, 'OK', 'ERROR')
FROM Payments WHERE OrderStatus = 'PAID' AND ISNULL(BankStatus, '') <> 'SUCCESS'
UNION ALL
SELECT 'Payments with a different amount or currency in the three databases', COUNT(*), IIF(COUNT(*) = 0, 'OK', 'ERROR')
FROM Payments WHERE OrderAmount <> PspAmount OR PspAmount <> BankAmount OR OrderCurrency <> PspCurrency OR PspCurrency <> BankCurrency
UNION ALL
SELECT 'Payments without a final status', COUNT(*), IIF(COUNT(*) = 0, 'OK', 'ERROR')
FROM Payments WHERE OrderStatus IN ('CREATED', 'PENDING') OR ISNULL(PspStatus, 'PENDING') IN ('CREATED', 'PENDING') OR ISNULL(BankStatus, 'CREATED') = 'CREATED'
UNION ALL
SELECT 'Orders with more than one payment', COUNT(*), IIF(COUNT(*) = 0, 'OK', 'ERROR')
FROM (SELECT MerchantOrderId FROM PspDb_Perf.dbo.PaymentTransactions GROUP BY MerchantOrderId HAVING COUNT(*) > 1) d
UNION ALL
SELECT 'Accounts where the reserved money is not equal to the payments', COUNT(*), IIF(COUNT(*) = 0, 'OK', 'ERROR')
FROM BankDb_Perf.dbo.Accounts a
WHERE a.Reserved <> ISNULL((SELECT SUM(p.Amount) FROM BankDb_Perf.dbo.PaymentRequests p WHERE p.PayerAccountId = a.Id AND p.Status = 'SUCCESS'), 0)
UNION ALL
SELECT 'Accounts with more reserved money than they have', COUNT(*), IIF(COUNT(*) = 0, 'OK', 'ERROR')
FROM BankDb_Perf.dbo.Accounts WHERE Reserved > Balance;
