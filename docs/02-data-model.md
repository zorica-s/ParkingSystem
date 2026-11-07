# 2. Data Model

There are three databases: ParkingDb, PspDb and BankDb. They are not connected with foreign keys, only with IDs that are sent through the APIs:

- MerchantOrderId - Parking and PSP
- Stan + PspTimestamp - PSP and Bank
- GlobalTransactionId - all three

## 2.1 ParkingDb

![Parking Data Model](images/parkingDb.png)

Unique constraints:
- `Vehicle (UserId, PlateNumber)`
- `ParkingSession (VehicleId)` where `Status = 'ACTIVE'`, so a vehicle can't have two active sessions
- `ParkingOrder (SessionId)` where `Type = 'EXTENSION'` and `Status IN ('CREATED','PENDING')`, so a session can have only one extension in progress

## 2.2 PspDb

![Psp Data Model](images/pspDb.png)

Unique constraints:
- `PaymentTransaction (ClientId, MerchantOrderId)`

## 2.3 BankDb

![Bank Data Model](images/bankDb.png)

Unique constraints:
- `PaymentRequest (MerchantId, Stan, PspTimestamp)`
- `PaymentRequest (GlobalTransactionId)`, only for rows where it is not null (unpaid requests don't have it yet)
- `Merchant (AccountId)`, one merchant per account

CVV is entered by the user when paying and it is only used for checking, the bank never saves it.
