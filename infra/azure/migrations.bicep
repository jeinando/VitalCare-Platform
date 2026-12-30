// A container that creates the database roles, applies the migrations and stops (ADR-009).
// It runs inside the virtual network because PostgreSQL has no public endpoint (ADR-007).
// Deployed, awaited and deleted by run-migrations.sh.

@allowed(['staging', 'production'])
param environmentName string

param location string = resourceGroup().location
param postgresHost string
param postgresAdminLogin string

@secure()
param postgresAdminPassword string

@secure()
param postgresAppPassword string

@description('The output of infra/database/build-migrations.sh, compressed with gzip and encoded in base64.')
param migrationsGzipBase64 string

resource jobsSubnet 'Microsoft.Network/virtualNetworks/subnets@2024-05-01' existing = {
  name: 'vnet-vitalcare-${environmentName}/jobs'
}

resource migrations 'Microsoft.ContainerInstance/containerGroups@2023-05-01' = {
  name: 'ci-vitalcare-migrations'
  location: location
  properties: {
    osType: 'Linux'
    restartPolicy: 'Never'
    subnetIds: [{ id: jobsSubnet.id }]
    containers: [
      {
        name: 'migrations'
        properties: {
          // The official image, from a mirror without Docker Hub's anonymous pull limits.
          image: 'public.ecr.aws/docker/library/postgres:17-alpine'
          command: ['sh', '/migrations/migrate.sh', '/migrations/migrations.sql.gz']
          resources: { requests: { cpu: 1, memoryInGB: 1 } }
          environmentVariables: [
            { name: 'PGHOST', value: postgresHost }
            { name: 'PGDATABASE', value: 'vitalcare' }
            { name: 'PGUSER', value: postgresAdminLogin }
            { name: 'PGSSLMODE', value: 'require' }
            { name: 'PGPASSWORD', secureValue: postgresAdminPassword }
            { name: 'APP_PASSWORD', secureValue: postgresAppPassword }
          ]
          volumeMounts: [{ name: 'migrations', mountPath: '/migrations', readOnly: true }]
        }
      }
    ]
    volumes: [
      {
        name: 'migrations'
        secret: {
          'migrate.sh': loadFileAsBase64('../database/migrate.sh')
          'roles.sql': loadFileAsBase64('../database/roles.sql')
          'migrations.sql.gz': migrationsGzipBase64
        }
      }
    ]
  }
}
