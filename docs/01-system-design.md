# 1. System Design

## 1.1 Technologies

The system has 3 backend services written in ASP.NET Core Web API with Entity Framework Core. Each service has its own SQL Server database. Frontend is done in React. Services talk to each other over HTTPS and every request has an API key in the header.

## 1.2 Architecture

![Architecture Diagram](images/architecture.png)

Solid arrows are API calls between services, dashed arrows are browser redirects between pages.

- Parking System - users, vehicles, zones, price calculation, orders, parking sessions, extensions and notifications.
- PSP - keeps the clients (parking system is one of them) and which payment methods each client uses. It creates transactions, sends them to the bank and returns the status to the client. The user picks the payment method on the PSP checkout page.
- Bank - accounts and cards, reserving money and transaction status. The bank payment page shows the card form or the QR code. We assume that buyer and seller have accounts in the same bank.
- The PSP supports multiple clients and uses a pluggable payment provider architecture. Each payment method is implemented as a separate provider, allowing new payment methods to be added without changing the main transaction processing flow. Each client can enable or disable the payment methods it supports.
## 1.3 Data exchange between Parking and PSP

Some data is sent with every request and some is saved in PSP only once, when the client is registered.

| Field | Where it is kept | Sent with each request |
|---|---|---|
| MERCHANT_ID | Parking config and PSP | yes |
| API_KEY | Parking config, PSP keeps a hash | yes, in `X-Api-Key` header |
| AMOUNT, CURRENCY | parking order | yes |
| MERCHANT_ORDER_ID | parking order | yes |
| MERCHANT_TIMESTAMP | parking order | yes |
| SUCCESS_URL, FAILED_URL, ERROR_URL | PSP, saved once per client | no |

PSP sends to the bank: bank MERCHANT_ID, AMOUNT, CURRENCY, STAN and PSP_TIMESTAMP.

Each call between services uses an API key. The receiving side only keeps the hash of the key and compares it with the hash of the key it got:

| Call | Sender keeps the key in | Receiver keeps the hash in |
|---|---|---|
| Parking to PSP | Parking config | `Client.ApiKeyHash` |
| PSP to Parking (payment status) | `Client.CallbackKeyEncrypted` | Parking config |
| PSP to Bank | PSP config | `Merchant.ApiKeyHash` |
| Bank to PSP (payment result) | Bank config | PSP config |

## 1.4 Statuses

Order: `CREATED` -> `PENDING` -> `PAID` or `FAILED`. If the order is paid but the session could not be activated or extended, it goes to `REFUND_PENDING` and then to `REFUNDED`, so `PAID` always means that the user got the parking. Extension is also an order, just linked to an existing session.

Session: `ACTIVE` -> `EXPIRED`. It can go back to `ACTIVE` only in the case when an extension was paid in time but the confirmation came late (see 1.5). Session is created only after the first order is paid.

PSP transaction: `CREATED` -> `PENDING` (user picked the method, before calling the bank) -> `SUCCESS`, `FAILED` or `EXPIRED`. If the user doesn't pick a method in 15 minutes it goes from `CREATED` to `EXPIRED`. `SUCCESS` can become `REFUNDED`.

## 1.5 Rules

Zone has min and max duration, charging hours, price per hour, currency, and if extension is allowed and how many times. A vehicle can have only one active session.

The price is calculated on the backend and saved on the order, and it doesn't change after that. For card payment the same amount goes to PSP and to the bank form. For QR payment the bank converts the amount to RSD with its exchange rate.

Starting payment: when the user clicks Pay on a new parking order, Parking checks again that the vehicle has no active session and that the zone is in its charging hours, because the order may have been made earlier. If not, a `CREATED` order is set to `FAILED` and PSP is not called. A `PENDING` order is only refused, because its payment may already be in progress. Then Parking first sets the order to `PENDING` and then calls PSP to create the transaction. If the user clicks Pay again, Parking sends the same MerchantOrderId and PSP returns the transaction it already has, so no second transaction is made. If PSP never created the transaction (status check gets "not found"), the order is set to `FAILED`.

