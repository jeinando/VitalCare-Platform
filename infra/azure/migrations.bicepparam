using 'migrations.bicep'

param environmentName = readEnvironmentVariable('ENVIRONMENT_NAME')
param postgresHost = readEnvironmentVariable('POSTGRES_HOST')
param postgresAdminLogin = readEnvironmentVariable('POSTGRES_ADMIN_LOGIN')
param postgresAdminPassword = readEnvironmentVariable('POSTGRES_ADMIN_PASSWORD')
param postgresAppPassword = readEnvironmentVariable('POSTGRES_APP_PASSWORD')
param migrationsGzipBase64 = readEnvironmentVariable('MIGRATIONS_GZIP_BASE64')
