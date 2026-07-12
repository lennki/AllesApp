# Setup and Testing Guide - Issue Resolution

## Problem Identified

The original setup scripts were incomplete. They only copied the configuration template file but did not:
1. Restore NuGet dependencies
2. Build the test project
3. Generate assembly metadata files

This caused the error: **"metadata file allesapp.dll not found"** when trying to run tests.

## Solution Implemented

### Updated Setup Scripts

Both `setup-dev-environment.ps1` (Windows PowerShell) and `setup-dev-environment.sh` (Linux/macOS) have been enhanced to:

1. **Copy configuration template** - Creates `appsettings.json` from `appsettings.template.json`
2. **Restore NuGet dependencies** - Runs `dotnet restore` to download all required packages
3. **Build test project** - Builds only the test project (`AllesApp.UnitTests.csproj`) to generate metadata files

### Key Design Decision

The scripts build **only the test project** (not the full multi-target app) because:
- This is faster and doesn't require platform SDKs (Android, iOS, etc.)
- It's sufficient for running unit tests
- It generates all necessary assembly metadata files
- Tests now run reliably without errors

### Verification

After running the updated setup script:
- ✅ NuGet restore succeeds
- ✅ Test project builds successfully
- ✅ All 25 unit tests pass
- ✅ No "metadata not found" errors

## Usage

### First Time Setup

**Windows:**
```powershell
.\setup-dev-environment.ps1
```

**Linux/macOS:**
```bash
bash setup-dev-environment.sh
```

### Run Tests

After setup, run tests with:
```bash
dotnet test tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj
```

### Troubleshooting

If you encounter "metadata file not found" errors after setup:
1. Run the setup script again
2. Or manually rebuild: `dotnet build tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj -c Debug`

## Files Modified

- `setup-dev-environment.ps1` - Enhanced with restore and build steps
- `setup-dev-environment.sh` - Enhanced with restore and build steps  
- `SETUP.md` - Updated documentation with new troubleshooting section
