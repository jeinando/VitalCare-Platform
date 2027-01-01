// @vitest-environment jsdom
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, expect, test, vi } from 'vitest';
import { App } from '../../app/App';
import { errorMessage, messages } from './messages';

const PASSWORD = 'una frase larga';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
  window.history.replaceState(null, '', '/');
});

test('registers and asks to check the email', async () => {
  const fetch = respondWith(new Response(null, { status: 202 }));
  open('/registro');

  fireEvent.change(screen.getByLabelText(messages.email), { target: { value: 'ana@example.com' } });
  submitPassword(messages.register.submit);

  expect(await screen.findByRole('heading', { name: messages.register.doneTitle })).toBeTruthy();
  expect(document.activeElement).toBe(screen.getByRole('main'));
  expect(sentTo(fetch)).toEqual([
    '/api/identity/accounts',
    { email: 'ana@example.com', password: PASSWORD },
  ]);
});

test('explains why the password was rejected and lets the user try again', async () => {
  respondWith(Response.json({ code: 'password.too_common' }, { status: 400 }));
  open('/registro');

  submitPassword(messages.register.submit);

  expect((await screen.findByRole('alert')).textContent).toBe(errorMessage('password.too_common'));
  expect(screen.getByRole('button', { name: messages.register.submit })).toBeTruthy();
});

test('explains that there were too many attempts', async () => {
  respondWith(new Response(null, { status: 429 }));
  open('/registro');

  submitPassword(messages.register.submit);

  expect((await screen.findByRole('alert')).textContent).toBe(errorMessage('request.too_many'));
});

test('verifies the email with the account and the token of the link', async () => {
  const fetch = respondWith(new Response(null, { status: 204 }));
  open('/verificar-correo#account=42&token=a%2Bb%2Fc%3D');

  submitPassword(messages.verify.submit);

  expect(await screen.findByRole('heading', { name: messages.verify.doneTitle })).toBeTruthy();
  expect(sentTo(fetch)).toEqual([
    '/api/identity/accounts/verification',
    { accountId: '42', token: 'a+b/c=', password: PASSWORD },
  ]);
});

test('does not show the form when the link is incomplete', () => {
  open('/verificar-correo');

  expect(screen.getByRole('alert').textContent).toBe(messages.verify.invalidLink);
  expect(screen.queryByRole('button')).toBeNull();
});

function open(url: string) {
  window.history.replaceState(null, '', url);
  render(<App />);
}

function submitPassword(button: string) {
  fireEvent.change(screen.getByLabelText(messages.password), { target: { value: PASSWORD } });
  const form = screen.getByRole('button', { name: button }).closest('form');
  if (form) fireEvent.submit(form);
}

function respondWith(response: Response) {
  const fetch = vi.fn<typeof globalThis.fetch>().mockResolvedValue(response);
  vi.stubGlobal('fetch', fetch);
  return fetch;
}

function sentTo(fetch: ReturnType<typeof respondWith>) {
  const [url, request] = fetch.mock.calls[0] ?? [];
  return [url, JSON.parse(String(request?.body))];
}
