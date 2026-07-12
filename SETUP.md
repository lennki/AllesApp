# Setup für Lokale Entwicklung und Tests

Nachdem du das Repository geklont hast, musst du deine lokale Entwicklungsumgebung einrichten:

## Automatisches Setup (Empfohlen)

### Windows PowerShell:
```powershell
.\setup-dev-environment.ps1
```

### Linux/macOS/WSL:
```bash
bash setup-dev-environment.sh
```

## Manuelles Setup

Falls die Setup-Scripts nicht funktionieren, kopiere einfach die Template-Datei:

1. Kopiere `appsettings.template.json` zu `appsettings.json`:
   ```
   cp appsettings.template.json appsettings.json
   ```

2. Bearbeite `appsettings.json` und füge deine lokalen Konfigurationswerte ein:
   - Supabase URL und Anonymous Key
   - Google Gemini API Key
   - Andere spezifische Einstellungen

## Tests ausführen

Nach dem Setup kannst du die Unit Tests ausführen:

```bash
dotnet test tests/AllesApp.UnitTests/AllesApp.UnitTests.csproj
```

## Wichtig: Sicherheit

⚠️ **Die Datei `appsettings.json` wird von Git ignoriert** (siehe `.gitignore`), um zu verhindern, dass Secrets ins Repository committed werden.

Stelle sicher, dass deine lokale `appsettings.json` niemals in git committet wird!
