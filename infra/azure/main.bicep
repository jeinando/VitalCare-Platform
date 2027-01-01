// One VitalCare environment (staging or production) in its own resource group (ADR-007).
// Deployed by .github/workflows/infra.yml; see infra/README.md for the one-time setup.

@allowed(['staging', 'production'])
param environmentName string

param location string = resourceGroup().location

@secure()
@description('PostgreSQL administrator password. Comes from a GitHub environment secret and is copied to Key Vault.')
param postgresAdminPassword string

@secure()
@description('Password of vitalcare_app, the role the API connects with (ADR-009). Same origin as the administrator password.')
param postgresAppPassword string

var suffix = uniqueString(resourceGroup().id)
var postgresAdminLogin = 'vitalcare_admin'

// Built-in role definition ids.
var keyVaultSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6' // gitleaks:allow (public built-in role id)
var emailServiceOwnerRoleId = '09976791-48a7-449e-bb21-39d1a415f350'
var storageBlobDataContributorRoleId = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'

// Network: the database has no public endpoint; the API reaches it through VNet integration.
resource vnet 'Microsoft.Network/virtualNetworks@2024-05-01' = {
  name: 'vnet-vitalcare-${environmentName}'
  location: location
  properties: {
    addressSpace: { addressPrefixes: ['10.0.0.0/16'] }
    subnets: [
      {
        name: 'app'
        properties: {
          addressPrefix: '10.0.1.0/24'
          delegations: [{ name: 'web', properties: { serviceName: 'Microsoft.Web/serverFarms' } }]
        }
      }
      {
        name: 'database'
        properties: {
          addressPrefix: '10.0.2.0/24'
          delegations: [{ name: 'postgres', properties: { serviceName: 'Microsoft.DBforPostgreSQL/flexibleServers' } }]
        }
      }
      {
        // Containers that need the database during a deployment (migrations.bicep).
        name: 'jobs'
        properties: {
          addressPrefix: '10.0.3.0/24'
          delegations: [{ name: 'containers', properties: { serviceName: 'Microsoft.ContainerInstance/containerGroups' } }]
        }
      }
    ]
  }
}

resource postgresDnsZone 'Microsoft.Network/privateDnsZones@2024-06-01' = {
  name: 'vitalcare-${environmentName}.private.postgres.database.azure.com'
  location: 'global'
}

resource postgresDnsLink 'Microsoft.Network/privateDnsZones/virtualNetworkLinks@2024-06-01' = {
  parent: postgresDnsZone
  name: vnet.name
  location: 'global'
  properties: {
    registrationEnabled: false
    virtualNetwork: { id: vnet.id }
  }
}

// Smallest tier, scale only with real usage (ADR-007). TLS is required by default.
resource postgres 'Microsoft.DBforPostgreSQL/flexibleServers@2024-08-01' = {
  name: 'psql-vitalcare-${environmentName}-${suffix}'
  location: location
  sku: { name: 'Standard_B1ms', tier: 'Burstable' }
  properties: {
    version: '17'
    administratorLogin: postgresAdminLogin
    administratorLoginPassword: postgresAdminPassword
    storage: { storageSizeGB: 32, autoGrow: 'Enabled' }
    backup: { backupRetentionDays: 7, geoRedundantBackup: 'Disabled' }
    highAvailability: { mode: 'Disabled' }
    network: {
      publicNetworkAccess: 'Disabled'
      delegatedSubnetResourceId: vnet.properties.subnets[1].id
      privateDnsZoneArmResourceId: postgresDnsZone.id
    }
  }
  dependsOn: [postgresDnsLink]
}

resource database 'Microsoft.DBforPostgreSQL/flexibleServers/databases@2024-08-01' = {
  parent: postgres
  name: 'vitalcare'
}

// ponytail: Key Vault and Storage keep public endpoints guarded by Entra ID RBAC only;
// add private endpoints if a review asks for network isolation of these too.
resource keyVault 'Microsoft.KeyVault/vaults@2024-11-01' = {
  name: 'kv-vc-${environmentName == 'production' ? 'prod' : 'stg'}-${take(suffix, 8)}'
  location: location
  properties: {
    tenantId: subscription().tenantId
    sku: { family: 'A', name: 'standard' }
    enableRbacAuthorization: true
    enableSoftDelete: true
    enablePurgeProtection: true
  }
}

resource postgresAdminPasswordSecret 'Microsoft.KeyVault/vaults/secrets@2024-11-01' = {
  parent: keyVault
  name: 'postgres-admin-password'
  properties: { value: postgresAdminPassword }
}

