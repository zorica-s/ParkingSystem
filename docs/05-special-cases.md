# 5. Special Cases

The 8 special cases from the specification. The rules are explained in more detail in [System design 1.5](01-system-design.md).

| # | Case | Problem | What we did | Where in the code |
|---|---|---|---|---|
| 1 | Amount is changed during payment | user pays less | The price is calculated on the backend and saved. PSP refuses the same order with another amount, and the bank takes the amount it saved | `OrderService`, `TransactionService` |
| 2 | A service is not available | we don't know if the payment passed | The payment stays `PENDING`. PSP asks the bank every 15 seconds and Parking asks PSP every minute, until they get the final status | `StatusCheckJob`, `PaymentCheckJob` |
| 3 | User closes the tab or loses connection | order stays open, or it is paid but there is no parking | The bank link expires after 10 minutes. If the user already paid, parking is activated even if they don't come back to the page | `PaymentRequestRepository`, `PaymentStatusService` |
| 4 | Double click on Pay | user pays twice | PSP allows one transaction per order, so both clicks get the same one. The bank link can be used only once | `TransactionService`, `PaymentRequestRepository` |
| 5 | Late confirmation | user paid, but there is no parking | Parking asks PSP for the status, it doesn't wait for the user to come back | `PaymentCheckJob` |
| 6 | Two extensions at the same time | parking is extended twice | Only one open extension per parking, the database doesn't allow a second one | `OrderService`, `ParkingDbContext` |
| 7 | Parking expires while the user pays for the extension | user paid for a parking that ended | If it was paid up to 10 minutes after the end, the parking is extended from the old end time. If not, the money is refunded. All changes are saved in the history | `PaymentStatusService` |
| 8 | Many payments from the same account at once | more money is spent than there is on the account | The bank checks and reserves the money in one `UPDATE`, so two payments can't take the same money | `PaymentRequestRepository` |

## 5.1 Refund

Sometimes the user paid but can't get the parking, for example the extension was paid too late or the vehicle already has an active parking. Then the order becomes `REFUND_PENDING` and Parking asks for the refund every minute until it is done. The bank returns the money only once, even if it gets the same request again.

## 5.2 What happens when a service is down

| Service | What happens |
|---|---|
| Parking is down after the payment | When it starts again, it asks PSP for the status and activates the parking |
| PSP is down when the bank sends the result | The bank has the result saved. When PSP starts again, it asks the bank |
| Bank is down before the user gets the payment page | User sees the error page. Nothing was paid, so the order becomes `FAILED` |
| Bank stops during the payment | The money and the status are saved together, so either both are saved or none. If none, the payment becomes `FAILED` |
