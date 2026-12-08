# Card payment: failure and error outcomes

What happens when the price changed, a service cannot be reached before the
card form, the card is declined, or the Bank or the PSP reports an error. No
session is activated in any of these cases. A declined card is final for its
transaction, so trying again creates a new order. Steps not shown match the
happy path.

```mermaid
sequenceDiagram
    autonumber
    actor V as Visitor
    participant PW as Parking Web
    participant PA as Parking.Api
    participant CW as PSP Checkout Web
    participant PSP as Psp.Api
    participant OW as PSP webhook outbox worker
    participant BP as Bank.PaymentPage
    participant BA as Bank.Api

    Note over V,BA: Before the card form
    alt Price changed since the page was shown
        PW->>PA: POST create order, shown amount
        PA->>PA: Recalculated price differs
        PA-->>PW: 409 PRICE_CHANGED, new amount
        PW-->>V: Show the new price
        V->>PW: Confirm the new price
        PW->>PA: POST create order, new Idempotency-Key
    else PSP unreachable at init
        PA->>PSP: POST init transaction
        PSP--xPA: Timeout or 5xx
        PA-->>PW: 503 PSP_UNAVAILABLE, order stays Pending
        PW-->>V: Error with "Pokušaj ponovo"
        V->>PW: Click "Pokušaj ponovo"
        PW->>PA: POST create order, same Idempotency-Key
        PA->>PSP: POST init transaction, same MERCHANT_ORDER_ID
        Note over PA,PSP: Safe even if the first call reached the PSP
    else Bank unreachable at payment request
        CW->>PSP: POST start payment, method card
        PSP->>BA: POST payment request
        BA--xPSP: Timeout or 5xx
        PSP->>BA: Retry with the same STAN
        BA--xPSP: Timeout or 5xx
        PSP-->>CW: 503 PROVIDER_UNAVAILABLE, transaction stays Initiated
        CW-->>V: Error with "Pokušaj ponovo"
        Note over PSP,BA: No PAYMENT_URL was handed out, so nothing can be paid.<br>"Pokušaj ponovo" sends the same STAN and PSP_TIMESTAMP again.<br>If the visitor leaves, the abandonment rules apply.
    end

    Note over V,BA: After the card form is submitted
    V->>BP: Submit card details
    BP->>BA: POST card payment
    BA->>BA: Begin transaction, Open to Processing in one conditional update
    Note over BP,BA: A second submit of the same form waits for the first<br>and gets its stored result
    alt Card declined (wrong card data, expired card, not enough funds)
        BA->>BA: Declined with INVALID_CARD_DATA, CARD_BLOCKED<br>or INSUFFICIENT_FUNDS, nothing reserved, commit
        BA->>PSP: Signed result callback, status Declined
        PSP->>PSP: Transaction Failed and webhook outbox row
        PSP-->>BA: 200
        BP->>PSP: Same-tab redirect to PSP return
        PSP->>PW: Same-tab redirect to FAILED_URL
        OW->>PA: Signed webhook, status Failed
        PA->>PA: Order Failed, no session
        PA-->>OW: 200
        PW->>PA: GET order status
        PA-->>PW: Failed
        PW-->>V: Payment failed, "Pokušaj ponovo" starts a new order
    else Bank technical error (for example RATE_UNAVAILABLE)
        BA->>BA: Error, nothing reserved, commit
        BA->>PSP: Signed result callback, status Error
        PSP->>PSP: Transaction Error and webhook outbox row
        PSP-->>BA: 200
        BP->>PSP: Same-tab redirect to PSP return
        PSP->>PW: Same-tab redirect to ERROR_URL
        OW->>PA: Signed webhook, status Error
        PA->>PA: Order Error, no session
        PA-->>OW: 200
        PW-->>V: Error message, "Pokušaj ponovo" starts a new order
    else Amount in the callback differs from the transaction
        BA->>PSP: Signed result callback, status Approved, other amount
        PSP->>PSP: Transaction Error (AMOUNT_MISMATCH), money reserved,<br>webhook outbox row
        PSP-->>BA: 200
        BP->>PSP: Same-tab redirect to PSP return
        PSP->>PW: Same-tab redirect to ERROR_URL
        OW->>PA: Signed webhook, status Error, AMOUNT_MISMATCH
        PA->>PA: Order RefundPending, no session
        PA-->>OW: 200
        PW-->>V: Error message, the money will be returned
        Note over PA,BA: The money is returned as shown in the refund diagram
    end
```