Activation: the session is activated only when Parking gets `SUCCESS` from PSP. SUCCESS_URL is only a page for the user, it doesn't activate anything. ERROR_URL is used when something technical goes wrong, and then the order stays `PENDING` until the status check finds the real status.

Status check: every minute Parking asks PSP for orders whose payment was started more than a minute ago (PaymentStartedAt) and that are still `PENDING`. PSP has its own job that asks the bank for `PENDING` transactions every 15 seconds. If the bank doesn't know about the payment, or it didn't return the payment link in 2 minutes, the transaction is `FAILED` (the user never got the bank page, so nothing was paid). A wrong API key gives 401 and not 404, so it can't look like a payment that doesn't exist. If the transaction is still `CREATED` after 15 minutes, the user never picked a method, so PSP sets it to `EXPIRED`. This way we cover lost messages, services that were down, closed tabs, late confirmations and the final status of QR payments.

Extension: only for an `ACTIVE` session, in a zone that allows it, during the charging hours, and while the session has fewer extensions than the zone maximum. The user can buy from 15 minutes up to the time that is left until the zone's maximum duration (the whole parking can't be longer than the zone maximum). Only one extension at a time: a `CREATED` extension that was never sent to the PSP is cancelled when a new one is made, a `PENDING` one blocks a new one, and a unique index in the database stops two extensions made at the same moment. Before the extension is sent to the PSP, Parking checks again that the session is still active.

Extension paid after the parking expired: the session has to be `ACTIVE` when the user starts the extension. If it expires while the user is still paying, we still accept the extension if `PaidAt <= old EndTime + 10 min` (payment link lasts 10 minutes). Then the session is `ACTIVE` again and the extra time is added to the old EndTime. If not, the session stays the same and the money is refunded. All changes go to `SessionStatusHistory`.

Stuck payment in the bank: if the bank stops after the link was used and before the money was reserved, no money was taken (the reservation and `SUCCESS` are saved together). Such a payment becomes `FAILED` 5 minutes after the link expires, and PSP finds it with the status check.

No answer in time: if a service doesn't answer in 10 seconds, it is handled the same as when it is not reachable. The result is not known, so the status doesn't change and the status check finds it later.

Refund: if the payment went through but the session can't be activated or extended, Parking saves the order as `REFUND_PENDING`. The same job that does the status check asks PSP for the refund every minute, PSP asks the bank through the plug-in of the payment method that was used, and the bank releases the reserved money on the account that paid (for QR the amount in RSD). Then the payment, the transaction and the order become `REFUNDED`. The whole amount is always refunded. If a service is not reachable, the order stays `REFUND_PENDING` and it is tried again. The bank changes `SUCCESS` to `REFUNDED` with one `UPDATE` in the same database transaction as the reserved money, so a repeated request never returns the money twice.

Expiry and notifications: a background job runs every 30 seconds. It sets sessions with passed EndTime to `EXPIRED` and sends notifications for sessions that reached NotifyAt (`EndTime - NotifyMinutesBefore`, default 5 min). The notification is an e-mail with the vehicle, zone, end time and a link for extension. NotificationSent is set only if the e-mail was sent, otherwise the job tries again next time. NotifyAt is calculated again after an extension (and NotificationSent goes back to false), and when the user changes the notification time on the Settings page (1-60 min). In development the e-mails are saved as `.eml` files in `Parking.Api/emails` (Email:PickupDirectory), for a real mail server Email:SmtpHost is set instead.

Two requests at the same moment: the bank's message and the status check can process the same payment together. The first save wins and the second one changes nothing:

