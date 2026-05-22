namespace AllesApp.Services
{
    public class LoginService : ILoginService
    {
        public async Task<bool> LoginAsync(string username, string password)
        {
            // Simuliert eine Netzwerkverzögerung, z.B. für einen API-Aufruf.
            await Task.Delay(1500);

            // Dies ist die Logik mit den Dummy-Daten.
            // In einer echten Anwendung würden Sie hier einen Dienst
            // (z.B. eine REST-API) aufrufen, um die Anmeldedaten zu überprüfen.
            if (username?.ToLower() == "admin" && password == "password")
            {
                // Anmeldung erfolgreich
                return true;
            }

            // Anmeldung fehlgeschlagen
            return false;
        }
    }
}