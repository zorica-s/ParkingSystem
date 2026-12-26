# 4. PCI DSS

The specification asks for PCI DSS requirements 3, 4, 7, 8 and 10. We applied them to the payment through the bank, because only the bank has card data. Parking and PSP never get it.

## 4.1 Requirements

| Req. | What is needed | What we did | Where in the code |
|---|---|---|---|
| 3 | CVV must not be saved | we don't save it, the bank calculates it again when the user pays | `CardSecurityService` |
| 3 | card number must not be readable in the database | encrypted with AES-256 | `CardSecurityService` |
| 3 | finding a card without reading its number | we search by HMAC of the card number | `CardSecurityService` |
| 3 | show only a part of the card number | only the last 4 digits | `Card.PanLast4` |
| 3 | keys have to be protected | keys are in user secrets, not in the code or the database | `setup-secrets.ps1` |
| 4 | card data has to be encrypted while it is sent | HTTPS with TLS 1.2 or 1.3 | `Program.cs` |
| 7 | access only for those who need it | everything in the bank needs a login, except the endpoints marked as public. Services use API keys | `Program.cs`, `ApiKeyHasher` |
| 7 | user sees only their own data | the account is taken from the login token | `MobileController` |
| 8 | every user has their own login | unique username, password is saved as a hash | `MobileService` |
| 8 | protection from guessing passwords | after 5 wrong passwords the login is locked for 30 minutes | `MobileService` |
| 8 | login has a time limit | 15 minutes | `appsettings.json` |
| 8 | MFA with an authenticator app | not done yet | |
| 10 | log who did what and when | logins, payments, refunds and wrong API keys are saved, with time, IP address and result | `AuditService` |
| 10 | no card data in the log | only the last 4 digits | `CardPaymentService` |
| 10 | log must not be changed | the application can only add new rows | `AuditLogRepository` |

## 4.2 Other security points from the specification

These are for the whole system, not only for the bank.

| What is needed | What we did |
|---|---|
| safe communication between services | HTTPS and API keys, a different key for each direction |
| log of transactions | `AuditLogs` in PSP and bank, `SessionStatusHistory` in Parking |
| protection of API keys and other secrets | they are not in git. The service that receives an API key saves only its hash |
| nobody can change the amount or currency | the price is calculated on the backend, the amount from the browser is not used |
| nobody can change someone else's order | users can open only their own orders |
| nobody can send a false payment status | the status is accepted only with the right API key |

The bank also tells the browser not to save the card page, not to run scripts on it and not to show it inside another site.

## 4.3 What we don't have

A real bank would also need:

- changing the encryption keys from time to time and keeping them in a key vault
- a copy of the log on another server
- a real certificate, we use the development one

The bank prints the test cards with CVV in the console, but only in development.
