-- Passwords for throwaway databases only (local Docker Compose and integration tests).
-- Real environments get theirs from infra/database/migrate.sh.
ALTER ROLE vitalcare_migrator PASSWORD 'vitalcare_migrator_local_only';
ALTER ROLE vitalcare_app PASSWORD 'vitalcare_app_local_only';
