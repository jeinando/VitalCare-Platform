import { useId, type InputHTMLAttributes } from 'react';
import { messages } from './messages';

type PasswordFieldProps = { hint: string } & Pick<
  InputHTMLAttributes<HTMLInputElement>,
  'autoComplete' | 'minLength' | 'maxLength'
>;

export function PasswordField({ hint, ...input }: PasswordFieldProps) {
  const id = useId();
  const hintId = useId();
  return (
    <div>
      <label htmlFor={id}>{messages.password}</label>
      <p id={hintId}>{hint}</p>
      <input
        id={id}
        name="password"
        type="password"
        required
        aria-describedby={hintId}
        {...input}
      />
    </div>
  );
}
