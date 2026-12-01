export interface DurationOption {
  minutes: number;
  price: `${number}`;
}

export interface Zone {
  id: string;
  name: string;
  stepMinutes: number;
  durations: readonly DurationOption[];
}

export interface Vehicle {
  id: string;
  plate: string;
}

export const currency = 'RSD';

export const sampleZones = [
  {
    id: 'ekstra',
    name: 'Ekstra zona',
    stepMinutes: 60,
    durations: [{ minutes: 60, price: '100.00' }],
  },
  {
    id: 'crvena',
    name: 'Crvena zona',
    stepMinutes: 60,
    durations: [
      { minutes: 60, price: '60.00' },
      { minutes: 120, price: '120.00' },
    ],
  },
  {
    id: 'plava',
    name: 'Plava zona',
    stepMinutes: 60,
    durations: [
      { minutes: 60, price: '50.00' },
      { minutes: 120, price: '100.00' },
      { minutes: 180, price: '150.00' },
      { minutes: 240, price: '200.00' },
    ],
  },
] as const satisfies readonly Zone[];

type SampleZoneId = (typeof sampleZones)[number]['id'];

export const defaultZoneId: SampleZoneId = 'crvena';

export const sampleVehicles: Vehicle[] = [
  { id: 'ns123ab', plate: 'NS 123-AB' },
  { id: 'ns456cd', plate: 'NS 456-CD' },
];
