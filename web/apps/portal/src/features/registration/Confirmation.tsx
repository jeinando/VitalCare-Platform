import { Heading } from '@vitalcare/ui';
import { useEffect, useRef } from 'react';

/** Replaces a form after it is sent. It takes the focus, so a screen reader announces it. */
export function Confirmation({ title, text }: { title: string; text: string }) {
  const container = useRef<HTMLElement>(null);
  useEffect(() => container.current?.focus(), []);

  return (
    <main ref={container} tabIndex={-1}>
      <title>{`${title} | VitalCare`}</title>
      <Heading>{title}</Heading>
      <p>{text}</p>
    </main>
  );
}
