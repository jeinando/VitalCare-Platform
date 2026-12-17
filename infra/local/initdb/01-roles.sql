-- Database roles (ADR-009). Used by the local Docker Compose database, the CI pipeline and the
-- integration tests. The passwords are for throwaway databases only; real environments get
-- their credentials from Key Vault (TEC-03).

-- Owns every schema and table. Nobody logs in as it.
CREATE ROLE vitalcare_owner NOLOGIN;

-- Logs in to run migrations and acts as the owner, so new objects belong to vitalcare_owner.
CREATE ROLE vitalcare_migrator LOGIN PASSWORD 'vitalcare_migrator_local_only' IN ROLE vitalcare_owner;
ALTER ROLE vitalcare_migrator SET role = 'vitalcare_owner';

-- The API. Reads and writes data, owns nothing and does not bypass row-level security.
CREATE ROLE vitalcare_app LOGIN PASSWORD 'vitalcare_app_local_only' NOBYPASSRLS;

DO $$
BEGIN
    EXECUTE format('GRANT CREATE ON DATABASE %I TO vitalcare_owner', current_database());
END
$$;

ALTER DEFAULT PRIVILEGES FOR ROLE vitalcare_owner GRANT USAGE ON SCHEMAS TO vitalcare_app;
ALTER DEFAULT PRIVILEGES FOR ROLE vitalcare_owner GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO vitalcare_app;
ALTER DEFAULT PRIVILEGES FOR ROLE vitalcare_owner GRANT USAGE, SELECT ON SEQUENCES TO vitalcare_app;
