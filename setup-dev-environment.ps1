# Setup Script für AllesApp - Tests und Entwicklungsumgebung
# Dieses Script kopiert Template-Dateien in ihre tatsächlichen Zieldate, wenn diese nicht existieren

# Kopiere appsettings.template.json zu appsettings.json wenn nicht vorhanden
if (-Not (Test-Path "appsettings.json")) {
    Copy-Item "appsettings.template.json" "appsettings.json"
    Write-Host "? appsettings.json erstellt aus Template"
} else {
    Write-Host "? appsettings.json existiert bereits"
}

Write-Host "Setup abgeschlossen! Du kannst jetzt die Tests ausführen:"
Write-Host "  dotnet test tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj"
