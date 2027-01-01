import type {
  RegisterAccountRequest,
  ServiceResponse,
  VerifyEmailRequest,
} from './generated/types';

export type {
  RegisterAccountRequest,
  ServiceResponse,
  VerifyEmailRequest,
} from './generated/types';

/** In development there is no API origin: Vite sends /api to the local API. */
const API_BASE = import.meta.env.VITE_API_URL ?? '/api';

const TOO_MANY_REQUESTS = 429;

/** The API rejected the request. The code is stable; the text shown to the user is chosen from it. */
export class ApiError extends Error {
  constructor(readonly code: string) {
    super(`The API answered with the error ${code}`);
  }
}

export async function listServices(signal?: AbortSignal): Promise<ServiceResponse[]> {
  const response = await fetch(`${API_BASE}/catalog/services`, { signal: signal ?? null });
  if (!response.ok) throw await errorOf(response);
  return (await response.json()) as ServiceResponse[];
}

/** Succeeds whether or not the email already has an account. */
export function registerAccount(request: RegisterAccountRequest): Promise<void> {
  return post('/identity/accounts', request);
}

export function verifyEmail(request: VerifyEmailRequest): Promise<void> {
  return post('/identity/accounts/verification', request);
}

async function post(path: string, body: unknown): Promise<void> {
  const response = await fetch(`${API_BASE}${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });
  if (!response.ok) throw await errorOf(response);
}

async function errorOf(response: Response): Promise<ApiError> {
  if (response.status === TOO_MANY_REQUESTS) return new ApiError('request.too_many');
  const problem = (await response.json().catch(() => null)) as { code?: string } | null;
  return new ApiError(problem?.code ?? `http.${response.status}`);
}
