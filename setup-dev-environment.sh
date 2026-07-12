#!/bin/bash
# Setup Script für AllesApp - Tests und Entwicklungsumgebung
# Dieses Script kopiert Template-Dateien in ihre tatsächlichen Zieldateien, wenn diese nicht existieren

# Kopiere appsettings.template.json zu appsettings.json wenn nicht vorhanden
if [ ! -f "appsettings.json" ]; then
    cp "appsettings.template.json" "appsettings.json"
    echo "? appsettings.json erstellt aus Template"
else
    echo "? appsettings.json existiert bereits"
fi

echo "Setup abgeschlossen! Du kannst jetzt die Tests ausführen:"
echo "  dotnet test tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj"
