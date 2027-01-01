import { ServiceCatalog } from '../features/catalog/ServiceCatalog';
import { RegisterPage } from '../features/registration/RegisterPage';
import { VerifyEmailPage } from '../features/registration/VerifyEmailPage';

// ponytail: each page is a full load; add a router when pages share state or have parameters in the path.
export function App() {
  switch (window.location.pathname) {
    case '/registro':
      return <RegisterPage />;
    // The API writes this path in the verification email (AccountEmails.cs).
    case '/verificar-correo':
      return <VerifyEmailPage />;
    default:
      return <ServiceCatalog />;
  }
}
