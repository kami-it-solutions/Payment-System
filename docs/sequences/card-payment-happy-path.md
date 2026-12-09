# Card payment: happy path

The visitor pays for a parking session by card and the session is activated.
The browser moves by same-tab redirects. The outcome reaches Parking only
server to server, through the signed webhook. The return page reads the
status from Parking's own backend.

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

    V->>PW: Click "Plati" (zone, vehicle, duration, shown price)
    PW->>PA: POST create order<br>Idempotency-Key, shown amount and currency
    PA->>PA: Recalculate price and compare with the shown price
    PA->>PA: No active session and no pending order for this plate in the zone<br>(otherwise 409 ACTIVE_SESSION_EXISTS or the pending order's checkout URL)
    PA->>PA: Save order (Pending, expires in 20 min) with locked amount<br>and currency, generate a random MERCHANT_ORDER_ID
    PA->>PSP: POST init transaction (Bearer API key)<br>AMOUNT, CURRENCY, MERCHANT_ORDER_ID, MERCHANT_TIMESTAMP
    PSP->>PSP: Check key and amount format
    PSP->>PSP: Return the transaction with the same MERCHANT_ORDER_ID,<br>or check the timestamp window and save a new one<br>(Initiated, expires in 15 min)
    PSP-->>PA: 201 transaction id, checkout URL
    PA-->>PW: 201 order id, checkout URL
    PW->>CW: Same-tab redirect to checkout
    CW->>PSP: GET checkout details
    PSP-->>CW: Merchant name, amount, state Open,<br>subscribed payment methods (read-only)
    V->>CW: Choose "Kartica"
    CW->>PSP: POST start payment, method card
    PSP->>PSP: Save payment attempt (Started), card plug-in saves<br>the next STAN and PSP_TIMESTAMP, transaction stays Initiated
    PSP->>BA: Card plug-in: POST payment request (HMAC-SHA256)<br>MERCHANT_ID, AMOUNT, CURRENCY, STAN, PSP_TIMESTAMP,<br>merchant display name
    BA->>BA: Verify signature and its time, check that MERCHANT_ID belongs to the PSP
    BA->>BA: Save payment request (Open, expires in 10 min),<br>or return the one with the same MERCHANT_ID, STAN, PSP_TIMESTAMP
    BA-->>PSP: PAYMENT_ID, PAYMENT_URL
    PSP->>PSP: Save PAYMENT_ID, attempt Redirected,<br>transaction Processing in one database transaction
    PSP-->>CW: PAYMENT_URL
    CW->>BP: Same-tab redirect to PAYMENT_URL
    BP->>BA: GET payment request (Bearer service key)
    BA-->>BP: Payee, PSP name, amount, currency, state Open,<br>expiry time, PSP return URL (read-only)
    BP-->>V: Card form with accepted card logos and the time left
    V->>BP: Submit PAN, SECURITY_CODE, CARD_HOLDER_NAME, MM/YY
    BP->>BP: Repeat every check: Luhn, MM/YY not in the past,<br>3-digit code, name
    BP->>BA: POST card payment (Bearer service key)<br>PAN, MM, YY, SECURITY_CODE
    BA->>BA: Begin transaction, Open to Processing in one conditional update
    BA->>BA: Issuer module: find the card by PAN hash, check expiry<br>and security code, convert at the Bank's selling rate when the<br>account currency differs, lower available_balance in one<br>conditional update and save the reservation
    BA->>BA: Approved, GLOBAL_TRANSACTION_ID, ACQUIRER_TIMESTAMP, commit
    BA->>PSP: Signed result callback (one retry)<br>MERCHANT_ID, STAN, PSP_TIMESTAMP, PAYMENT_ID, status,<br>amount, GLOBAL_TRANSACTION_ID, ACQUIRER_TIMESTAMP
    PSP->>PSP: Verify signature, find the payment by MERCHANT_ID,<br>STAN and PSP_TIMESTAMP, compare amount with the transaction
    PSP->>PSP: Transaction Succeeded and webhook outbox row<br>in one database transaction
    PSP-->>BA: 200
    BA-->>BP: Approved
    BP->>PSP: Same-tab redirect to PSP return with PAYMENT_ID
    PSP->>PSP: Read the stored status (wait up to 5 s while pending)
    par Visitor returns
        PSP->>PW: Same-tab redirect to SUCCESS_URL (return page)<br>with merchantOrderId and status
        loop Every 1 s, 2 s, then 5 s, up to 5 min
            PW->>PA: GET order by MERCHANT_ORDER_ID
            PA-->>PW: Pending, or Paid with the session
        end
    and Webhook delivery
        OW->>OW: Claim outbox row (FOR UPDATE SKIP LOCKED, 1 min lease)
        OW->>PA: Signed webhook<br>MERCHANT_ORDER_ID, status, amount, GLOBAL_TRANSACTION_ID, paid_at
        PA->>PA: Verify signature, lock the order, compare amount with the order
        PA->>PA: Order Paid, activate session (idempotent)<br>start now, end after the paid duration<br>or at the end of paid hours
        PA-->>OW: 200
        OW->>OW: Mark row delivered
    end
    PW-->>V: Session active until its end time
```
