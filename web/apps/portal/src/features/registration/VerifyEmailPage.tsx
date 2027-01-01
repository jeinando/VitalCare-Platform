import { verifyEmail } from '@vitalcare/api-client';
import { Heading } from '@vitalcare/ui';
import { AccountForm } from './AccountForm';
import { Confirmation } from './Confirmation';
import { messages } from './messages';
import { PasswordField } from './PasswordField';
import { useSubmit } from './useSubmit';

const texts = messages.verify;

/** Opened from the verification email, with the account and the token in the URL fragment (ADR-011). */
export function VerifyEmailPage() {
  const link = new URLSearchParams(window.location.hash.slice(1));
  const accountId = link.get('account');
  const token = link.get('token');
  const { status, error, submit } = useSubmit((form) =>
    verifyEmail({
      accountId: accountId ?? '',
      token: token ?? '',
      password: String(form.get('password')),
    }),
  );

  if (status === 'done') return <Confirmation title={texts.doneTitle} text={texts.done} />;
  return (
    <main>
      <title>{`${texts.title} | VitalCare`}</title>
      <Heading>{texts.title}</Heading>
      {accountId && token ? (
        <AccountForm
          submitLabel={texts.submit}
          sending={status === 'sending'}
          error={error}
          onSubmit={submit}
        >
          <PasswordField hint={texts.passwordHint} autoComplete="current-password" />
        </AccountForm>
      ) : (
        <p role="alert">{texts.invalidLink}</p>
      )}
      <p>
        <a href="/registro">{texts.registerAgain}</a>
      </p>
    </main>
  );
}