- PSP transaction, parking order and parking session: `Status` is a concurrency token (`UPDATE ... WHERE Id = @id AND Status = @oldStatus`). In PSP the request that lost stops and doesn't notify the client. In Parking it loads the data again (up to 3 times), and usually finds the order already `PAID`. The order, session and history are saved in one transaction.
- Bank payment and session expiry: one `UPDATE` with a condition, so expiry can't overwrite a payment that is being paid or a session that was just extended.
- Pay clicked twice at the same moment: the unique index in PSP allows one transaction per order, and both requests get the same checkout link.

## 1.6 Special cases

| # | Case | How we handle it |
|---|---|---|
| 1 | Amount changes during payment | amount is fixed on the order, PSP rejects the same order id with another amount, amount on the bank form can't be changed |
| 2 | Service is not available | status check (1.5), order stays `PENDING` until we get the final status |
| 3 | User closes the tab | bank payment link expires after 10 min, PSP transaction without a chosen method expires after 15 min. If the user already paid, Parking still gets the status from PSP or from the status check |
| 4 | Double click | Pay button is disabled, MerchantOrderId is unique per client in PSP so the same transaction is returned, bank payment link can be used only once |
| 5 | Late confirmation | status check (1.5) |
| 6 | Two extensions at the same time | only one extension in progress per session |
| 7 | Parking expires during extension payment | rule in 1.5 |
| 8 | The bank checks the available balance and reserves the money atomically, so simultaneous payments cannot reserve more money than the account has available.

## 1.7 Security

- Card data is entered only on the bank page, Parking and PSP never get it.
- Bank keeps the card number encrypted and shows only the last 4 digits. CVV is not saved.
- HTTPS everywhere, API keys between services (only hashes are saved).
- User passwords are hashed, login with JWT.
- Changes of payment status are written to `AuditLog`, without card data.
- IDs in the payment links are random GUIDs, so they can't be guessed.
- Rate limiting by IP address: 10 login or registration requests per minute (Parking and the bank app login), more than that gets 429. The limit is in the configuration.

PCI DSS requirements for the bank payment:

| Requirement | How it is done in the bank |
|---|---|
| 3 Protect stored account data | card number encrypted with AES-256-GCM, a keyed hash (HMAC) is used to find the card, only the last 4 digits are readable, CVV is never saved, keys are outside the code and the database |
| 4 Protect card data in transmission | HTTPS only, TLS 1.2 and 1.3, card data is sent only from the bank page to the bank |
| 7 Restrict access | everything needs a login unless it is explicitly marked as public, a bank client sees and uses only their own account, a separate API key for each direction between services |
| 8 Identify and authenticate users | every user has their own username, passwords are hashed, 5 wrong passwords lock the login for 30 minutes, the login is valid 15 minutes |
| 10 Log and monitor access | `AuditLogs` table: time, action, success, who, IP address, details. Logins, card and QR payments, refunds and refused API keys. The application only adds rows |

The bank pages also send headers that forbid saving the page (`no-store`), scripts, and showing the page inside another site (`Content-Security-Policy`).

## 1.8 Calls between services

Here are only the calls between the services. Endpoints for the user (login, vehicles, zones, orders...) will be added during implementation.

| From - To | Call | What it does |
|---|---|---|
| Parking - PSP | `POST /api/transactions` | create transaction, returns checkout link |
| Parking - PSP | `GET /api/transactions/{merchantOrderId}/status` | status check |
| Parking - PSP | `POST /api/transactions/{merchantOrderId}/refund` | refund |
| PSP - Bank | `POST /api/payments` | create payment request, returns PAYMENT_ID and PAYMENT_URL |
| PSP - Bank | `GET /api/payments/status` | status by MERCHANT_ID, STAN and PSP_TIMESTAMP |
| PSP - Bank | `POST /api/payments/{paymentId}/refund` | refund |
| Bank - PSP | `POST /api/bank/callback` | payment result |
| PSP - Parking | `POST /api/payments/status` | payment status |

Pages the user sees: PSP checkout page (choose payment method), bank payment page (PAYMENT_URL, card form or QR code) and Parking result pages (SUCCESS_URL, FAILED_URL, ERROR_URL).
