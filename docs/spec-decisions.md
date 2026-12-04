# Decisions compared to the specification

This document lists where the design interprets the specification, adds
to it or simplifies it, with a link to where each decision is shown.
The full reasoning is in the linked diagrams and data model files.

## Interpretations
The specification leaves these to the team.

| Topic | Specification | Decision | Shown in |
|---|---|---|---|
| Init data exchange | Part of Table 1 is sent with every request, part is stored at the PSP | API key per merchant in `Authorization: Bearer`. MERCHANT_ID comes from the key. Result URLs and the webhook are stored per merchant. Optional URLs in the request must use a registered domain. | [psp.md](data-model/psp.md) `merchant`, `api_key`, `merchant_domain` |
| Status updates | Asynchronous between PSP and Parking | Signed webhook through an outbox with retries. Redirects are never trusted. The return page asks Parking's own backend. | [happy path](sequences/card-payment-happy-path.md) |
| Payment form | Limited in time and to one attempt | 10 minutes and one attempt. The form moves from open to processing in one atomic update. | [abandonment](sequences/card-payment-abandonment.md), [bank-payment-page](wireframes/bank-payment-page.svg) |
| Special case 1 | Amount changes during payment | The price is calculated again on "Plati". A difference asks the visitor to confirm. After that, the amount never changes. | [parking-web](wireframes/parking-web.svg) P8 |
| Special cases 2 and 5 | Unavailable services, late confirmation | Safe retries with the same MERCHANT_ORDER_ID and STAN, status queries in both directions, reconciliation every minute. | [delayed confirmation](sequences/card-payment-delayed-confirmation.md) |
| Special case 3 | Abandoned payment | Bank form 10 min, PSP checkout 15 min, Parking order 20 min. A layer expires a payment only after a final answer from the next layer. | [abandonment](sequences/card-payment-abandonment.md), [parking-web](wireframes/parking-web.svg) P15 |
| Special case 4 | Double payment | "Plati" is disabled after the click and sends an Idempotency-Key. The PSP deduplicates on MERCHANT_ORDER_ID. | [happy path](sequences/card-payment-happy-path.md), [parking-web](wireframes/parking-web.svg) P7 |
| Same vehicle twice | The system must prevent sessions against the zone rules | One active session per plate and zone. A second order is refused or continues the pending payment. Checked on the plate, because two accounts can register the same plate. | [happy path](sequences/card-payment-happy-path.md), [parking-web](wireframes/parking-web.svg) P30 |
| Special case 6 | Concurrent extensions | At most one pending extension per session. A second request continues the pending payment. | [session extension](sequences/session-extension.md), [parking-web](wireframes/parking-web.svg) P21 |
| Special case 7 | Extension confirmed after expiry | Decided by the time the money was taken. Paid before the end: the session continues. Paid after the end: it restarts for the full paid time, and the visitor sees the time without valid parking. | [session extension](sequences/session-extension.md), [parking-web](wireframes/parking-web.svg) P22 to P25 |
| Special case 8 | Concurrent payments on one account | One atomic conditional update of the available balance. The balance never goes below zero. | [bank.md](data-model/bank.md) |
| Refund | When a paid session is not activated | Only when activation is rejected for good. Temporary errors are retried. | [refund](sequences/card-payment-refund.md), [parking-web](wireframes/parking-web.svg) P14 |
| Decline | Not specified | A decline is final for its transaction. "Pokušaj ponovo" creates a new order. | [failure](sequences/card-payment-failure.md), [parking-web](wireframes/parking-web.svg) P12 |
| Session start | Not specified | A session starts when Parking activates it. | [happy path](sequences/card-payment-happy-path.md) |
| Security code | Must be checked | Calculated from PAN and expiry with a secret key, never stored. The PAN is kept only as a keyed hash with its first 6 and last 4 digits. | [bank.md](data-model/bank.md) |
| Zone or location | Both are mentioned | One table with a kind. Both follow the same rules. | [parking.md](data-model/parking.md) |
| Paid hours | Rules may include paid hours | A duration never runs past the end of the paid hours. The last step may end early at the end of the paid hours and is paid in full. | [parking-web](wireframes/parking-web.svg) P29 |
| Expiry notification | Default 5 minutes, may be configurable | Configurable per visitor, default 5 minutes. Moves to the new end after an extension. | [parking-web](wireframes/parking-web.svg) P26 |
| Audit (PCI DSS 10) | Track access and events tied to transactions | Each service keeps an append-only `audit_event` table, saved in the same database transaction as the change. The app may only insert and read it. Technical logs and traces go through OpenTelemetry. | [parking.md](data-model/parking.md), [psp.md](data-model/psp.md), [bank.md](data-model/bank.md) `audit_event` |

## Additions
Beyond the specification.

| Topic | Decision | Why | Shown in |
|---|---|---|---|
| Currency conversion for cards | A card payment in another currency than the account is converted at the Bank's selling rate | The specification asks for many currencies. Conversion is required for QR and makes card payments complete as well. | [bank.md](data-model/bank.md) `exchange_rate`, [system design](architecture/system-design.drawio.svg) |
| Restart cooldown | After the longest stay, the vehicle waits before a new session in the same zone | Without it, the longest stay can be avoided by starting a new session. Taken from Novi Sad. | [parking-web](wireframes/parking-web.svg) P28 |
| Day ticket offer | When hours cost more than the day ticket, the page offers it and the visitor can decline | Shows different prices by zone and time. Taken from Novi Sad and Sremski Karlovci. | [parking-web](wireframes/parking-web.svg) P27 |
| Payee on the card form | The merchant name with "preko PaymentServiceProvider" under it | The visitor sees who is paid. | [bank-payment-page](wireframes/bank-payment-page.svg) |
| Expired payment pages | "Nazad na <merchant>" goes through the PSP, which settles the status | The visitor never gets stuck on an expired page. | [psp-checkout](wireframes/psp-checkout.svg), [parking-web](wireframes/parking-web.svg) P15 |

## Simplifications
| Topic | Decision |
|---|---|
| Banks | All accounts belong to one bank, as the specification allows. One Bank service has an acquirer module and an issuer module. |
| Public holidays | Not modeled. Paid hours follow the day of the week. |
| Event pricing | Not modeled. Sremski Karlovci charges a flat daily price on temporary lots during events. |
| Vehicle types | Cars only. Bus and truck prices are left out. |
| Pay at exit garages | Left out. Every session is paid in advance. |

## Possible later
- Day ticket as a direct choice next to the offer, also for extensions.
- Event pricing with a flat daily price on event dates.
- A separate issuer bank service.
- A hash chain on audit events, so an edited or deleted row is detected.
