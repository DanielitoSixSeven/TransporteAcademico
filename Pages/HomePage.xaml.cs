using Microsoft.Maui.Controls.Shapes;
using System.Text.Json;

namespace TransporteAcademico.Pages;

public partial class HomePage : ContentPage
{
    // Mismos colores de reserva que usa mapa.html
    private static readonly string[] Colores = ["#5B3FD0", "#F5A623", "#2ECC71", "#E74C3C", "#1A73E8"];

    public HomePage()
    {
        InitializeComponent();
        _ = CargarLineasAsync();
    }

    private async Task CargarLineasAsync()
    {
        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("rutas.js");
            using var lector = new StreamReader(stream);
            var texto = await lector.ReadToEndAsync();

            // Nos quedamos con el JSON que va después de "const MIS_RUTAS ="
            var json = texto[(texto.IndexOf('=') + 1)..].Trim().TrimEnd(';');
            using var doc = JsonDocument.Parse(json);

            var indice = 0;
            foreach (var f in doc.RootElement.GetProperty("features").EnumerateArray())
            {
                if (f.GetProperty("geometry").GetProperty("type").GetString() != "LineString")
                    continue;

                f.TryGetProperty("properties", out var props);
                var nombre = Propiedad(props, "nombre") ?? $"Ruta {indice + 1}";
                var color = Propiedad(props, "color") ?? Propiedad(props, "stroke") ?? Colores[indice % Colores.Length];
                indice++;

                ListaLineas.Add(CrearTarjeta(nombre, color));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudieron leer las rutas: {ex.Message}");
        }

        MensajeVacio.IsVisible = ListaLineas.Children.Count == 0;
    }

    private static string? Propiedad(JsonElement props, string nombre) =>
        props.ValueKind == JsonValueKind.Object &&
        props.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    private View CrearTarjeta(string nombre, string color)
    {
        var tarjeta = new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#E6E1F5"),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            Padding = 16,
            Content = new Grid
            {
                ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
                ColumnSpacing = 12,
                Children =
                {
                    new Ellipse { Fill = Color.FromArgb(color), WidthRequest = 14, HeightRequest = 14, VerticalOptions = LayoutOptions.Center },
                    Columna(new VerticalStackLayout
                    {
                        Children =
                        {
                            new Label { Text = nombre, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#1F1A3D") },
                            new Label { Text = "Toca para ver la ruta", FontSize = 13, TextColor = Colors.Gray },
                        }
                    }, 1),
                    Columna(new Label { Text = "›", FontSize = 28, TextColor = Color.FromArgb("#5B3FD0"), VerticalOptions = LayoutOptions.Center }, 2),
                }
            }
        };

        var toque = new TapGestureRecognizer();
        toque.Tapped += async (_, _) =>
            await Shell.Current.GoToAsync($"//MapPage?ruta={Uri.EscapeDataString(nombre)}");
        tarjeta.GestureRecognizers.Add(toque);

        return tarjeta;
    }

    private static T Columna<T>(T vista, int columna) where T : View
    {
        Grid.SetColumn(vista, columna);
        return vista;
    }
}
