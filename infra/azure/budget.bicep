// Monthly budget for the whole subscription (both environments), with email alerts (ADR-007).
// Deployed once by the subscription owner; see infra/README.md.
targetScope = 'subscription'

param amountUsd int = 75

@description('Who receives the alerts. Passed at deploy time, never committed.')
param contactEmails array

param startDate string = utcNow('yyyy-MM-01')

var alertThresholds = [50, 80, 100]

resource budget 'Microsoft.Consumption/budgets@2024-08-01' = {
  name: 'budget-vitalcare-monthly'
  properties: {
    category: 'Cost'
    amount: amountUsd
    timeGrain: 'Monthly'
    timePeriod: { startDate: startDate }
    notifications: toObject(
      alertThresholds,
      threshold => 'actual${threshold}',
      threshold => {
        enabled: true
        operator: 'GreaterThanOrEqualTo'
        threshold: threshold
        thresholdType: 'Actual'
        contactEmails: contactEmails
      }
    )
  }
}
