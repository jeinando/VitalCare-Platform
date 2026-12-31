import type { ServiceResponse } from './generated/types';

export type { ServiceResponse } from './generated/types';

/** In development there is no API origin: Vite sends /api to the local API. */
const API_BASE = import.meta.env.VITE_API_URL ?? '/api';

export async function listServices(signal?: AbortSignal): Promise<ServiceResponse[]> {
  const response = await fetch(`${API_BASE}/catalog/services`, { signal: signal ?? null });
  if (!response.ok) throw new Error(`GET /catalog/services failed with status ${response.status}`);
  return (await response.json()) as ServiceResponse[];
}
