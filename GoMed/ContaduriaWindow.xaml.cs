using GoMed.Models;
using GoMed.Utils;
using Microsoft.EntityFrameworkCore;
using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GoMed
{
    public partial class ContaduriaWindow : UserControl
    {
        private static readonly CultureInfo CulturaEsAr = new("es-AR");
        private readonly int _medicoId;

        public ContaduriaWindow()
        {
            InitializeComponent();
            _medicoId = SesionUsuario.MedicoID;

            var inicioMes = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dpDesde.SelectedDate = inicioMes;
            dpHasta.SelectedDate = inicioMes.AddMonths(1).AddDays(-1);

            MarcarPeriodoActivo(btnMes);
            CargarResumen();
        }

        private void MarcarPeriodoActivo(Button? botonActivo)
        {
            var botones = new[] { btnHoy, btnSemana, btnMes, btnAnio };
            var estiloActivo = (Style)FindResource("AccentButtonStyle");
            var estiloNormal = (Style)FindResource("CancelButtonStyle");

            foreach (var btn in botones)
            {
                if (btn != null)
                {
                    btn.Style = (btn == botonActivo) ? estiloActivo : estiloNormal;
                }
            }
        }

        private void CargarResumen()
        {
            var desde = (dpDesde.SelectedDate ?? DateTime.Today).Date;
            var hastaExclusivo = (dpHasta.SelectedDate ?? DateTime.Today).Date.AddDays(1);

            using var context = new GoMed.Data.AppContext();

            // Traemos primero a memoria para evitar error de Sum(decimal) en SQLite
            var citas = context.Citas
                .Include(c => c.Paciente)
                .Where(c => c.MedicoID == _medicoId
                         && c.Estado != EstadoCita.Cancelada
                         && c.FechaHora >= desde
                         && c.FechaHora < hastaExclusivo)
                .OrderByDescending(c => c.FechaHora)
                .ToList();

            var cobradas = citas.Where(c => c.Pagada).ToList();
            var pendientes = citas.Where(c => !c.Pagada).ToList();

            decimal totalCobrado = cobradas.Sum(c => c.Valor);
            decimal totalPendiente = pendientes.Sum(c => c.Valor);
            decimal promedio = cobradas.Count > 0 ? totalCobrado / cobradas.Count : 0;

            lblTotalCobrado.Text = totalCobrado.ToString("C0", CulturaEsAr);
            lblCantCobradas.Text = $"{cobradas.Count} citas cobradas";

            lblTotalPendiente.Text = totalPendiente.ToString("C0", CulturaEsAr);
            lblCantPendientes.Text = $"{pendientes.Count} citas pendientes";

            lblTotalCitas.Text = citas.Count.ToString();
            lblCitasAtendidas.Text = $"{citas.Count(c => c.Estado == EstadoCita.Atendida)} atendidas";

            lblTicketPromedio.Text = promedio.ToString("C0", CulturaEsAr);

            // Desglose por método de pago
            icMetodosPago.ItemsSource = cobradas
                .GroupBy(c => string.IsNullOrWhiteSpace(c.MetodoPago) ? "Sin especificar" : c.MetodoPago)
                .Select(g => new
                {
                    Metodo = g.Key,
                    TotalTexto = g.Sum(x => x.Valor).ToString("C0", CulturaEsAr)
                })
                .OrderByDescending(x => x.Metodo)
                .ToList();

            // Tabla de movimientos
            dgMovimientos.ItemsSource = citas.Select(c => new
            {
                c.CitaID,
                FechaTexto = c.FechaHora.ToString("dd/MM/yyyy HH:mm"),
                Paciente = $"{c.Paciente.Nombre} {c.Paciente.Apellido}",
                Motivo = string.IsNullOrWhiteSpace(c.Motivo) ? "Consulta" : c.Motivo,
                EstadoCita = c.Estado.ToString(),
                MetodoPago = c.Pagada ? (c.MetodoPago ?? "Efectivo") : "-",
                ValorTexto = c.Valor.ToString("C0", CulturaEsAr),
                EstadoPago = c.Pagada ? "Cobrada" : "Pendiente",
                TextoAccion = c.Pagada ? "Desmarcar" : "Cobrar",
                ColorAccion = c.Pagada
                    ? new SolidColorBrush(Color.FromRgb(108, 117, 125))
                    : new SolidColorBrush(Color.FromRgb(40, 167, 69))
            }).ToList();
        }

        private void BtnTogglePago_Click(object sender, RoutedEventArgs e)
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
            CargarResumen();
        }

        private void BtnHoy_Click(object sender, RoutedEventArgs e)
        {
            dpDesde.SelectedDate = DateTime.Today;
            dpHasta.SelectedDate = DateTime.Today;
            MarcarPeriodoActivo(btnHoy);
            CargarResumen();
        }

        private void BtnSemana_Click(object sender, RoutedEventArgs e)
        {
            int diff = ((int)DateTime.Today.DayOfWeek + 6) % 7;
            var lunes = DateTime.Today.AddDays(-diff);
            dpDesde.SelectedDate = lunes;
            dpHasta.SelectedDate = lunes.AddDays(6);
            MarcarPeriodoActivo(btnSemana);
            CargarResumen();
        }

        private void BtnMes_Click(object sender, RoutedEventArgs e)
        {
            var inicioMes = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dpDesde.SelectedDate = inicioMes;
            dpHasta.SelectedDate = inicioMes.AddMonths(1).AddDays(-1);
            MarcarPeriodoActivo(btnMes);
            CargarResumen();
        }

        private void BtnAnio_Click(object sender, RoutedEventArgs e)
        {
            dpDesde.SelectedDate = new DateTime(DateTime.Today.Year, 1, 1);
            dpHasta.SelectedDate = new DateTime(DateTime.Today.Year, 12, 31);
            MarcarPeriodoActivo(btnAnio);
            CargarResumen();
        }

        private void BtnFiltrar_Click(object sender, RoutedEventArgs e)
        {
            MarcarPeriodoActivo(null);
            CargarResumen();
        }
    }
}