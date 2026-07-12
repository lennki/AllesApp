# Setup for Local Development and Tests

After cloning the repository, you need to set up your local development environment:

## Automatic Setup (Recommended)

### Windows PowerShell:
```powershell
.\setup-dev-environment.ps1
```

### Linux/macOS/WSL:
```bash
bash setup-dev-environment.sh
```

**What the setup script does:**
1. Creates `appsettings.json` from the template (if needed)
2. Restores all NuGet dependencies with `dotnet restore`
3. Builds the main project to generate metadata files
4. Builds the test project to ensure all assembly metadata is available

## Manual Setup

If the setup scripts don't work, follow these steps manually:

1. Copy `appsettings.template.json` to `appsettings.json`:
   ```
   cp appsettings.template.json appsettings.json
   ```

2. Restore NuGet dependencies:
   ```
   dotnet restore
   ```

3. Build the main project:
   ```
   dotnet build AllesApp.csproj -c Debug
   ```

4. Build the test project:
   ```
   dotnet build tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj -c Debug
   ```

5. Edit `appsettings.json` and add your local configuration values:
   - Supabase URL and Anonymous Key
   - Google Gemini API Key
   - Other specific settings

## Running Tests

After setup, you can run the unit tests:

```bash
dotnet test tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj
```

Or in Visual Studio:
- Open Test Explorer (Ctrl+E, T)
- Run all tests or select specific tests

## Troubleshooting

**Error: "metadata file allesapp.dll not found"**
- This usually means the project hasn't been built yet
- Run the setup script again or manually run: `dotnet build tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj -c Debug`

**Error: "Project reference not resolved"**
- Run `dotnet restore` to download all NuGet dependencies

**Tests still fail after setup:**
- Clean and rebuild: `dotnet clean && dotnet build`
- Check that `appsettings.json` exists in the root directory

## Important: Security

⚠️ **The file `appsettings.json` is ignored by Git** (see `.gitignore`) to prevent secrets from being committed to the repository.

Make sure your local `appsettings.json` is never committed to git!