resource postgresAppPasswordSecret 'Microsoft.KeyVault/vaults/secrets@2024-11-01' = {
  parent: keyVault
  name: 'postgres-app-password'
  properties: { value: postgresAppPassword }
}

// Receipts and quote PDFs: private, no shared keys, access only through managed identity.
resource storage 'Microsoft.Storage/storageAccounts@2024-01-01' = {
  name: take('stvc${environmentName == 'production' ? 'prod' : 'stg'}${suffix}', 24)
  location: location
  sku: { name: 'Standard_LRS' }
  kind: 'StorageV2'
  properties: {
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false
  }
}

// Account emails (ADR-011), sent from the domain that Azure provides. Access keys are not used.
resource emailService 'Microsoft.Communication/emailServices@2023-04-01' = {
  name: 'acs-email-vitalcare-${environmentName}-${suffix}'
  location: 'global'
  properties: { dataLocation: 'United States' }
}

resource emailDomain 'Microsoft.Communication/emailServices/domains@2023-04-01' = {
  parent: emailService
  name: 'AzureManagedDomain'
  location: 'global'
  properties: { domainManagement: 'AzureManaged', userEngagementTracking: 'Disabled' }
}

resource communication 'Microsoft.Communication/communicationServices@2023-04-01' = {
  name: 'acs-vitalcare-${environmentName}-${suffix}'
  location: 'global'
  properties: { dataLocation: 'United States', linkedDomains: [emailDomain.id] }
}

// Client portal (ADR-006). Its files are deployed by deploy-portal.sh.
resource portal 'Microsoft.Web/staticSites@2024-04-01' = {
  name: 'stapp-vitalcare-portal-${environmentName}'
  location: location
  sku: { name: 'Free', tier: 'Free' }
  properties: {
    allowConfigFileUpdates: true
    stagingEnvironmentPolicy: 'Disabled'
  }
}

resource appServicePlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: 'asp-vitalcare-${environmentName}'
  location: location
  kind: 'linux'
  sku: { name: 'B1' }
  properties: { reserved: true }
}

resource api 'Microsoft.Web/sites@2024-04-01' = {
  name: 'app-vitalcare-${environmentName}-${suffix}'
  location: location
  kind: 'app,linux'
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    virtualNetworkSubnetId: vnet.properties.subnets[0].id
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      // Empty on purpose: the image finds the API by itself, and still starts before the first API deployment.
      // A command that names the file crashes the container then, and the deployment is reported as failed.
      appCommandLine: ''
      alwaysOn: true
      vnetRouteAllEnabled: true
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      // Browsers let only the portal read the API's responses (ADR-006).
      cors: { allowedOrigins: ['https://${portal.properties.defaultHostname}'] }
      appSettings: [
        { name: 'ASPNETCORE_ENVIRONMENT', value: environmentName == 'production' ? 'Production' : 'Staging' }
        // App Service ends TLS and forwards the request: the real client IP is needed by the audit log (ADR-010).
        { name: 'ASPNETCORE_FORWARDEDHEADERS_ENABLED', value: 'true' }
        {
          name: 'ConnectionStrings__VitalCare'
          value: 'Host=${postgres.properties.fullyQualifiedDomainName};Database=${database.name};Username=vitalcare_app;SSL Mode=VerifyFull'
        }
        { name: 'Email__Endpoint', value: 'https://${communication.properties.hostName}' }
        { name: 'Email__Sender', value: 'DoNotReply@${emailDomain.properties.mailFromSenderDomain}' }
        { name: 'Email__PortalUrl', value: 'https://${portal.properties.defaultHostname}' }
        // Npgsql reads the password from this variable, so the connection string holds no secret.
        { name: 'PGPASSWORD', value: '@Microsoft.KeyVault(SecretUri=${postgresAppPasswordSecret.properties.secretUri})' }
      ]
    }
  }
}

resource apiReadsSecrets 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, api.id, keyVaultSecretsUserRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultSecretsUserRoleId)
    principalId: api.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

resource apiUsesBlobs 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: storage
  name: guid(storage.id, api.id, storageBlobDataContributorRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', storageBlobDataContributorRoleId)
    principalId: api.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

resource apiSendsEmails 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: communication
  name: guid(communication.id, api.id, emailServiceOwnerRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', emailServiceOwnerRoleId)
    principalId: api.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

output apiName string = api.name
output apiHost string = api.properties.defaultHostName
output portalName string = portal.name
output portalHost string = portal.properties.defaultHostname
output postgresHost string = postgres.properties.fullyQualifiedDomainName
output postgresAdminLogin string = postgresAdminLogin
output keyVaultName string = keyVault.name
