// Container Apps environment (Consumption) with the internal API and the public web app.

param location string
param tags object
param logAnalyticsName string
param apiImage string
param webImage string
param postgresHost string
param postgresDatabase string
param postgresAdminLogin string

@description('Application Insights connection string. It only says where to send telemetry (Microsoft documents it as not secret), so it is a plain env var, not a secret.')
param appInsightsConnectionString string

@description('Storage account that holds the evidence container. The API gets its connection string (with the account key) as a secret.')
param storageAccountName string

@secure()
param postgresAdminPassword string

@secure()
param anthropicApiKey string

@description('staging or production. Part of the Container Apps environment and app names.')
param environmentName string

@description('Value of ASPNETCORE_ENVIRONMENT for the API (Staging or Production).')
param aspNetCoreEnvironment string

@description('API replicas kept running. 0 = scale to zero (staging); 1 = always on (production).')
@minValue(0)
@maxValue(1)
param apiMinReplicas int = 0

@description('Web replicas kept running. 0 = scale to zero.')
@minValue(0)
@maxValue(1)
param webMinReplicas int = 0

@description('Most the Anthropic calls may cost in one UTC month, in US dollars (D-024). New Quest requests are refused above it.')
param questMonthlyCostCapUsd int = 5

var apiAppName = 'ca-ngm-api-${environmentName}'
var webAppName = 'ca-ngm-web-${environmentName}'

// Both deployed environments require TLS to the database; local Docker uses SSL Mode=Disable.
var postgresConnection = 'Host=${postgresHost};Database=${postgresDatabase};Username=${postgresAdminLogin};Password=${postgresAdminPassword};SSL Mode=Require'

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: storageAccountName
}

// The API signs upload and read links (SAS) with the account key (D-028). No role assignment is needed for this, so the
// deploy identity can stay Contributor. The key is read at deploy time and kept as a Container App secret.
var blobConnection = 'DefaultEndpointsProtocol=https;AccountName=${storage.name};AccountKey=${storage.listKeys().keys[0].value};EndpointSuffix=${az.environment().suffixes.storage}'

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' existing = {
  name: logAnalyticsName
}

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' = {
  name: 'cae-ngm-${environmentName}'
  location: location
  tags: tags
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logAnalytics.properties.customerId
        sharedKey: logAnalytics.listKeys().primarySharedKey
      }
    }
    workloadProfiles: [
      {
        name: 'Consumption'
        workloadProfileType: 'Consumption'
      }
    ]
  }
}

// Internal ingress only: the public surface is the web app, which proxies /api/*.
resource api 'Microsoft.App/containerApps@2025-01-01' = {
  name: apiAppName
  location: location
  tags: tags
  properties: {
    managedEnvironmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: false
        targetPort: 8080
        transport: 'auto'
        allowInsecure: true
      }
      secrets: [
        {
          name: 'postgres-connection'
          // The linter can't see that this string is built from a @secure() parameter.
          #disable-next-line use-secure-value-for-secure-inputs
          value: postgresConnection
        }
        {
          name: 'anthropic-api-key'
          value: anthropicApiKey
        }
        {
          name: 'blob-connection'
          // Built from the account key, so the linter can't see it is a secret.
          #disable-next-line use-secure-value-for-secure-inputs
          value: blobConnection
        }
      ]
    }
    template: {
      containers: [
        {
          name: 'api'
          image: apiImage
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
          env: [
            { name: 'ConnectionStrings__Postgres', secretRef: 'postgres-connection' }
            { name: 'ConnectionStrings__Blob', secretRef: 'blob-connection' }
            { name: 'ASPNETCORE_ENVIRONMENT', value: aspNetCoreEnvironment }
            { name: 'ASPNETCORE_HTTP_PORTS', value: '8080' }
            // A single API instance applies migrations at startup (D-021) and seeds the Quest library (S5.3).
            { name: 'Database__MigrateOnStartup', value: 'true' }
            { name: 'LibrarySeed__Enabled', value: 'true' }
            // Deployed environments always use the real generator; "Fake" is refused outside Development.
            { name: 'Ai__Provider', value: 'Anthropic' }
            { name: 'Ai__Anthropic__ApiKey', secretRef: 'anthropic-api-key' }
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsightsConnectionString }
            { name: 'QuestLimits__MonthlyCostCapUsd', value: string(questMonthlyCostCapUsd) }
          ]
        }
      ]
      scale: {
        minReplicas: apiMinReplicas
        maxReplicas: 1
      }
    }
  }
}

// Inside the environment, an app is reachable by its name over http (port 80).
resource web 'Microsoft.App/containerApps@2025-01-01' = {
  name: webAppName
  location: location
  tags: tags
  properties: {
    managedEnvironmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 3000
        transport: 'auto'
      }
    }
    template: {
      containers: [
        {
          name: 'web'
          image: webImage
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
          env: [
            { name: 'API_BASE_URL', value: 'http://${apiAppName}' }
          ]
        }
      ]
      scale: {
        minReplicas: webMinReplicas
        maxReplicas: 1
      }
    }
  }
  dependsOn: [api]
}

output webUrl string = 'https://${web.properties.configuration.ingress.fqdn}'
