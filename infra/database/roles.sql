-- Database roles (ADR-009), for every environment: local, CI, tests, staging and production.
-- Safe to run again. It sets no passwords: each environment sets its own afterwards.
-- Runs as an administrator that may not be a superuser, as in Azure.

DO $$
BEGIN
    -- Owns every schema and table. Nobody logs in as it.
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'vitalcare_owner') THEN
        CREATE ROLE vitalcare_owner NOLOGIN;
    END IF;

    -- Logs in to run migrations and acts as the owner, so new objects belong to vitalcare_owner.
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'vitalcare_migrator') THEN
        CREATE ROLE vitalcare_migrator LOGIN IN ROLE vitalcare_owner;
    END IF;

    -- The API. Reads and writes data, owns nothing and does not bypass row-level security.
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'vitalcare_app') THEN
        CREATE ROLE vitalcare_app LOGIN NOBYPASSRLS;
    END IF;

    EXECUTE format('GRANT CREATE ON DATABASE %I TO vitalcare_owner', current_database());
END
$$;

ALTER ROLE vitalcare_migrator SET role = 'vitalcare_owner';

-- An administrator that is not a superuser must be a member of the owner to set its default privileges.
GRANT vitalcare_owner TO CURRENT_USER;

ALTER DEFAULT PRIVILEGES FOR ROLE vitalcare_owner GRANT USAGE ON SCHEMAS TO vitalcare_app;
ALTER DEFAULT PRIVILEGES FOR ROLE vitalcare_owner GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO vitalcare_app;
ALTER DEFAULT PRIVILEGES FOR ROLE vitalcare_owner GRANT USAGE, SELECT ON SEQUENCES TO vitalcare_app;
