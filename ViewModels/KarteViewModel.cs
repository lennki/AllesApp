using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Devices.Sensors;

namespace AllesApp.ViewModels
{
    public partial class KarteViewModel : ObservableObject
    {
        [ObservableProperty]
        private HtmlWebViewSource _mapSource;

        public KarteViewModel()
        {
            // Die Initialisierung ohne await anstoßen.
            _ = InitializeMapAsync();
        }

        private async Task InitializeMapAsync()
        {
            try
            {
                var location = await Geolocation.Default.GetLastKnownLocationAsync();

                if (location == null)
                {
                    var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
                    location = await Geolocation.Default.GetLocationAsync(request);
                }

                if (location != null)
                {
                    LoadMap(location.Latitude, location.Longitude, true);
                }
                else
                {
                     // Fallback, falls kein Standort ermittelt werden kann
                    LoadMap(51.682445, 7.841583, false);
                }
            }
            catch (Exception ex)
            {
                // Bei Fehlern (z.B. fehlende Berechtigungen) Fallback laden
                LoadMap(51.682445, 7.841583, false);
            }
        }

        private void LoadMap(double latitude, double longitude, bool showMarker)
        {
            // Ersetze das Komma bei Kultur-spezifischer Formatierung (z.B. deutsch) durch einen Punkt.
            string latStr = latitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string lonStr = longitude.ToString(System.Globalization.CultureInfo.InvariantCulture);

            // Optionaler JS-Code, um den Marker nur bei gefundenem Standort anzuzeigen
            string markerScript = showMarker 
                ? $@"L.marker([{latStr}, {lonStr}]).addTo(map).bindPopup('Dein Standort').openPopup();" 
                : "";

            string htmlStr = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta name=""viewport"" content=""width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no"" />
                <link rel=""stylesheet"" href=""https://unpkg.com/leaflet@1.9.4/dist/leaflet.css"" integrity=""sha256-p4NxAoJBhIIN+hmNHrzRCf9tD/miZyoHS5obTRR9BMY="" crossorigin="""" />
                <script src=""https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"" integrity=""sha256-20nQCchB9co0qIjJZRGuk2/Z9VM+kNiyxNV1lvTlZBo="" crossorigin=""""></script>
                <style>
                    body {{
                        padding: 0;
                        margin: 0;
                    }}
                    html, body, #map {{
                        height: 100vh;
                        width: 100vw;
                    }}
                </style>
            </head>
            <body>
                <div id=""map""></div>
                <script>
                    var map = L.map('map').setView([{latStr}, {lonStr}], 13);

                    L.tileLayer('https://tile.openstreetmap.org/{{z}}/{{x}}/{{y}}.png', {{
                        maxZoom: 19,
                        attribution: '&copy; <a href=""http://www.openstreetmap.org/copyright"">OpenStreetMap</a>'
                    }}).addTo(map);

                    {markerScript}
                </script>
            </body>
            </html>";

            MapSource = new HtmlWebViewSource
            {
                Html = htmlStr
            };
        }
    }
}
