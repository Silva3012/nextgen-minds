// NextGen Minds staging (decision D-016). Deploys into an existing resource group.
// The Key Vault and its 'postgres-admin-password' secret are created by infra/setup-azure.sh.
// The 'anthropic-api-key' secret is set by hand (see the S2.1 write-up); a deploy fails until it exists.

targetScope = 'resourceGroup'

@description('Azure region. Defaults to the resource group region.')
param location string = resourceGroup().location

@description('Full API image reference, e.g. ghcr.io/silva3012/nextgen-minds-api:<sha>')
param apiImage string

@description('Full web image reference, e.g. ghcr.io/silva3012/nextgen-minds-web:<sha>')
param webImage string

@description('Name of the existing Key Vault that holds the secret postgres-admin-password.')
param keyVaultName string

@description('Region for PostgreSQL only. Empty = same as everything else. Used when the main region has no capacity for the small size (D-018).')
param postgresLocation string = ''

@description('PostgreSQL size: Standard_B1ms (default) or Standard_B1s.')
param postgresSku string = 'Standard_B1ms'

@description('PostgreSQL availability zone (1, 2 or 3), or empty to let Azure pick.')
param postgresZone string = ''

var tags = {
  app: 'nextgenminds'
  env: 'staging'
}
var suffix = uniqueString(resourceGroup().id)
var postgresRegion = empty(postgresLocation) ? location : postgresLocation
// The region is part of the name: Azure won't reuse a name in a different region, even for a server that failed to create.
var postgresServerName = 'pg-ngm-staging-${uniqueString(resourceGroup().id, postgresRegion)}'

// ---- Monitoring -------------------------------------------------------------
resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'log-ngm-staging'
  location: location
  tags: tags
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
    workspaceCapping: {
      dailyQuotaGb: json('0.15')
    }
  }
}

// The API sends telemetry here through its connection string (env var on the API container app).
resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'appi-ngm-staging'
  location: location
  kind: 'web'
  tags: tags
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalytics.id
  }
}

// ---- Storage ----------------------------------------------------------------
resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: 'stngm${suffix}'
  location: location
  tags: tags
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    supportsHttpsTrafficOnly: true
    minimumTlsVersion: 'TLS1_2'
    allowBlobPublicAccess: false
  }
}

// Evidence photos and voice notes (D-028). Private: the browser uploads with a short-lived SAS the API signs with the
// account key, and reads with another one. CORS lets the web app's origin PUT/GET straight to Blob.
resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storage
  name: 'default'
  properties: {
    cors: {
      corsRules: [
        {
          allowedOrigins: [apps.outputs.webUrl]
          allowedMethods: ['PUT', 'GET', 'HEAD', 'OPTIONS']
          allowedHeaders: ['content-type', 'x-ms-blob-type', 'x-ms-version']
          exposedHeaders: []
          maxAgeInSeconds: 3600
        }
      ]
    }
  }
}

resource evidenceContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobService
  name: 'evidence'
  properties: {
    publicAccess: 'None'
  }
}

// ---- Database and apps (modules, because they take the secret password) -----
resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

module database 'modules/database.bicep' = {
  name: 'database'
  params: {
    location: postgresRegion
    tags: tags
    serverName: postgresServerName
    skuName: postgresSku
    availabilityZone: postgresZone
    postgresAdminPassword: keyVault.getSecret('postgres-admin-password')
  }
}

module apps 'modules/apps.bicep' = {
  name: 'apps'
  params: {
    location: location
    tags: tags
    logAnalyticsName: logAnalytics.name
    apiImage: apiImage
    webImage: webImage
    postgresHost: database.outputs.fqdn
    postgresDatabase: database.outputs.databaseName
    postgresAdminLogin: database.outputs.adminLogin
    appInsightsConnectionString: appInsights.properties.ConnectionString
    postgresAdminPassword: keyVault.getSecret('postgres-admin-password')
    anthropicApiKey: keyVault.getSecret('anthropic-api-key')
    storageAccountName: storage.name
  }
}

output webUrl string = apps.outputs.webUrl
