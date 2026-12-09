# Card payment: delayed confirmation

The Bank approved the payment, but its callback to the PSP was lost and the
webhook to Parking is late. Nobody relies on the visitor's redirect. The PSP
asks the Bank for the status on demand, the webhook outbox worker retries,
and Parking's reconciliation worker asks the PSP. Activation is idempotent, so
whichever arrives first activates the session and the rest change nothing.

```mermaid
sequenceDiagram
    autonumber
    actor V as Visitor
    participant PW as Parking Web
    participant PA as Parking.Api
    participant RW as Parking reconciliation worker
    participant PSP as Psp.Api
    participant OW as PSP webhook outbox worker
    participant BP as Bank.PaymentPage
    participant BA as Bank.Api

    Note over BP,BA: The Bank approved the payment and reserved the money
    BA-xPSP: Signed result callback
    Note over PSP,BA: PSP instance down or timeout. The Bank retries once, then gives up.
    BP->>PSP: Same-tab redirect to PSP return
    alt Visitor reaches the PSP
        PSP->>PSP: Transaction still Processing after waiting up to 5 s
        PSP->>BA: Status query: MERCHANT_ID, STAN, PSP_TIMESTAMP
        BA-->>PSP: Approved, amount, GLOBAL_TRANSACTION_ID, ACQUIRER_TIMESTAMP
        PSP->>PSP: Transaction Succeeded and webhook outbox row
        PSP->>PW: Same-tab redirect to SUCCESS_URL
    else Visitor closed the tab or lost the connection
        Note over V,PSP: Nobody asks yet. The reconciliation worker finds it.
    end

    OW->>PA: Signed webhook
    PA--xOW: 503 or timeout
    OW->>OW: Retry after 30 s, 2 min, 10 min, then hourly up to 24 h

    loop Every minute, orders Pending longer than 2 min
        RW->>RW: Claim pending orders (FOR UPDATE SKIP LOCKED)
        RW->>PSP: GET transaction status by MERCHANT_ORDER_ID (Bearer API key)
        opt Transaction pending with a Bank attempt
            PSP->>BA: Status query by STAN
            BA-->>PSP: Final status
            PSP->>PSP: Save status and webhook outbox row
        end
        PSP-->>RW: Status, amount, GLOBAL_TRANSACTION_ID
        RW->>PA: Apply status (idempotent): activate session or close order
    end
    Note over PA,OW: A later webhook for the same order changes nothing

    loop Return page: every 1 s, 2 s, then 5 s, up to 5 min
        PW->>PA: GET order status
        PA-->>PW: Current status
    end
    alt Final status within 5 min
        PW-->>V: Show the outcome
    else Still pending after 5 min
        PW-->>V: The outcome will appear in active sessions and history
        Note over V,PW: One more check when the page is visible again<br>or the connection comes back
    end
```
