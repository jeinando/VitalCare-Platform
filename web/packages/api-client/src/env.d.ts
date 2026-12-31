interface ImportMetaEnv {
  /** Origin of the API. Set by infra/azure/deploy-portal.sh; not set in development. */
  readonly VITE_API_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
