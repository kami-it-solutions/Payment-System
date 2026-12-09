# Card payment: abandonment

The visitor closes the tab or loses the connection during payment. Timeouts
close unfinished payments: Bank card form 10 minutes, PSP checkout 15 minutes
without a chosen method, Parking order 20 minutes when the PSP has no record
of it. A layer marks a payment expired only after a final answer from the next
layer, so a payment that did go through is never lost.

```mermaid
sequenceDiagram
    autonumber
    actor V as Visitor
    participant PW as Parking Web
    participant PA as Parking.Api
    participant RW as Parking reconciliation worker
    participant CW as PSP Checkout Web
    participant PSP as Psp.Api
    participant OW as PSP webhook outbox worker
    participant BP as Bank.PaymentPage
    participant BA as Bank.Api

    alt Tab closed on the PSP checkout, no method chosen
        V-xCW: Close tab
        RW->>PSP: GET transaction status (every minute after 2 min)
        PSP->>PSP: Older than 15 min, no Bank attempt: Expired<br>and webhook outbox row
        PSP-->>RW: Expired
        RW->>PA: Order Expired, no session
    else Tab closed on the card form, not submitted
        V-xBP: Close tab
        RW->>PSP: GET transaction status
        PSP->>BA: Status query by STAN
        BA->>BA: Still Open after 10 min: Expired
        BA-->>PSP: Expired
        PSP->>PSP: Transaction Expired and webhook outbox row
        PSP-->>RW: Expired
        RW->>PA: Order Expired, no session
        Note over BP,BA: A late submit is refused. Open to Processing<br>happens only before expiry, in one atomic update.
    else Tab closed after submitting the card form
        V-xBP: Close tab
        Note over PA,BA: Callback, webhook and activation run as on the happy path.<br>The redirects are not needed.
        V->>PW: Open the app later
        PW->>PA: GET active sessions
        PA-->>PW: Session active
    else Visitor stays on the expired card form and goes back
        V->>BP: Click "Nazad na NS Parking System"
        BP->>PSP: Same-tab redirect to PSP return
        PSP->>BA: Status query by STAN
        BA-->>PSP: Expired
        PSP->>PSP: Transaction Expired and webhook outbox row
        PSP->>PW: Same-tab redirect to FAILED_URL
        OW->>PA: Signed webhook, status Expired
        PA->>PA: Order Expired, no session
        PW->>PA: GET order status
        PA-->>PW: Expired
        PW-->>V: Payment expired, "Pokušaj ponovo" starts a new order
    else Visitor stays on the expired PSP checkout and goes back
        V->>CW: Click "Nazad na NS Parking System"
        CW->>PSP: Same-tab GET checkout return
        PSP->>PSP: Initiated after 15 min, no attempt:<br>Expired and webhook outbox row
        PSP->>PW: Same-tab redirect to FAILED_URL
        OW->>PA: Signed webhook, status Expired
        PA->>PA: Order Expired, no session
        PW->>PA: GET order status
        PA-->>PW: Expired
        PW-->>V: Payment expired, "Pokušaj ponovo" starts a new order
    else Init never reached the PSP and the visitor left
        RW->>PSP: GET transaction status
        PSP-->>RW: 404 unknown MERCHANT_ORDER_ID
        RW->>PA: After 20 min: order Expired
    end
    opt PSP unreachable during a check
        Note over RW,PSP: The order stays Pending and the worker asks again next minute
    end
    Note over V,PA: The visitor may start a new order at any time. If an old order<br>also succeeds, the second activation is rejected and refunded.
```
