// @vitest-environment jsdom
import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, expect, test, vi } from 'vitest';
import { messages } from './messages';
import { ServiceCatalog } from './ServiceCatalog';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

test('shows each service with its description', async () => {
  respondWith(Response.json([{ id: '1', name: 'Compañía', description: 'Apoyo emocional.' }]));

  render(<ServiceCatalog />);

  expect(await screen.findByRole('heading', { name: 'Compañía' })).toBeTruthy();
  expect(screen.getByText('Apoyo emocional.')).toBeTruthy();
});

test('says so when there are no services', async () => {
  respondWith(Response.json([]));

  render(<ServiceCatalog />);

  expect(await screen.findByText(messages.empty)).toBeTruthy();
});

test('shows an error when the API fails', async () => {
  respondWith(new Response(null, { status: 500 }));

  render(<ServiceCatalog />);

  expect((await screen.findByRole('alert')).textContent).toBe(messages.error);
});

function respondWith(response: Response) {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(response));
}
