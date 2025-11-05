# Azure DevOps Personal Access Token (PAT) Permissions Guide

## 📖 Read-Only Access (Recommended for Initial Setup)

### Required Permissions for Read-Only Mode:
- ✅ **Work Items (Read)** - Required to read work item content
- ✅ **Project and Team (Read)** - Required to access project information

### What You Can Do with Read-Only PAT:
- ✅ Extract work item content (Title, Description, Acceptance Criteria)
- ✅ Analyze requirements quality
- ✅ Generate detailed analysis reports
- ✅ View work item metadata and relationships
- ✅ Test connection and permissions
- ✅ Get project and work item type information

### What You Cannot Do with Read-Only PAT:
- ❌ Update work items with analysis results
- ❌ Add comments to work items
- ❌ Set custom quality score fields
- ❌ Modify work item state or assignments

## 🔐 Read-Write Access (Full Features)

### Required Permissions for Full Functionality:
- ✅ **Work Items (Read & Write)** - Required for all work item operations
- ✅ **Project and Team (Read)** - Required to access project information

### Additional Features with Read-Write PAT:
- ✅ All read-only features PLUS:
- ✅ Update work items with analysis results
- ✅ Add structured analysis comments
- ✅ Set quality scores in custom fields
- ✅ Track quality improvements over time

## 🚀 Creating Your PAT

### Step 1: Navigate to PAT Settings
1. Go to https://dev.azure.com/softuravault
2. Click on your profile picture (top right)
3. Select **Personal Access Tokens**
4. Click **+ New Token**

### Step 2: Configure Token Settings

#### For Read-Only Mode:
```
Name: DeliveryAutomationPlatform-ReadOnly
Organization: softuravault
Expiration: 90 days (or custom)

Scopes:
☑️ Work Items (Read)
☑️ Project and Team (Read)
```

#### For Full Access Mode:
```
Name: DeliveryAutomationPlatform-FullAccess
Organization: softuravault
Expiration: 90 days (or custom)

Scopes:
☑️ Work Items (Read & Write)
☑️ Project and Team (Read)
```

### Step 3: Save and Configure
1. Click **Create**
2. **IMPORTANT**: Copy the token immediately (it won't be shown again)
3. Store it securely using user secrets

## 🔧 Configuration Examples

### Read-Only Configuration (appsettings.json):
```json
{
  "AzureDevOps": {
    "OrganizationName": "softuravault",
    "ProjectName": "YOUR_PROJECT_NAME",
    "PersonalAccessToken": "",
    "EnableAutoUpdates": false,
    "ReadOnlyMode": true,
    "SupportedWorkItemTypes": ["User Story", "Bug", "Feature", "Epic", "Task"]
  }
}
```

### Full Access Configuration (appsettings.json):
```json
{
  "AzureDevOps": {
    "OrganizationName": "softuravault",
    "ProjectName": "YOUR_PROJECT_NAME",
    "PersonalAccessToken": "",
    "EnableAutoUpdates": true,
    "ReadOnlyMode": false,
    "QualityScoreFieldName": "Custom.QualityScore",
    "SupportedWorkItemTypes": ["User Story", "Bug", "Feature", "Epic", "Task"]
  }
}
```

## ⚠️ Security Best Practices

1. **Never commit PAT to source control**
2. **Use user secrets for development:**
   ```bash
   dotnet user-secrets set "AzureDevOps:PersonalAccessToken" "your-pat-here"
   ```
3. **Use environment variables for production:**
   ```bash
   AZUREDEVOPS__PERSONALACCESSTOKEN=your-pat-here
   ```
4. **Set appropriate expiration dates** (30-90 days recommended)
5. **Use minimal required permissions** (start with read-only)
6. **Rotate tokens regularly**
7. **Monitor token usage** in Azure DevOps

## 🧪 Testing Your Configuration

### Test Read-Only Access:
```powershell
.\setup-softuravault-devops.ps1 -ProjectName "YourProject" -PersonalAccessToken "your-pat" -ReadOnlyMode
```

### Test Full Access:
```powershell
.\setup-softuravault-devops.ps1 -ProjectName "YourProject" -PersonalAccessToken "your-pat"
```

## 🎯 Recommendation

**Start with Read-Only access** to:
- ✅ Test the integration safely
- ✅ Verify your project access
- ✅ Generate analysis reports
- ✅ Understand the quality insights

**Upgrade to Read-Write** when you want to:
- ✅ Automatically update work items
- ✅ Track quality improvements
- ✅ Enable full automation features

## 🔄 Switching Between Modes

You can easily switch between read-only and read-write modes by:
1. Updating the PAT permissions in Azure DevOps
2. Changing the configuration settings
3. No code changes required!

---

**Questions?** Check the troubleshooting section in `docs/AZURE_DEVOPS_SETUP.md`