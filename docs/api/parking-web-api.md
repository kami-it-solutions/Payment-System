# Parking API for Parking web

The Parking.Api endpoints the Parking web calls. The web runs on the same
origin, and Vite or Caddy forward `/api` to Parking.Api, so there is no
CORS.

Until Parking login exists, every request acts for one seeded demo
visitor.

## List zones
`GET /api/zones`

Active zones ordered by name: `id`, `name`, `kind` (Zone or Location) and
`currency`.

## Durations and prices
`GET /api/zones/{zoneId}/durations`

Calculated for the current time in Europe/Belgrade, so the frontend never
calculates money. Sent with `Cache-Control: no-store`.

| JSON field | Format |
|---|---|
| `zoneId` | UUID |
| `currency` | ISO 4217 code |
| `stepMinutes` | the zone's duration step |
| `durations` | list, empty outside paid hours |
| `durations[].minutes` | paid duration |
| `durations[].price` | decimal string with exactly the currency's decimal places, "60.00" |
| `durations[].endsAt` | ISO 8601, the end if the session started now |
| `durations[].endsAtPaidHoursEnd` | true when the last step ends early at the end of paid hours. It is still paid in full. |
| `durations[].offerDayTicket` | true when the zone's day ticket is cheaper than this duration |
| `dayTicket` | `price` and `endsAt` (the end of paid hours), or null |
| `freeUntil` | outside paid hours, when they start again, or null |

Durations start at the zone's minimum and grow by its step up to its
maximum. Only the last step may run past the end of paid hours, and it
ends there. Unknown or inactive zone: 404 `ZONE_NOT_FOUND`.

## List vehicles
`GET /api/vehicles`

The visitor's vehicles: `id` and `plate`.

## Create an order
`POST /api/orders` with an `Idempotency-Key` header (1 to 64 letters,
digits, hyphens or underscores). The page creates a new key when it opens
and whenever the zone, vehicle, duration or pricing changes.

| JSON field | Format |
|---|---|
| `zoneId` | UUID |
| `vehicleId` | UUID |
| `pricing` | Hourly or DayTicket |
| `durationMinutes` | required for Hourly, one of the offered durations |
| `amount` | the price the page showed, as a decimal string |
| `currency` | the currency the page showed |

Parking calculates the price again and compares it with the shown price.
A day ticket lasts until the end of paid hours. The order is saved as
Pending with a random UUID as MERCHANT_ORDER_ID and expires after 20
minutes. Then Parking calls the PSP init with its API key and returns the
checkout URL.

- The same key with the same body returns the same order. The same key
  with another body is a conflict.
- A plate with an active session in the zone gets ACTIVE_SESSION_EXISTS.
  A session past its end is marked Expired first.
- A pending new session order for the same plate and zone returns that
  order's checkout URL. One past its expiry is marked Expired and a new
  order is created.
- If the PSP cannot be reached, the order stays Pending without a checkout
  URL. Sending the request again asks the PSP again with the same
  MERCHANT_ORDER_ID, which the PSP deduplicates.

| Status | Body |
|---|---|
| 201 | `orderId`, `checkoutUrl` |
| 200 | the same body, for an existing order |
| 400 | `VALIDATION_FAILED` with a code per field: `REQUIRED`, `INVALID_FORMAT`, `UNSUPPORTED_CURRENCY` |
| 404 | `ZONE_NOT_FOUND`, `VEHICLE_NOT_FOUND` |
| 409 | `PRICE_CHANGED` with the current `amount` and `currency`, `ACTIVE_SESSION_EXISTS` or `IDEMPOTENCY_CONFLICT` |
| 422 | `OUTSIDE_PAID_HOURS`, `DURATION_NOT_ALLOWED` |
| 502 | `PAYMENT_PROVIDER_ERROR`, the PSP refused the init and the order ends in Error |
| 503 | `PAYMENT_PROVIDER_UNAVAILABLE`, the order stays Pending |

## Order status
`GET /api/orders/by-merchant-order-id/{merchantOrderId}`

The return page reads the outcome here, because the PSP return URL
carries only `merchantOrderId` and the status in it comes from the
browser. Parking answers from its own database and never asks the PSP.
Sent with `Cache-Control: no-store`.

| JSON field | Format |
|---|---|
| `orderId` | UUID |
| `status` | Pending, Paid, Failed, Error, Expired or RefundPending |
| `zoneName` | the zone's name |
| `plate` | the vehicle's plate |
| `amount` | decimal string, "60.00" |
| `currency` | ISO 4217 code |
| `session` | `startsAt` and `endsAt` for a Paid order, otherwise null |

An unknown order or one of another visitor: 404 `ORDER_NOT_FOUND`.

The page asks every 1 s for the first 10 s, every 2 s up to 30 s, then
every 5 s up to 5 minutes, and stops at a final status. Polling pauses
while the tab is hidden. After 5 minutes the page says the outcome will
appear in active sessions and history, and asks once more whenever the
page becomes visible again or the connection comes back.

Errors are `application/problem+json` (RFC 9457) with a `code` field.
