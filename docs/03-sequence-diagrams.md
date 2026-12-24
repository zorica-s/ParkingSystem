# 3. Sequence Diagrams

## 3.1 Start parking and pay by card

![3.1](images/3.1.png)

If something technical goes wrong (a service is not reachable), the user goes to ERROR_URL and the order stays `PENDING` until the status check (3.2) gets the final status. If the payment went through but the session can't be activated, the money is refunded (3.5).

## 3.2 Status check

Parking doesn't depend only on the status message from PSP. When an order is `PENDING` for too long (message lost, service was down, user closed the tab), Parking asks for the status itself.

![3.2](images/3.2.png)

PSP asks the bank for its `PENDING` transactions in its own job (every 15 seconds), so when Parking asks, PSP returns the status that it already has.

If PSP is not reachable, the order stays `PENDING` and it is checked again after a minute. Orders that are already `PAID`, `FAILED` or `REFUNDED` are not changed, so if the same status comes twice nothing happens. `EXPIRED` is treated the same as `FAILED`.

## 3.3 QR payment

![3.3](images/3.3.png)

If the status message gets lost, the status check (3.2) gets the final QR status from the bank.

## 3.4 Parking extension

The session has to be `ACTIVE` when the user starts the extension. If it expires while the user is paying, the extension is still accepted when `PaidAt <= old EndTime + 10 min`. In that case the session is `ACTIVE` again and the extra time is added to the old EndTime. If not, the session stays the same and the money is refunded.

![3.4](images/3.4.png)

## 3.5 Refund

Refund is used when the payment went through but the session couldn't be activated (3.1) or extended (3.4). The money goes back the same way it was paid. Before the first step Parking saves the order as `REFUND_PENDING`, so if PSP or the bank is not reachable the refund is tried again every minute.

![3.5](images/3.5.png)

## 3.6 Session expiry and notification

![3.6](images/3.6.png)

If the e-mail can't be sent, NotificationSent stays `false` and the job tries again next time.
