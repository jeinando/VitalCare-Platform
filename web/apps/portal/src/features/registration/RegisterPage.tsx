import { registerAccount } from '@vitalcare/api-client';
import { Heading } from '@vitalcare/ui';
import { useId } from 'react';
import { AccountForm } from './AccountForm';
import { Confirmation } from './Confirmation';
import { messages, PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH } from './messages';
import { PasswordField } from './PasswordField';
import { useSubmit } from './useSubmit';

const texts = messages.register;

export function RegisterPage() {
  const emailId = useId();
  const { status, error, submit } = useSubmit((form) =>
    registerAccount({ email: String(form.get('email')), password: String(form.get('password')) }),
  );

  if (status === 'done') return <Confirmation title={texts.doneTitle} text={texts.done} />;
  return (
    <main>
      <title>{`${texts.title} | VitalCare`}</title>
      <Heading>{texts.title}</Heading>
      <AccountForm
        submitLabel={texts.submit}
        sending={status === 'sending'}
        error={error}
        onSubmit={submit}
      >
        <div>
          <label htmlFor={emailId}>{messages.email}</label>
          <input id={emailId} name="email" type="email" autoComplete="email" required />
        </div>
        <PasswordField
          hint={texts.passwordHint}
          autoComplete="new-password"
          minLength={PASSWORD_MIN_LENGTH}
          maxLength={PASSWORD_MAX_LENGTH}
        />
      </AccountForm>
    </main>
  );
}
