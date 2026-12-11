// Container Apps environment (Consumption) with the internal API and the public web app.

param location string
param tags object
param logAnalyticsName string
param apiImage string
param webImage string
param postgresHost string
param postgresDatabase string
param postgresAdminLogin string

@secure()
param postgresAdminPassword string

@secure()
param anthropicApiKey string

@description('Most the Anthropic calls may cost in one UTC month, in US dollars (D-024). New Quest requests are refused above it.')
param questMonthlyCostCapUsd int = 5

var apiAppName = 'ca-ngm-api-staging'
var webAppName = 'ca-ngm-web-staging'

// Only staging requires TLS to the database; local Docker uses SSL Mode=Disable.
var postgresConnection = 'Host=${postgresHost};Database=${postgresDatabase};Username=${postgresAdminLogin};Password=${postgresAdminPassword};SSL Mode=Require'

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' existing = {
  name: logAnalyticsName
}

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' = {
  name: 'cae-ngm-staging'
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
            { name: 'ASPNETCORE_ENVIRONMENT', value: 'Staging' }
            { name: 'ASPNETCORE_HTTP_PORTS', value: '8080' }
            // Staging always uses the real generator; "Fake" is refused outside Development.
            { name: 'Ai__Provider', value: 'Anthropic' }
            { name: 'Ai__Anthropic__ApiKey', secretRef: 'anthropic-api-key' }
            { name: 'QuestLimits__MonthlyCostCapUsd', value: string(questMonthlyCostCapUsd) }
          ]
        }
      ]
      scale: {
        minReplicas: 0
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
        minReplicas: 0
        maxReplicas: 1
      }
    }
  }
  dependsOn: [api]
}

output webUrl string = 'https://${web.properties.configuration.ingress.fqdn}'
