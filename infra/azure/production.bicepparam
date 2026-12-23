using 'main.bicep'

param environmentName = 'production'
param postgresAdminPassword = readEnvironmentVariable('POSTGRES_ADMIN_PASSWORD')
