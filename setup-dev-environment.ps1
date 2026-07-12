# Setup Script for AllesApp - Tests and Development Environment
# This script prepares the development environment by:
# 1. Copying template files
# 2. Restoring dependencies
# 3. Building only the test project to generate metadata files (avoids multi-platform builds)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

try {
	# Copy appsettings.template.json to appsettings.json if it doesn't exist
	if (-Not (Test-Path "appsettings.json")) {
		Copy-Item "appsettings.template.json" "appsettings.json"
		Write-Host "OK appsettings.json created from template"
	} else {
		Write-Host "OK appsettings.json already exists"
	}

	# Restore NuGet dependencies
	Write-Host ""
	Write-Host "Restoring NuGet dependencies..."
	dotnet restore
	if ($LASTEXITCODE -ne 0) {
		throw "dotnet restore failed"
	}
	Write-Host "OK NuGet dependencies restored successfully"

	# Build only the test project (this is sufficient for running tests)
	# We avoid the full multi-target build which requires Android SDK, iOS SDK, etc.
	Write-Host ""
	Write-Host "Building test project..."
	dotnet build tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj -c Debug
	if ($LASTEXITCODE -ne 0) {
		throw "dotnet build test project failed"
	}
	Write-Host "OK Test project built successfully"

	Write-Host ""
	Write-Host "================================================"
	Write-Host "Setup completed successfully!"
	Write-Host "================================================"
	Write-Host ""
	Write-Host "You can now run tests with:"
	Write-Host "  dotnet test tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj"
	Write-Host ""
	Write-Host "Or in Visual Studio with:"
	Write-Host "  Test Explorer (Ctrl+E, T)"
} catch {
	Write-Error "Setup failed: $_"
	exit 1
}
