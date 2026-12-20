// PostgreSQL 17 Flexible Server, Burstable B1ms, one database.

param location string
param tags object
param serverName string

@description('Burstable size. B1ms is the D-016 default; B1s is the smaller fallback when a region has no B1ms capacity.')
@allowed([
  'Standard_B1ms'
  'Standard_B1s'
])
param skuName string = 'Standard_B1ms'

@description('Availability zone (1, 2 or 3), or empty to let Azure pick. A zone with spare capacity can get past RegionalAllocationFailed. Fixed once the server exists.')
param availabilityZone string = ''

@description('Days Azure keeps point-in-time backups (7 to 35). The 7-day default is the cheapest.')
@minValue(7)
@maxValue(35)
param backupRetentionDays int = 7

@description('Fixed admin login.')
param adminLogin string = 'ngmadmin'

@secure()
param postgresAdminPassword string

var databaseName = 'nextgenminds'

resource server 'Microsoft.DBforPostgreSQL/flexibleServers@2025-08-01' = {
  name: serverName
  location: location
  tags: tags
  sku: {
    name: skuName
    tier: 'Burstable'
  }
  properties: {
    version: '17'
    availabilityZone: empty(availabilityZone) ? null : availabilityZone
    administratorLogin: adminLogin
    administratorLoginPassword: postgresAdminPassword
    storage: {
      storageSizeGB: 32
      autoGrow: 'Disabled'
    }
    backup: {
      backupRetentionDays: backupRetentionDays
      geoRedundantBackup: 'Disabled'
    }
    highAvailability: {
      mode: 'Disabled'
    }
    network: {
      publicNetworkAccess: 'Enabled'
    }
    authConfig: {
      activeDirectoryAuth: 'Disabled'
      passwordAuth: 'Enabled'
    }
  }
}

// The server accepts one change at a time, so these are chained with dependsOn.
resource database 'Microsoft.DBforPostgreSQL/flexibleServers/databases@2025-08-01' = {
  parent: server
  name: databaseName
  properties: {
    charset: 'UTF8'
    collation: 'en_US.utf8'
  }
}

// 0.0.0.0 - 0.0.0.0 is Azure's special "allow Azure services" rule.
resource allowAzure 'Microsoft.DBforPostgreSQL/flexibleServers/firewallRules@2025-08-01' = {
  parent: server
  name: 'AllowAllAzureServicesAndResourcesWithinAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
  dependsOn: [database]
}

resource requireTls 'Microsoft.DBforPostgreSQL/flexibleServers/configurations@2025-08-01' = {
  parent: server
  name: 'require_secure_transport'
  properties: {
    value: 'ON'
    source: 'user-override'
  }
  dependsOn: [allowAzure]
}

output fqdn string = server.properties.fullyQualifiedDomainName
output databaseName string = database.name
output adminLogin string = adminLogin
