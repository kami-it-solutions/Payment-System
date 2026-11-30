# Session extension

The visitor extends an active session. An extension is a new order and a
new payment linked to the session. A session has at most one pending
extension (special case 6). The outcome is decided by paid_at, the time
the provider confirmed the payment, and every change is kept in
session_event (special case 7).

```mermaid
sequenceDiagram
    autonumber
    actor V as Visitor
    participant PW as Parking Web
    participant PA as Parking.Api
    participant NW as Expiry notification worker
    participant PSP as Psp.Api and checkout
    participant OW as PSP webhook outbox worker

    V->>PW: Click "Produži" on an active session
    PW->>PA: GET extension options
    PA->>PA: Session Active, zone allows extension,<br>extension_count below the maximum
    PA-->>PW: Allowed durations (max duration, paid hours) and prices,<br>or the pending extension's checkout URL
    V->>PW: Choose duration, click "Plati"
    PW->>PA: POST extension order<br>Idempotency-Key, duration, shown amount
    PA->>PA: Recalculate price and compare with the shown price
    alt No pending extension for this session
        PA->>PA: Save order (Extension, Pending), the unique partial index<br>allows one pending extension per session
        PA->>PSP: POST init transaction (Bearer API key)
        PSP-->>PA: 201 transaction id, checkout URL
        PA-->>PW: 201 order id, checkout URL
    else A pending extension already exists (second tab, double click)
        PA->>PA: Insert fails on the unique partial index
        PA-->>PW: 200 the pending order's id and checkout URL
    end
    PW->>PSP: Same-tab redirect to checkout
    Note over V,PSP: Payment as in the card payment happy path.<br>The session keeps its end time until the outcome arrives.
    opt The session end passes before the webhook arrives
        NW->>NW: Session Expired, session_event Expired
    end
    OW->>PA: Signed webhook<br>MERCHANT_ORDER_ID, status, amount, GLOBAL_TRANSACTION_ID, paid_at
    PA->>PA: Verify signature, compare amount with the order
    alt Payment failed, error or expired
        PA->>PA: Order Failed, Error or Expired, session unchanged
    else Paid before the session ended (paid_at not after ends_at)
        PA->>PA: One conditional update: ends_at = old ends_at + duration,<br>extension_count + 1, status Active
        PA->>PA: session_period from the old ends_at, session_event Extended<br>(Expired to Active when it was already marked)
        PA->>PA: Move the scheduled notification to the new end
    else Paid after the end, zone rules allow a session now
        PA->>PA: Restart now for the paid duration, status Active
        PA->>PA: session_period from now, session_event ResumedAfterExpiry<br>with the gap between the old end and now
        PA->>PA: Schedule the notification for the new end
    else Paid after the end, zone rules do not allow it now
        PA->>PA: Order RefundPending, session_event ExtensionRejected
        Note over PA: Refund as in the card payment refund diagram
    end
    PA-->>OW: 200
    loop Return page polling, as in the happy path
        PW->>PA: GET order status
        PA-->>PW: Status, new end, and the gap when the session restarted
    end
    PW-->>V: Extended, restarted with the gap shown, refund or failure
```
