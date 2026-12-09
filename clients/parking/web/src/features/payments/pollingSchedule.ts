export const pollingLimitMs = 5 * 60_000;

const pollingSteps = [
  { untilMs: 10_000, everyMs: 1_000 },
  { untilMs: 30_000, everyMs: 2_000 },
  { untilMs: pollingLimitMs, everyMs: 5_000 },
];

export const getPollDelayAfter = (elapsedMs: number): number | false =>
  pollingSteps.find((step) => elapsedMs < step.untilMs)?.everyMs ?? false;
