using System.Globalization;

namespace TransporteAcademico.Pages;

public partial class MapPage : ContentPage
{
    public MapPage()
    {
        InitializeComponent();
        MapaWeb.Navigated += async (_, _) => await MostrarUbicacionAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await MostrarUbicacionAsync();
    }

    private async Task MostrarUbicacionAsync()
    {
        try
        {
            var estado = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();

            if (estado != PermissionStatus.Granted)
                estado = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (estado != PermissionStatus.Granted)
                return;

            var ubicacion = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10)));

            if (ubicacion is null)
                return;

            // InvariantCulture: los decimales deben llevar punto, no coma.
            var script = string.Format(CultureInfo.InvariantCulture,
                "mostrarUbicacion({0}, {1})", ubicacion.Latitude, ubicacion.Longitude);

            await MapaWeb.EvaluateJavaScriptAsync(script);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo mostrar la ubicación: {ex.Message}");
        }
    }
}
