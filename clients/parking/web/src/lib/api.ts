interface Problem {
  code?: string;
}

export class ApiError extends Error {
  readonly status: number;
  readonly code: string | undefined;

  constructor(status: number, code: string | undefined) {
    super(`Request failed with status ${String(status)}`);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
  }
}

export const readJson = async <T>(response: Response): Promise<T> => {
  if (!response.ok) {
    const problem = (await response.json().catch(() => undefined)) as Problem | undefined;
    throw new ApiError(response.status, problem?.code);
  }

  return (await response.json()) as T;
};

export const hasErrorCode = (error: unknown, code: string) =>
  error instanceof ApiError && error.code === code;
