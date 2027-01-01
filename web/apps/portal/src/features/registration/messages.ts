export const PASSWORD_MIN_LENGTH = 12;
export const PASSWORD_MAX_LENGTH = 128;

export const messages = {
  email: 'Correo electrónico',
  password: 'Contraseña',
  sending: 'Enviando…',
  register: {
    title: 'Crear una cuenta',
    passwordHint: `Usa al menos ${PASSWORD_MIN_LENGTH} caracteres. Una frase que recuerdes funciona bien.`,
    submit: 'Crear cuenta',
    doneTitle: 'Revisa tu correo',
    done: 'Te enviamos un mensaje con el siguiente paso. Si no lo ves en unos minutos, busca en la carpeta de spam.',
  },
  verify: {
    title: 'Verificar tu correo',
    passwordHint: 'Escribe la contraseña que elegiste al crear la cuenta.',
    submit: 'Verificar correo',
    doneTitle: 'Tu correo está verificado',
    done: 'Tu cuenta ya está activa.',
    invalidLink: 'Este enlace está incompleto. Ábrelo de nuevo desde el correo que te enviamos.',
    registerAgain: 'Crear la cuenta de nuevo',
  },
};

const errors: Record<string, string> = {
  'email.invalid': 'El correo no es válido. Revisa que esté bien escrito.',
  'password.too_short': `La contraseña debe tener al menos ${PASSWORD_MIN_LENGTH} caracteres.`,
  'password.too_long': `La contraseña puede tener como máximo ${PASSWORD_MAX_LENGTH} caracteres.`,
  'password.too_common': 'Esa contraseña es muy común y fácil de adivinar. Elige otra.',
  'email.not_verified':
    'No pudimos verificar tu correo. Revisa la contraseña. Si el enlace tiene más de 24 horas, crea la cuenta de nuevo para recibir otro.',
  'request.too_many': 'Hiciste demasiados intentos. Espera 10 minutos y vuelve a probar.',
};

export function errorMessage(code: string | undefined): string {
  return (
    errors[code ?? ''] ?? 'No pudimos completar la solicitud. Inténtalo de nuevo en unos minutos.'
  );
}
