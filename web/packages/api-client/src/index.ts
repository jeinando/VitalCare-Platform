import type { ServiceResponse } from './generated/types';

export type { ServiceResponse } from './generated/types';

/** Same origin: in development, Vite sends it to the local API. */
const API_BASE = '/api';

export async function listServices(signal?: AbortSignal): Promise<ServiceResponse[]> {
  const response = await fetch(`${API_BASE}/catalog/services`, { signal: signal ?? null });
  if (!response.ok) throw new Error(`GET /catalog/services failed with status ${response.status}`);
  return (await response.json()) as ServiceResponse[];
}
