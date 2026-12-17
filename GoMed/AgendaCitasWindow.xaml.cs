using GoMed.Models;
using GoMed.Utils;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GoMed
{
    public partial class AgendaCitasWindow : UserControl
    {
        private static readonly CultureInfo CulturaEsAr = new("es-AR");
        private static readonly string[] MetodosPago =
            { "Efectivo", "Transferencia", "Débito", "Crédito", "Obra Social" };

        private int _medicoId;
        private DateTime _mesVisualizado;
        private DateTime _fechaSeleccionada = DateTime.Today;
        private int _citaEditandoId = 0;
        private decimal _valorConsultaDefecto = 0;

        private class CitaDiaItem
        {
            public int CitaID { get; set; }
            public string HoraTexto { get; set; } = "";
            public string DuracionTexto { get; set; } = "";
            public string PacienteNombre { get; set; } = "";
            public string MotivoTexto { get; set; } = "";
            public string EstadoTexto { get; set; } = "";
            public Brush EstadoColor { get; set; } = Brushes.Gray;
            public string PagoTexto { get; set; } = "";
            public Brush PagoColor { get; set; } = Brushes.Gray;
        }

        public AgendaCitasWindow()
        {
            InitializeComponent();
            _medicoId = SesionUsuario.MedicoID;
            _mesVisualizado = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            InicializarCombos();
            CargarValorDefectoMedico();
            RefrescarTodo();
        }

        private void InicializarCombos()
        {
            cmbEstadoCita.ItemsSource = Enum.GetValues(typeof(EstadoCita));
            cmbMetodoPago.ItemsSource = MetodosPago;

            var horarios = new List<string>();
            for (int h = 7; h <= 21; h++)
            {
                horarios.Add($"{h:00}:00");
                horarios.Add($"{h:00}:30");
            }
            cmbHoraCita.ItemsSource = horarios;

            using var context = new GoMed.Data.AppContext();
            cmbPacienteCita.ItemsSource = context.Pacientes
                .Where(p => p.MedicoID == _medicoId)
                .OrderBy(p => p.Nombre).ThenBy(p => p.Apellido)
                .ToList();
        }

        private void CargarValorDefectoMedico()
        {
            using var context = new GoMed.Data.AppContext();
            var medico = context.Medicos.FirstOrDefault(m => m.MedicoID == _medicoId);
            if (medico != null)
                _valorConsultaDefecto = medico.ValorConsultaDefecto;
        }

        public void RefrescarTodo()
        {
            RenderizarCalendario();
            CargarCitasDelDia();
        }

        #region CALENDARIO MENSUAL

        private void RenderizarCalendario()
        {
            string mesTexto = _mesVisualizado.ToString("MMMM yyyy", CulturaEsAr);
            lblMesAnio.Text = char.ToUpper(mesTexto[0]) + mesTexto[1..];

            var inicioMes = _mesVisualizado;
            var finMes = inicioMes.AddMonths(1);

            Dictionary<DateTime, int> conteoPorDia;
            using (var context = new GoMed.Data.AppContext())
            {
                conteoPorDia = context.Citas
                    .Where(c => c.MedicoID == _medicoId
                             && c.Estado != EstadoCita.Cancelada
                             && c.FechaHora >= inicioMes.AddDays(-7)
                             && c.FechaHora < finMes.AddDays(14))
                    .Select(c => c.FechaHora)
                    .ToList()
                    .GroupBy(f => f.Date)
                    .ToDictionary(g => g.Key, g => g.Count());
            }

            gridCalendario.Children.Clear();
            var estiloDia = (Style)Resources["CalendarDayBtnStyle"];
            var azul = (Brush)FindResource("PrimaryBlueBrush");

            int offsetLunes = ((int)inicioMes.DayOfWeek + 6) % 7;
            var cursor = inicioMes.AddDays(-offsetLunes);

            for (int i = 0; i < 42; i++)
            {
                var fechaCelda = cursor.AddDays(i);
                bool tieneCitas = conteoPorDia.TryGetValue(fechaCelda.Date, out int cant) && cant > 0;
                bool esSeleccionada = fechaCelda.Date == _fechaSeleccionada.Date;

                var contenido = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                contenido.Children.Add(new TextBlock
                {
                    Text = fechaCelda.Day.ToString(),
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                if (tieneCitas)
                {
                    contenido.Children.Add(new Ellipse
                    {
                        Width = 5,
                        Height = 5,
                        Margin = new Thickness(0, 3, 0, 0),
                        Fill = esSeleccionada ? Brushes.White : azul,
                        HorizontalAlignment = HorizontalAlignment.Center
                    });
                }

                var btn = new Button
                {
                    Content = contenido,
                    Style = estiloDia,
                    ToolTip = tieneCitas ? $"{cant} cita(s)" : null
                };

                if (esSeleccionada) btn.Tag = "Selected";
                else if (fechaCelda.Date == DateTime.Today) btn.Tag = "Today";
                else if (fechaCelda.Month != _mesVisualizado.Month) btn.Tag = "Muted";

                btn.Click += (_, _) =>
                {
                    _fechaSeleccionada = fechaCelda;
                    if (fechaCelda.Month != _mesVisualizado.Month)
                        _mesVisualizado = new DateTime(fechaCelda.Year, fechaCelda.Month, 1);
                    RefrescarTodo();
                };

                gridCalendario.Children.Add(btn);
            }
        }

        private void BtnMesAnterior_Click(object sender, RoutedEventArgs e)
        {
            _mesVisualizado = _mesVisualizado.AddMonths(-1);
            RenderizarCalendario();
        }

        private void BtnMesSiguiente_Click(object sender, RoutedEventArgs e)
        {
            _mesVisualizado = _mesVisualizado.AddMonths(1);
            RenderizarCalendario();
        }

        private void BtnIrAHoy_Click(object sender, RoutedEventArgs e)
        {
            _fechaSeleccionada = DateTime.Today;
            _mesVisualizado = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            RefrescarTodo();
        }

        #endregion

        #region AGENDA DEL DÍA Y ACCIONES

        private void CargarCitasDelDia()
        {
            string fechaLarga = _fechaSeleccionada.ToString("dddd d 'de' MMMM", CulturaEsAr);
            lblFechaSeleccionada.Text = char.ToUpper(fechaLarga[0]) + fechaLarga[1..];

            var inicio = _fechaSeleccionada.Date;
            var fin = inicio.AddDays(1);

            List<Cita> citas;
            using (var context = new GoMed.Data.AppContext())
            {
                citas = context.Citas
                    .Include(c => c.Paciente)
                    .Where(c => c.MedicoID == _medicoId && c.FechaHora >= inicio && c.FechaHora < fin)
                    .OrderBy(c => c.FechaHora)
                    .ToList();
            }

            lblSubtituloDia.Text = citas.Count == 1 ? "1 cita programada" : $"{citas.Count} citas programadas";
            lblResumenTurnos.Text = citas.Count(c => c.Estado != EstadoCita.Cancelada).ToString();
            decimal cobradoHoy = citas.Where(c => c.Pagada && c.Estado != EstadoCita.Cancelada).Sum(c => c.Valor);
            lblResumenCobrado.Text = cobradoHoy.ToString("C0", CulturaEsAr);

            var items = citas.Select(c => new CitaDiaItem
            {
                CitaID = c.CitaID,
                HoraTexto = c.FechaHora.ToString("HH:mm"),
                DuracionTexto = $"{c.DuracionMinutos} min",
                PacienteNombre = $"{c.Paciente.Nombre} {c.Paciente.Apellido}",
                MotivoTexto = string.IsNullOrWhiteSpace(c.Motivo) ? "Consulta programada" : c.Motivo,
                EstadoTexto = c.Estado.ToString(),
                EstadoColor = ObtenerColorEstado(c.Estado),
                PagoTexto = c.Pagada
                    ? $"Pagada • {c.Valor.ToString("C0", CulturaEsAr)}"
                    : $"Pendiente • {c.Valor.ToString("C0", CulturaEsAr)}",
                PagoColor = c.Pagada
                    ? new SolidColorBrush(Color.FromRgb(40, 167, 69))
                    : new SolidColorBrush(Color.FromRgb(108, 117, 125))
            }).ToList();

            icCitasDia.ItemsSource = items;
            panelSinCitas.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private static Brush ObtenerColorEstado(EstadoCita estado) => estado switch
        {
            EstadoCita.Confirmada => new SolidColorBrush(Color.FromRgb(0, 123, 255)),
            EstadoCita.Atendida => new SolidColorBrush(Color.FromRgb(40, 167, 69)),
            EstadoCita.Cancelada => new SolidColorBrush(Color.FromRgb(220, 53, 69)),
            EstadoCita.Ausente => new SolidColorBrush(Color.FromRgb(255, 152, 0)),
            _ => new SolidColorBrush(Color.FromRgb(100, 116, 139))
        };

        private void BtnAtenderCita_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not int citaId) return;

            using var context = new GoMed.Data.AppContext();

            // Si la cita ya tiene una consulta registrada, abrimos directamente su detalle
            var consultaExistente = context.Consultas
                .FirstOrDefault(c => c.CitaID == citaId);

            if (consultaExistente != null)
            {
                MainWindow.Instance?.NavegarADetalleConsulta(consultaExistente.ConsultaID);
                return;
            }

            MainWindow.Instance?.NavegarAAtenderCita(citaId);
        }

        private void BtnCobrarRapido_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not int citaId) return;

            using var context = new GoMed.Data.AppContext();
            var cita = context.Citas.Find(citaId);
            if (cita == null) return;

            cita.Pagada = !cita.Pagada;
            cita.FechaPago = cita.Pagada ? DateTime.Now : null;
            if (cita.Pagada && string.IsNullOrWhiteSpace(cita.MetodoPago))
                cita.MetodoPago = "Efectivo";

            context.SaveChanges();
            RefrescarTodo();
        }

        private void BtnEliminarCita_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not int citaId) return;

            var resp = MessageBox.Show("¿Deseás eliminar esta cita de la agenda?",
                "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (resp != MessageBoxResult.Yes) return;

            using var context = new GoMed.Data.AppContext();
            var cita = context.Citas.Find(citaId);
            if (cita != null)
            {
                context.Citas.Remove(cita);
                context.SaveChanges();
            }
            RefrescarTodo();
        }

        #endregion

        #region MODAL CREAR / EDITAR CITA

        private void BtnNuevaCita_Click(object sender, RoutedEventArgs e)
        {
            _citaEditandoId = 0;
            lblTituloModal.Text = "Nueva Cita";
            cmbPacienteCita.SelectedItem = null;
            cmbPacienteCita.Text = "";
            dpFechaCita.SelectedDate = _fechaSeleccionada;
            cmbHoraCita.Text = "09:00";
            txtDuracion.Text = "30";
            txtMotivoCita.Text = "";
            cmbEstadoCita.SelectedItem = EstadoCita.Pendiente;
            txtValorCita.Text = _valorConsultaDefecto.ToString("0.##");
            chkPagada.IsChecked = false;
            cmbMetodoPago.SelectedIndex = 0;
            cmbMetodoPago.IsEnabled = false;
            txtNotasCita.Text = "";

            OverlayCita.Visibility = Visibility.Visible;
        }

        private void BtnEditarCita_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not int citaId) return;

            using var context = new GoMed.Data.AppContext();
            var cita = context.Citas.Find(citaId);
            if (cita == null) return;

            _citaEditandoId = cita.CitaID;
            lblTituloModal.Text = "Editar Cita";
            cmbPacienteCita.SelectedValue = cita.PacienteID;
            dpFechaCita.SelectedDate = cita.FechaHora.Date;
            cmbHoraCita.Text = cita.FechaHora.ToString("HH:mm");
            txtDuracion.Text = cita.DuracionMinutos.ToString();
            txtMotivoCita.Text = cita.Motivo ?? "";
            cmbEstadoCita.SelectedItem = cita.Estado;
            txtValorCita.Text = cita.Valor.ToString("0.##");
            chkPagada.IsChecked = cita.Pagada;
            cmbMetodoPago.SelectedItem = cita.MetodoPago ?? "Efectivo";
            cmbMetodoPago.IsEnabled = cita.Pagada;
            txtNotasCita.Text = cita.Notas ?? "";

            OverlayCita.Visibility = Visibility.Visible;
        }

        private void ChkPagada_Changed(object sender, RoutedEventArgs e)
        {
            if (cmbMetodoPago != null)
                cmbMetodoPago.IsEnabled = chkPagada.IsChecked == true;
        }

        private void BtnCerrarModal_Click(object sender, RoutedEventArgs e)
        {
            OverlayCita.Visibility = Visibility.Collapsed;
        }

        private void BtnGuardarCita_Click(object sender, RoutedEventArgs e)
        {
            if (cmbPacienteCita.SelectedValue == null)
            {
                MessageBox.Show("Seleccioná un paciente.", "Datos incompletos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (dpFechaCita.SelectedDate == null)
            {
                MessageBox.Show("Ingresá una fecha válida.", "Datos incompletos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!TimeSpan.TryParseExact(cmbHoraCita.Text.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var hora))
            {
                MessageBox.Show("Ingresá la hora en formato HH:mm (ej. 14:30).", "Hora inválida", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int duracion = int.TryParse(txtDuracion.Text.Trim(), out int d) && d > 0 ? d : 30;
            decimal valor = decimal.TryParse(txtValorCita.Text.Trim().Replace(",", "."),
                NumberStyles.Any, CultureInfo.InvariantCulture, out decimal v) && v >= 0 ? v : 0;

            DateTime fechaHora = dpFechaCita.SelectedDate.Value.Date.Add(hora);
            DateTime fechaFin = fechaHora.AddMinutes(duracion);

            using var context = new GoMed.Data.AppContext();

            // Advertencia de superposición horaria
            var citasMismoDia = context.Citas
                .Where(c => c.MedicoID == _medicoId
                         && c.CitaID != _citaEditandoId
                         && c.Estado != EstadoCita.Cancelada
                         && c.FechaHora >= fechaHora.Date
                         && c.FechaHora < fechaHora.Date.AddDays(1))
                .ToList();

            bool haySolapamiento = citasMismoDia.Any(c =>
                fechaHora < c.FechaHora.AddMinutes(c.DuracionMinutos) &&
                fechaFin > c.FechaHora);

            if (haySolapamiento)
            {
                var confirmar = MessageBox.Show(
                    "Ya existe otra cita en esa franja horaria. ¿Querés agendarla de todos modos?",
                    "Superposición de horario", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (confirmar != MessageBoxResult.Yes) return;
            }

            Cita cita;
            if (_citaEditandoId == 0)
            {
                cita = new Cita { MedicoID = _medicoId };
                context.Citas.Add(cita);
            }
            else
            {
                cita = context.Citas.Find(_citaEditandoId)!;
            }

            cita.PacienteID = (int)cmbPacienteCita.SelectedValue;
            cita.FechaHora = fechaHora;
            cita.DuracionMinutos = duracion;
            cita.Motivo = string.IsNullOrWhiteSpace(txtMotivoCita.Text) ? null : txtMotivoCita.Text.Trim();
            cita.Estado = cmbEstadoCita.SelectedItem is EstadoCita est ? est : EstadoCita.Pendiente;
            cita.Valor = valor;
            cita.Pagada = chkPagada.IsChecked == true;
            cita.MetodoPago = cita.Pagada ? (cmbMetodoPago.SelectedItem?.ToString() ?? "Efectivo") : null;
            cita.FechaPago = cita.Pagada ? (cita.FechaPago ?? DateTime.Now) : null;
            cita.Notas = string.IsNullOrWhiteSpace(txtNotasCita.Text) ? null : txtNotasCita.Text.Trim();

            context.SaveChanges();

            _fechaSeleccionada = fechaHora.Date;
            _mesVisualizado = new DateTime(_fechaSeleccionada.Year, _fechaSeleccionada.Month, 1);
            OverlayCita.Visibility = Visibility.Collapsed;
            RefrescarTodo();
        }

        #endregion
    }
}