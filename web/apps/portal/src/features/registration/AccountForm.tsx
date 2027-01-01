import type { ReactNode, SubmitEvent } from 'react';
import { messages } from './messages';

type AccountFormProps = {
  children: ReactNode;
  submitLabel: string;
  sending: boolean;
  error: string | undefined;
  onSubmit: (form: FormData) => Promise<void>;
};

export function AccountForm({ children, submitLabel, sending, error, onSubmit }: AccountFormProps) {
  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    void onSubmit(new FormData(event.currentTarget));
  }

  return (
    <form onSubmit={handleSubmit}>
      {children}
      {error && <p role="alert">{error}</p>}
      {/* Not disabled while sending: that would take the keyboard focus away from it. */}
      <button type="submit" aria-disabled={sending}>
        {sending ? messages.sending : submitLabel}
      </button>
    </form>
  );
}
