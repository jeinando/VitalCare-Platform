import { ApiError } from '@vitalcare/api-client';
import { useState } from 'react';
import { errorMessage } from './messages';

type Status = 'idle' | 'sending' | 'done';

/** Runs a form's request once at a time, and turns its failure into the text to show. */
export function useSubmit(send: (form: FormData) => Promise<void>) {
  const [status, setStatus] = useState<Status>('idle');
  const [error, setError] = useState<string>();

  async function submit(form: FormData) {
    if (status === 'sending') return;
    setStatus('sending');
    setError(undefined);
    try {
      await send(form);
      setStatus('done');
    } catch (failure) {
      setError(errorMessage(failure instanceof ApiError ? failure.code : undefined));
      setStatus('idle');
    }
  }

  return { status, error, submit };
}
