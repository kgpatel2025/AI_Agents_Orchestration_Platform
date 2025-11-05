# Azure DevOps Integration Setup Guide

## Overview

The Delivery Automation Platform integrat## 5. Testing Integration

### 5.1 Quick Connection Test Script

Use the provided PowerShell script to test your Azure DevOps connection:

```powershell
cd scripts
.\test-azure-devops-connection.ps1 -OrganizationName "your-org" -ProjectName "your-project" -PersonalAccessToken "your-pat" -WorkItemId "123"
```

This script will:
- ✅ Test project access
- ✅ Verify work item type permissions  
- ✅ Test work item reading (if ID provided)
- ✅ Check update permissions
- ✅ Provide troubleshooting guidance

### 5.2 API Health Check
Use the health check endpoint:
```bash
GET /api/platform/health
```

Look for Azure DevOps connection status.

### 5.3 Test Work Item Analysisre DevOps to automatically analyze work item quality and provide improvement recommendations. This guide walks you through setting up the integration.

## Prerequisites

1. ✅ Azure DevOps organization and project
2. ✅ Personal Access Token (PAT) with appropriate permissions
3. ✅ .NET 8.0 application running
4. ✅ Work items to analyze (User Stories, Features, Bugs, etc.)

## Step 1: Create Personal Access Token (PAT)

### 1.1 Navigate to Personal Access Tokens
1. Sign in to your Azure DevOps organization: `https://dev.azure.com/{your-organization}`
2. Click on your profile picture (top right)
3. Select **Personal access tokens**
4. Click **+ New Token**

### 1.2 Configure Token Permissions
**Token Name**: `Delivery-Automation-Platform`
**Organization**: Select your organization
**Expiration**: Choose appropriate timeframe (recommend 90 days initially)

**Required Scopes:**
- ✅ **Work items**: Read & write
- ✅ **Project and team**: Read
- ✅ **Build**: Read (if analyzing build-related work items)

