using 'main.bicep'

param environmentName = 'staging'
param postgresAdminPassword = readEnvironmentVariable('POSTGRES_ADMIN_PASSWORD')
