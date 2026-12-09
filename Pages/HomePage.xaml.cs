using Microsoft.Maui.Controls.Shapes;
using System.Globalization;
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

            // El JSON va desde la primera "{" después de MIS_RUTAS hasta la última "}".
            // Así no importan los comentarios ni el punto y coma.
            var inicio = texto.IndexOf('{', texto.IndexOf("MIS_RUTAS", StringComparison.Ordinal));
            var fin = texto.LastIndexOf('}');
            var json = texto[inicio..(fin + 1)];
            using var doc = JsonDocument.Parse(json);

            var indice = 0;
            foreach (var f in Figuras(doc.RootElement))
            {
                if (f.GetProperty("geometry").GetProperty("type").GetString() != "LineString")
                    continue;

                f.TryGetProperty("properties", out var props);
                var nombre = Propiedad(props, "nombre") ?? Propiedad(props, "name") ?? $"Ruta {indice + 1}";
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

    // Devuelve las figuras, aunque haya colecciones dentro de otras colecciones
    private static IEnumerable<JsonElement> Figuras(JsonElement e)
    {
        if (e.TryGetProperty("features", out var lista))
        {
            foreach (var hijo in lista.EnumerateArray())
                foreach (var f in Figuras(hijo))
                    yield return f;
        }
        else if (e.TryGetProperty("geometry", out _))
        {
            yield return e;
        }
    }

    // Acepta "#RRGGBB" o "rgba(r, g, b, a)" como lo guarda geojson.io
    private static Color LeerColor(string texto)
    {
        try
        {
            if (texto.StartsWith("rgb", StringComparison.OrdinalIgnoreCase))
            {
                var n = texto[(texto.IndexOf('(') + 1)..texto.IndexOf(')')]
                    .Split(',')
                    .Select(x => double.Parse(x.Trim(), CultureInfo.InvariantCulture))
                    .ToArray();
                return Color.FromRgb((int)n[0], (int)n[1], (int)n[2]);
            }
            return Color.FromArgb(texto);
        }
        catch
        {
            return Color.FromArgb("#5B3FD0");
        }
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
                    new Ellipse { Fill = LeerColor(color), WidthRequest = 14, HeightRequest = 14, VerticalOptions = LayoutOptions.Center },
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