### 1.3 Save Token
1. Click **Create**
2. **IMPORTANT**: Copy the token immediately - you won't see it again
3. Store securely (we'll use it in configuration)

## Step 2: Configure Application Settings

### 2.1 Update appsettings.json
Update your `appsettings.json` file:

```json
{
  "AzureDevOps": {
    "OrganizationName": "your-organization-name",
    "ProjectName": "your-project-name",
    "PersonalAccessToken": "your-pat-token-here",
    "QualityScoreFieldName": "Custom.QualityScore",
    "TimeoutSeconds": 30,
    "EnableAutoUpdates": true,
    "SupportedWorkItemTypes": ["User Story", "Bug", "Feature", "Epic", "Task"]
  }
}
```

### 2.2 Environment Variables (Alternative)
For production/security, use environment variables:

```bash
export AZUREDEVOPS__ORGANIZATIONNAME="your-organization"
export AZUREDEVOPS__PROJECTNAME="your-project"
export AZUREDEVOPS__PERSONALACCESSTOKEN="your-pat-token"
```

## Step 3: Enable Real Azure DevOps Service

### 3.1 Update Program.cs
In `src/DeliveryAutomationPlatform.API/Program.cs`, replace:

```csharp
// Change this line:
builder.Services.AddScoped<IAzureDevOpsService, PlaceholderAzureDevOpsService>();

// To this:
builder.Services.AddScoped<IAzureDevOpsService, AzureDevOpsService>();
```

### 3.2 Rebuild Application
```bash
dotnet build
dotnet run
```

## Step 4: Optional - Create Custom Quality Score Field

### 4.1 Create Custom Field (Admin Required)
1. Go to **Organization Settings** > **Process**
2. Select your process template
3. Choose work item type (e.g., "User Story")
4. Add custom field:
   - **Name**: `Quality Score`
   - **Reference name**: `Custom.QualityScore`
   - **Type**: Decimal
   - **Description**: "Automated quality score from Delivery Automation Platform"

### 4.2 Update Configuration
Ensure `QualityScoreFieldName` in your config matches the custom field reference name.

## Step 5: Test the Integration

### 5.1 Test Connection
Use the health check endpoint:
```bash
GET /api/platform/health
```

Look for Azure DevOps connection status.

### 5.2 Test Work Item Analysis
```bash
POST /api/requirements/analyze
Content-Type: application/json

{
  "requirementId": "12345",
  "source": "azure-devops",
  "workItemId": "12345"
}
```

### 5.3 Verify Results
Check your Azure DevOps work item for:
- ✅ New comment with analysis results
- ✅ Updated quality score field (if configured)
- ✅ No errors in application logs

## Step 6: Advanced Configuration

### 6.1 Work Item Type Filtering
Configure which work item types to process:

```json
{
  "AzureDevOps": {
    "SupportedWorkItemTypes": [
      "User Story",
      "Product Backlog Item", 
      "Feature",
      "Epic",
      "Bug"
    ]
  }
}
```

### 6.2 Quality Thresholds
Set project-specific quality thresholds:

```json
{
  "Platform": {
    "DefaultQualityThreshold": 7.0,
    "QualityThresholds": {
      "enterprise": 8.5,
      "agile": 7.0,
      "prototype": 5.0
    }
  }
}
```

## Step 7: Security Best Practices

### 7.1 PAT Security
- ✅ Use minimum required permissions
- ✅ Set reasonable expiration dates
- ✅ Rotate tokens regularly
- ✅ Monitor token usage in Azure DevOps

### 7.2 Environment Security
- ✅ Never commit PATs to source control
- ✅ Use Azure Key Vault for production
- ✅ Implement proper access controls
- ✅ Enable audit logging

### 7.3 Key Vault Integration (Production)
```csharp
// In Program.cs for production
builder.Configuration.AddAzureKeyVault(
    new Uri("https://your-keyvault.vault.azure.net/"),
    new DefaultAzureCredential()
);
```

## Step 8: Monitoring and Troubleshooting

### 8.1 Enable Detailed Logging
```json
{
  "Logging": {
    "LogLevel": {
      "DeliveryAutomationPlatform.Core.Services.Requirements.AzureDevOpsService": "Debug"
    }
  }
}
```

### 8.2 Common Issues

**Connection Failed**
- ✅ Verify organization name (case-sensitive)
- ✅ Check PAT permissions and expiration
- ✅ Ensure project name is correct

**Work Item Not Found**
- ✅ Verify work item ID exists
- ✅ Check project permissions
- ✅ Ensure work item type is supported

**Update Failures**
- ✅ Verify PAT has write permissions
- ✅ Check custom field configuration
- ✅ Review field permissions and rules

### 8.3 Health Monitoring
Monitor these endpoints:
- `/api/platform/health` - Overall platform health
- `/api/platform/agents` - Agent status
- Application logs for integration errors

## Step 9: Usage Examples

### 9.1 Analyze Single Work Item
```bash
curl -X POST "https://your-api/api/requirements/analyze" \
  -H "Content-Type: application/json" \
  -d '{
    "requirementId": "12345",
    "source": "azure-devops",
    "workItemId": "12345",
    "projectType": "agile"
  }'
```

### 9.2 Bulk Analysis
```bash
curl -X POST "https://your-api/api/requirements/analyze-bulk" \
  -H "Content-Type: application/json" \
  -d '{
    "workItemIds": ["12345", "12346", "12347"],
    "projectType": "agile"
  }'
```

## Step 10: Next Steps

Once Azure DevOps integration is working:

1. ✅ **User Story Quality Gate**: Automatically validate INVEST criteria
2. ✅ **Test Case Auto-Generator**: Generate tests from acceptance criteria  
3. ✅ **Dashboard Integration**: Real-time quality metrics
4. ✅ **Workflow Automation**: Trigger analysis on work item updates

---

## Support

**Need Help?**
- Check application logs for detailed error messages
- Verify Azure DevOps permissions
- Test connection using Azure DevOps REST API directly
- Create GitHub issue with configuration details (remove sensitive data)

**Security Note**: Never share PATs or include them in screenshots/logs when seeking support.

---

**Status**: Production Ready ✅
**Last Updated**: September 2025