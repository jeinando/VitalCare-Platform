import { listServices, type ServiceResponse } from '@vitalcare/api-client';
import { Heading } from '@vitalcare/ui';
import { useEffect, useState } from 'react';
import { messages } from './messages';

export function ServiceCatalog() {
  const [services, setServices] = useState<ServiceResponse[]>();
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    const request = new AbortController();
    listServices(request.signal)
      .then(setServices)
      .catch(() => {
        if (!request.signal.aborted) setFailed(true);
      });
    return () => request.abort();
  }, []);

  return (
    <main>
      <title>{`${messages.title} | VitalCare`}</title>
      <Heading>{messages.title}</Heading>
      {failed ? <p role="alert">{messages.error}</p> : <ServiceList services={services} />}
      <p>
        <a href="/registro">{messages.register}</a>
      </p>
    </main>
  );
}

function ServiceList({ services }: { services: ServiceResponse[] | undefined }) {
  if (!services) return <p role="status">{messages.loading}</p>;
  if (services.length === 0) return <p>{messages.empty}</p>;
  return (
    <ul>
      {services.map((service) => (
        <li key={service.id}>
          <h2>{service.name}</h2>
          <p>{service.description}</p>
        </li>
      ))}
    </ul>
  );
}
