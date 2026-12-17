using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GoMed.Controls
{
    public partial class SelectorFecha : UserControl
    {
        private enum VistaCalendario { Dias, Meses, Anios }

        private static readonly string[] MesesCompletos =
        {
            "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
            "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"
        };

        private static readonly string[] MesesCortos =
        {
            "Ene", "Feb", "Mar", "Abr", "May", "Jun",
            "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"
        };

        private VistaCalendario _vistaActual = VistaCalendario.Dias;
        private int _anioVisualizado = DateTime.Today.Year;
        private int _mesVisualizado = DateTime.Today.Month;
        private int _anioInicioBloque;
        private bool _actualizandoTexto;
        private DateTime _ultimoCierrePopup = DateTime.MinValue;

        public event EventHandler<DateTime?>? SelectedDateChanged;

        public static readonly DependencyProperty SelectedDateProperty =
            DependencyProperty.Register(
                nameof(SelectedDate),
                typeof(DateTime?),
                typeof(SelectorFecha),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedDateChanged));

        public static readonly DependencyProperty PlaceholderProperty =
            DependencyProperty.Register(
                nameof(Placeholder),
                typeof(string),
                typeof(SelectorFecha),
                new PropertyMetadata("DD/MM/AAAA"));

        public static readonly DependencyProperty AbrirEnVistaAniosProperty =
            DependencyProperty.Register(
                nameof(AbrirEnVistaAnios),
                typeof(bool),
                typeof(SelectorFecha),
                new PropertyMetadata(false));

        public static readonly DependencyProperty SoloFechasPasadasProperty =
            DependencyProperty.Register(
                nameof(SoloFechasPasadas),
                typeof(bool),
                typeof(SelectorFecha),
                new PropertyMetadata(false));

        public DateTime? SelectedDate
        {
            get => (DateTime?)GetValue(SelectedDateProperty);
            set => SetValue(SelectedDateProperty, value);
        }

        public string Placeholder
        {
            get => (string)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }

        public bool AbrirEnVistaAnios
        {
            get => (bool)GetValue(AbrirEnVistaAniosProperty);
            set => SetValue(AbrirEnVistaAniosProperty, value);
        }

        public bool SoloFechasPasadas
        {
            get => (bool)GetValue(SoloFechasPasadasProperty);
            set => SetValue(SoloFechasPasadasProperty, value);
        }

        public DateTime MinDate { get; set; } = new DateTime(1900, 1, 1);
        public DateTime? MaxDate { get; set; }

        private DateTime? FechaMaximaEfectiva => SoloFechasPasadas
            ? (MaxDate.HasValue && MaxDate.Value < DateTime.Today ? MaxDate : DateTime.Today)
            : MaxDate;

        public SelectorFecha()
        {
            InitializeComponent();
        }

        private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (SelectorFecha)d;
            var nuevaFecha = (DateTime?)e.NewValue;

            if (!control._actualizandoTexto)
            {
                control._actualizandoTexto = true;
                control.txtFecha.Text = nuevaFecha?.ToString("dd/MM/yyyy") ?? string.Empty;
                control._actualizandoTexto = false;
            }

            control.SelectedDateChanged?.Invoke(control, nuevaFecha);
        }

        // --- APERTURA Y CIERRE DEL POPUP ---

        private void BtnAbrirPopup_Click(object sender, RoutedEventArgs e)
        {
            // Evita que al hacer clic en el botón para cerrar se vuelva a abrir inmediatamente
            if ((DateTime.Now - _ultimoCierrePopup).TotalMilliseconds < 180)
                return;

            var fechaBase = SelectedDate ?? DateTime.Today;
            _anioVisualizado = fechaBase.Year;
            _mesVisualizado = fechaBase.Month;

            if (!SelectedDate.HasValue && AbrirEnVistaAnios)
            {
                _vistaActual = VistaCalendario.Anios;
                CalcularBloqueAnios(_anioVisualizado);
            }
            else
            {
                _vistaActual = VistaCalendario.Dias;
            }

            RenderizarVistaActual();
            popupCalendario.IsOpen = true;
        }

        private void PopupCalendario_Closed(object? sender, EventArgs e)
        {
            _ultimoCierrePopup = DateTime.Now;
        }

        // --- NAVEGACIÓN DE CABECERA ---

        private void BtnMesHeader_Click(object sender, RoutedEventArgs e)
        {
            _vistaActual = _vistaActual == VistaCalendario.Meses
                ? VistaCalendario.Dias
                : VistaCalendario.Meses;
            RenderizarVistaActual();
        }

        private void BtnAnioHeader_Click(object sender, RoutedEventArgs e)
        {
            if (_vistaActual == VistaCalendario.Anios)
            {
                _vistaActual = VistaCalendario.Dias;
            }
            else
            {
                CalcularBloqueAnios(_anioVisualizado);
                _vistaActual = VistaCalendario.Anios;
            }
            RenderizarVistaActual();
        }

        private void BtnAnterior_Click(object sender, RoutedEventArgs e)
        {
            switch (_vistaActual)
            {
                case VistaCalendario.Dias:
                    var mesAnt = new DateTime(_anioVisualizado, _mesVisualizado, 1).AddMonths(-1);
                    if (mesAnt.Year >= MinDate.Year)
                    {
                        _anioVisualizado = mesAnt.Year;
                        _mesVisualizado = mesAnt.Month;
                    }
                    break;
                case VistaCalendario.Meses:
                    if (_anioVisualizado > MinDate.Year)
                        _anioVisualizado--;
                    break;
                case VistaCalendario.Anios:
                    _anioInicioBloque = Math.Max(MinDate.Year, _anioInicioBloque - 16);
                    break;
            }
            RenderizarVistaActual();
        }

        private void BtnSiguiente_Click(object sender, RoutedEventArgs e)
        {
            int anioMax = FechaMaximaEfectiva?.Year ?? 2100;

            switch (_vistaActual)
            {
                case VistaCalendario.Dias:
                    var mesSig = new DateTime(_anioVisualizado, _mesVisualizado, 1).AddMonths(1);
                    if (mesSig.Year <= anioMax)
                    {
                        _anioVisualizado = mesSig.Year;
                        _mesVisualizado = mesSig.Month;
                    }
                    break;
                case VistaCalendario.Meses:
                    if (_anioVisualizado < anioMax)
                        _anioVisualizado++;
                    break;
                case VistaCalendario.Anios:
                    if (_anioInicioBloque + 16 <= anioMax)
                        _anioInicioBloque += 16;
                    break;
            }
            RenderizarVistaActual();
        }

        private void BtnHoy_Click(object sender, RoutedEventArgs e)
        {
            if (EstaDentroDeRango(DateTime.Today))
            {
                SelectedDate = DateTime.Today;
                popupCalendario.IsOpen = false;
            }
        }

        private void BtnLimpiar_Click(object sender, RoutedEventArgs e)
        {
            _actualizandoTexto = true;
            txtFecha.Text = string.Empty;
            _actualizandoTexto = false;

            SelectedDate = null;
            popupCalendario.IsOpen = false;
        }

        // --- RENDERIZADO DE LAS 3 VISTAS ---

        private void RenderizarVistaActual()
        {
            vistaDias.Visibility = _vistaActual == VistaCalendario.Dias ? Visibility.Visible : Visibility.Collapsed;
            vistaMeses.Visibility = _vistaActual == VistaCalendario.Meses ? Visibility.Visible : Visibility.Collapsed;
            vistaAnios.Visibility = _vistaActual == VistaCalendario.Anios ? Visibility.Visible : Visibility.Collapsed;

            int anioMax = FechaMaximaEfectiva?.Year ?? 2100;

            switch (_vistaActual)
            {
                case VistaCalendario.Dias:
                    btnMesHeader.Visibility = Visibility.Visible;
                    btnMesHeader.Content = MesesCompletos[_mesVisualizado - 1];
                    btnAnioHeader.Content = _anioVisualizado.ToString();
                    btnAnterior.IsEnabled = !(_anioVisualizado == MinDate.Year && _mesVisualizado == 1);
                    btnSiguiente.IsEnabled = !(_anioVisualizado == anioMax && _mesVisualizado == 12);
                    ConstruirGrillaDias();
                    break;

                case VistaCalendario.Meses:
                    btnMesHeader.Visibility = Visibility.Collapsed;
                    btnAnioHeader.Content = _anioVisualizado.ToString();
                    btnAnterior.IsEnabled = _anioVisualizado > MinDate.Year;
                    btnSiguiente.IsEnabled = _anioVisualizado < anioMax;
                    ConstruirGrillaMeses();
                    break;

                case VistaCalendario.Anios:
                    btnMesHeader.Visibility = Visibility.Collapsed;
                    int anioFin = Math.Min(_anioInicioBloque + 15, anioMax);
                    btnAnioHeader.Content = $"{_anioInicioBloque} – {anioFin}";
                    btnAnterior.IsEnabled = _anioInicioBloque > MinDate.Year;
                    btnSiguiente.IsEnabled = _anioInicioBloque + 16 <= anioMax;
                    ConstruirGrillaAnios();
                    break;
            }
        }

        private void ConstruirGrillaDias()
        {
            gridDias.Children.Clear();
            var estiloCelda = (Style)Resources["CalendarCellButtonStyle"];

            var primerDiaMes = new DateTime(_anioVisualizado, _mesVisualizado, 1);
            int offsetLunes = ((int)primerDiaMes.DayOfWeek + 6) % 7;
            var fechaCursor = primerDiaMes.AddDays(-offsetLunes);

            for (int i = 0; i < 42; i++)
            {
                var fechaCelda = fechaCursor.AddDays(i);
                var btn = new Button
                {
                    Content = fechaCelda.Day.ToString(),
                    Style = estiloCelda,
                    IsEnabled = EstaDentroDeRango(fechaCelda)
                };

                if (SelectedDate.HasValue && fechaCelda.Date == SelectedDate.Value.Date)
                    btn.Tag = "Selected";
                else if (fechaCelda.Date == DateTime.Today)
                    btn.Tag = "Today";
                else if (fechaCelda.Month != _mesVisualizado)
                    btn.Tag = "Muted";

                btn.Click += (_, _) =>
                {
                    SelectedDate = fechaCelda;
                    popupCalendario.IsOpen = false;
                };

                gridDias.Children.Add(btn);
            }
        }

        private void ConstruirGrillaMeses()
        {
            vistaMeses.Children.Clear();
            var estiloCelda = (Style)Resources["CalendarCellButtonStyle"];
            var fechaMax = FechaMaximaEfectiva;

            for (int mes = 1; mes <= 12; mes++)
            {
                int mesCapturado = mes;
                var primerDia = new DateTime(_anioVisualizado, mes, 1);
                var ultimoDia = primerDia.AddMonths(1).AddDays(-1);
                bool habilitado = ultimoDia >= MinDate && (!fechaMax.HasValue || primerDia <= fechaMax.Value);

                var btn = new Button
                {
                    Content = MesesCortos[mes - 1],
                    Style = estiloCelda,
                    IsEnabled = habilitado
                };

                if (SelectedDate.HasValue && SelectedDate.Value.Year == _anioVisualizado && SelectedDate.Value.Month == mes)
                    btn.Tag = "Selected";
                else if (DateTime.Today.Year == _anioVisualizado && DateTime.Today.Month == mes)
                    btn.Tag = "Today";

                btn.Click += (_, _) =>
                {
                    _mesVisualizado = mesCapturado;
                    _vistaActual = VistaCalendario.Dias;
                    RenderizarVistaActual();
                };

                vistaMeses.Children.Add(btn);
            }
        }

        private void ConstruirGrillaAnios()
        {
            vistaAnios.Children.Clear();
            var estiloCelda = (Style)Resources["CalendarCellButtonStyle"];
            int anioMax = FechaMaximaEfectiva?.Year ?? 2100;

            for (int i = 0; i < 16; i++)
            {
                int anio = _anioInicioBloque + i;
                if (anio > anioMax) break;

                int anioCapturado = anio;
                var btn = new Button
                {
                    Content = anio.ToString(),
                    Style = estiloCelda,
                    IsEnabled = anio >= MinDate.Year && anio <= anioMax
                };

                if (SelectedDate.HasValue && SelectedDate.Value.Year == anio)
                    btn.Tag = "Selected";
                else if (DateTime.Today.Year == anio)
                    btn.Tag = "Today";

                btn.Click += (_, _) =>
                {
                    _anioVisualizado = anioCapturado;
                    _vistaActual = VistaCalendario.Meses;
                    RenderizarVistaActual();
                };

                vistaAnios.Children.Add(btn);
            }
        }

        private void CalcularBloqueAnios(int anioReferencia)
        {
            int anioMax = FechaMaximaEfectiva?.Year ?? DateTime.Today.Year;
            int offsetDesdeMax = Math.Max(0, anioMax - anioReferencia);
            int pagina = offsetDesdeMax / 16;
            _anioInicioBloque = Math.Max(MinDate.Year, anioMax - ((pagina + 1) * 16) + 1);
        }

        private bool EstaDentroDeRango(DateTime fecha)
        {
            var fechaMax = FechaMaximaEfectiva;
            return fecha.Date >= MinDate.Date && (!fechaMax.HasValue || fecha.Date <= fechaMax.Value.Date);
        }

        // --- ESCRITURA DIRECTA CON FORMATO AUTOMÁTICO DD/MM/AAAA ---

        private void TxtFecha_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private void TxtFecha_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space)
                e.Handled = true;
            else if (e.Key == Key.Escape && popupCalendario.IsOpen)
                popupCalendario.IsOpen = false;
        }

        private void TxtFecha_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_actualizandoTexto) return;
            _actualizandoTexto = true;

            try
            {
                int caretOriginal = txtFecha.CaretIndex;
                string textoOriginal = txtFecha.Text;
                int digitosAntesDelCursor = textoOriginal.Take(caretOriginal).Count(char.IsDigit);
                string digitos = new string(textoOriginal.Where(char.IsDigit).Take(8).ToArray());

                string formateado = digitos.Length switch
                {
                    <= 2 => digitos,
                    <= 4 => $"{digitos[..2]}/{digitos[2..]}",
                    _ => $"{digitos[..2]}/{digitos[2..4]}/{digitos[4..]}"
                };

                if (txtFecha.Text != formateado)
                {
                    txtFecha.Text = formateado;

                    int nuevoCaret = 0;
                    int contados = 0;
                    while (nuevoCaret < formateado.Length && contados < digitosAntesDelCursor)
                    {
                        if (char.IsDigit(formateado[nuevoCaret]))
                            contados++;
                        nuevoCaret++;
                    }
                    txtFecha.CaretIndex = nuevoCaret;
                }

                if (formateado.Length == 10 &&
                    DateTime.TryParseExact(formateado, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fechaValida) &&
                    EstaDentroDeRango(fechaValida))
                {
                    SelectedDate = fechaValida;
                }
                else
                {
                    SelectedDate = null;
                }
            }
            finally
            {
                _actualizandoTexto = false;
            }
        }
    }
}