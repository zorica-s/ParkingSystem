# 6. Performance Test

Scenario from the specification: at least 2000 users buy a parking and pay by card at the same time. The test is made with Locust and it is in the `performance` folder.

## 6.1 How we tested

- One instance of each service (Parking, PSP, bank) and SQL Server, all on one computer (Ryzen 7, 8 cores). Locust runs on the same computer.
- 2000 registered users, each with their own vehicle and card. They all start at the same moment and don't wait between the steps.
- Every user does the whole purchase: order, Pay, PSP page, choose card, bank page, pay, return to the shop, check that the order is `PAID`.
- The test uses separate databases (`ParkingDb_Perf`, `PspDb_Perf`, `BankDb_Perf`).
- After the test `check.sql` compares the three databases.

## 6.2 Results

| Test | Paid | Errors | Purchases per second | Half of the users finished in | 95% finished in |
|---|---|---|---|---|---|
| 500 users | 500 | 0 | 85 | 3.4 s | 3.8 s |
| 1000 users | 1000 | 0 | 104 | 8.4 s | 9.5 s |
| 2000 users | 2000 | 0 | 141 | 13 s | 14 s |
| 2000 users, all with the same card, money for 1000 parkings | 1000, the other 1000 refused | 0 | 63 | 29 s | 32 s |

In every test no payment was lost, nobody paid twice, every payment had the same amount in all three databases, and the reserved money was equal to the sum of the payments. In the last test exactly 500 of 500 EUR was reserved.

The numbers are different from run to run: for 2000 users between 111 and 145 purchases per second, and with the same card between 63 and 131. The computer runs the services, the database and all the users, so on separate servers it should be faster.

## 6.3 Where the problems can happen

| When | Endpoint or step | Component | What happens | Solution |
|---|---|---|---|---|
| All users come at once | all steps from `POST /api/orders` to `POST /pay/{id}` | all three services, processor | requests wait, 1-3 s on average for one step. Which step is the slowest is different from run to run | requests wait and are not refused, because the code is async and doesn't block threads. One HTTPS connection is used for more requests |
| Many payments from one account | `POST /pay/{id}` | bank, one row in `Accounts` | payments wait for each other, 6.7 s instead of 1.8 s on average | money is checked and reserved in one `UPDATE`, so it can't go below zero |
| Many payments to the same merchant | `POST /pay/{id}` | bank, merchant account | could be the same problem for all buyers | the merchant account is not changed during the payment, only the buyer's money is reserved |
| Service is too slow or stops | messages between bank, PSP and Parking | PSP, Parking | the result of the payment could be lost | the order stays `PENDING` and the status check gets the result later |
| Many logins | `POST /api/auth/login`, `/register` | Parking, processor | password hashing is slow on purpose, 2000 registrations took about 35 s | 10 requests per minute from one IP address. In the test the users are registered before the measuring |

## 6.4 Is one instance enough?

Yes for this scenario, because all 2000 purchases passed without errors. More instances on the same computer would share the same processor, so they wouldn't help much. If they are needed later, the services keep everything in the database, so they can run behind a load balancer.

## 6.5 How to run it

Python 3.13 is needed. Only the first time:

```
py -3.13 -m venv performance\.venv
performance\.venv\Scripts\pip install -r performance\requirements.txt
```

Stop the services and then:

```
powershell -ExecutionPolicy Bypass -File performance\run-test.ps1
powershell -ExecutionPolicy Bypass -File performance\run-test.ps1 -SharedCard
```

The first one is the main test, the second one is with the same card for everybody. With `-SkipBuild` it starts faster if the code hasn't changed. The report with charts is saved in `performance\results`.
