# Card payment: refund after rejected activation

The payment succeeded but Parking cannot activate the session, because the
vehicle already has an active session in the zone, paid hours have ended, or
the amount differs. The money goes back through the same payment method.
Every call is idempotent, so a retry after a timeout returns the money only
once. Temporary errors are not handled here: Parking answers 5xx and the
webhook is retried.

```mermaid
sequenceDiagram
    autonumber
    actor V as Visitor
    participant PW as Parking Web
    participant PA as Parking.Api
    participant RW as Parking reconciliation worker
    participant PSP as Psp.Api
    participant OW as PSP webhook outbox worker
    participant BA as Bank.Api

    OW->>PA: Signed webhook, status Succeeded
    PA->>PA: Verify signature
    PA->>PA: Activation rules fail
    PA->>PA: Order RefundPending, no session
    PA-->>OW: 200, no retry needed
    PW->>PA: GET order status
    PA-->>PW: RefundPending
    PW-->>V: Payment succeeded but the session could not start.<br>The money will be returned.

    loop Every minute until the refund has a final answer
        RW->>RW: Claim RefundPending orders (FOR UPDATE SKIP LOCKED)
        RW->>PSP: POST refund (Bearer API key)<br>transaction id, full amount, Idempotency-Key = order id
        PSP->>PSP: Find or create refund (Pending)
        PSP->>BA: Plug-in that took the payment: POST refund (HMAC or mTLS, TBD)<br>MERCHANT_ID, refund STAN, GLOBAL_TRANSACTION_ID, amount
        BA->>BA: Issuer module: release the reservation, once per payment
        BA-->>PSP: Refunded, refund id, ACQUIRER_TIMESTAMP
        PSP->>PSP: Refund Succeeded
        PSP-->>RW: Refunded
        RW->>PA: Order Refunded
    end
    Note over RW,BA: A timeout at any step is retried next minute<br>with the same Idempotency-Key and refund STAN

    PW-->>V: History shows the order as refunded
```
