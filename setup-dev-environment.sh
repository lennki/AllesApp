#!/bin/bash
# Setup Script for AllesApp - Tests and Development Environment
# This script prepares the development environment by:
# 1. Copying template files
# 2. Restoring dependencies
# 3. Building only the test project to generate metadata files (avoids multi-platform builds)

set -e  # Exit on error

trap 'echo "Setup failed"; exit 1' ERR

# Copy appsettings.template.json to appsettings.json if it doesn't exist
if [ ! -f "appsettings.json" ]; then
	cp "appsettings.template.json" "appsettings.json"
	echo "OK appsettings.json created from template"
else
	echo "OK appsettings.json already exists"
fi

# Restore NuGet dependencies
echo ""
echo "Restoring NuGet dependencies..."
dotnet restore
echo "OK NuGet dependencies restored successfully"

# Build only the test project (this is sufficient for running tests)
# We avoid the full multi-target build which requires Android SDK, iOS SDK, etc.
echo ""
echo "Building test project..."
dotnet build tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj -c Debug
echo "OK Test project built successfully"

echo ""
echo "================================================"
echo "Setup completed successfully!"
echo "================================================"
echo ""
echo "You can now run tests with:"
echo "  dotnet test tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj"
echo ""
