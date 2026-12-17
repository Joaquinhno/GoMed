using GoMed.Utils;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GoMed
{
    public partial class VerConsultasWindow : UserControl
    {
        private const double AlturaCabecera = 46;
        private const double AlturaFilaIdeal = 52;

        private class ConsultaItem
        {
            public int ConsultaID { get; set; }
            public DateTime Fecha { get; set; }
            public string PacienteNombre { get; set; } = string.Empty;
            public string PacienteDni { get; set; } = string.Empty;
            public string Motivo { get; set; } = string.Empty;
            public string Diagnostico { get; set; } = string.Empty;
            public bool TieneFotos { get; set; }
        }

        private List<ConsultaItem> _todasLasConsultas = new();
        private List<ConsultaItem> _consultasFiltradas = new();
        private int _registrosPorPagina = 7;
        private int _paginaActual = 1;
        private int _totalPaginas = 1;
        private string _columnaOrden = "Fecha";
        private ListSortDirection _direccionOrden = ListSortDirection.Descending;

        public VerConsultasWindow()
        {
            InitializeComponent();
            CargarDesdeBase();
        }

        public void RefrescarDatos()
        {
            CargarDesdeBase();
        }

        private void CargarDesdeBase()
        {
            try
            {
                using var context = new GoMed.Data.AppContext();
                int idMedico = SesionUsuario.MedicoID;

                _todasLasConsultas = context.Consultas
                    .Include(c => c.Paciente)
                    .Where(c => c.MedicoID == idMedico)
                    .Select(c => new ConsultaItem
                    {
                        ConsultaID = c.ConsultaID,
                        Fecha = c.Fecha,
                        PacienteNombre = (c.Paciente.Nombre ?? "") + " " + (c.Paciente.Apellido ?? ""),
                        PacienteDni = c.Paciente.Dni ?? "",
                        Motivo = c.MotivoConsulta ?? "",
                        Diagnostico = c.Diagnostico ?? "",
                        TieneFotos = c.Fotos.Any()
                    })
                    .ToList();

                AplicarFiltrosYPaginacion(reiniciarPagina: false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar el historial de consultas: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgConsultas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!e.HeightChanged || dgConsultas.ActualHeight <= AlturaCabecera + 20)
                return;

            double alturaDisponible = dgConsultas.ActualHeight - AlturaCabecera - 1;
            int filasQueCaben = Math.Max(1, (int)Math.Round(alturaDisponible / AlturaFilaIdeal));

            // Reparte el alto libre exacto entre las filas de la página para eliminar el espacio inferior
            dgConsultas.RowHeight = alturaDisponible / filasQueCaben;

            if (filasQueCaben != _registrosPorPagina)
            {
                int primerIndiceVisible = (_paginaActual - 1) * _registrosPorPagina;
                _registrosPorPagina = filasQueCaben;
                _paginaActual = (primerIndiceVisible / _registrosPorPagina) + 1;
                ActualizarPaginaActual();
            }
        }

        private void AplicarFiltrosYPaginacion(bool reiniciarPagina = true)
        {
            if (dgConsultas == null) return;

            IEnumerable<ConsultaItem> consulta = _todasLasConsultas;

            // 1. Filtro de texto (Paciente, DNI, Motivo o Diagnóstico)
            string texto = txtBusqueda?.Text?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(texto))
            {
                consulta = consulta.Where(c =>
                    c.PacienteNombre.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    c.PacienteDni.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    c.Motivo.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    c.Diagnostico.Contains(texto, StringComparison.OrdinalIgnoreCase));
            }

            // 2. Filtro del desplegable lateral
            string filtroSeleccionado = (cmbFiltro?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Todas";
            DateTime hoy = DateTime.Today;

            consulta = filtroSeleccionado switch
            {
                "Últimos 7 días" => consulta.Where(c => c.Fecha.Date >= hoy.AddDays(-7)),
                "Este mes" => consulta.Where(c => c.Fecha.Year == hoy.Year && c.Fecha.Month == hoy.Month),
                "Este año" => consulta.Where(c => c.Fecha.Year == hoy.Year),
                "Con fotos" => consulta.Where(c => c.TieneFotos),
                _ => consulta
            };

            // 3. Ordenamiento sobre el conjunto completo filtrado
            consulta = (_columnaOrden, _direccionOrden) switch
            {
                ("PacienteNombre", ListSortDirection.Ascending) => consulta.OrderBy(c => c.PacienteNombre).ThenByDescending(c => c.Fecha),
                ("PacienteNombre", ListSortDirection.Descending) => consulta.OrderByDescending(c => c.PacienteNombre).ThenByDescending(c => c.Fecha),
                ("Motivo", ListSortDirection.Ascending) => consulta.OrderBy(c => c.Motivo),
                ("Motivo", ListSortDirection.Descending) => consulta.OrderByDescending(c => c.Motivo),
                ("Diagnostico", ListSortDirection.Ascending) => consulta.OrderBy(c => c.Diagnostico),
                ("Diagnostico", ListSortDirection.Descending) => consulta.OrderByDescending(c => c.Diagnostico),
                ("Fecha", ListSortDirection.Ascending) => consulta.OrderBy(c => c.Fecha).ThenBy(c => c.ConsultaID),
                _ => consulta.OrderByDescending(c => c.Fecha).ThenByDescending(c => c.ConsultaID)
            };

            _consultasFiltradas = consulta.ToList();

            if (reiniciarPagina)
                _paginaActual = 1;

            ActualizarPaginaActual();
        }

        private void ActualizarPaginaActual()
        {
            int total = _consultasFiltradas.Count;
            _totalPaginas = Math.Max(1, (int)Math.Ceiling(total / (double)_registrosPorPagina));

            if (_paginaActual > _totalPaginas) _paginaActual = _totalPaginas;
            if (_paginaActual < 1) _paginaActual = 1;

            var pagina = _consultasFiltradas
                .Skip((_paginaActual - 1) * _registrosPorPagina)
                .Take(_registrosPorPagina)
                .ToList();

            dgConsultas.ItemsSource = pagina;
            panelSinResultados.Visibility = total == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (total == 0)
            {
                lblContadorPaginacion.Text = "Mostrando 0 de 0 consultas";
            }
            else
            {
                int desde = ((_paginaActual - 1) * _registrosPorPagina) + 1;
                int hasta = Math.Min(_paginaActual * _registrosPorPagina, total);
                string etiqueta = total == 1 ? "consulta" : "consultas";
                lblContadorPaginacion.Text = $"Mostrando {desde} a {hasta} de {total} {etiqueta}";
            }

            btnPaginaAnterior.IsEnabled = _paginaActual > 1;
            btnPaginaSiguiente.IsEnabled = _paginaActual < _totalPaginas;

            RenderizarBotonesPaginas(_totalPaginas);
        }

        private void RenderizarBotonesPaginas(int totalPaginas)
        {
            pnlNumerosPagina.Children.Clear();
            var estiloNormal = (Style)Resources["PaginationButtonStyle"];
            var estiloActivo = (Style)Resources["PaginationButtonActiveStyle"];

            int inicio = Math.Max(1, _paginaActual - 2);
            int fin = Math.Min(totalPaginas, inicio + 4);
            inicio = Math.Max(1, fin - 4);

            for (int num = inicio; num <= fin; num++)
            {
                int paginaCapturada = num;
                var btn = new Button
                {
                    Content = num.ToString(),
                    Style = num == _paginaActual ? estiloActivo : estiloNormal
                };
                btn.Click += (_, _) =>
                {
                    _paginaActual = paginaCapturada;
                    ActualizarPaginaActual();
                };
                pnlNumerosPagina.Children.Add(btn);
            }
        }

        #region EVENTOS DE BÚSQUEDA, FILTRO, ORDEN Y PAGINACIÓN

        private void TxtBusqueda_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (btnLimpiarBusqueda != null)
            {
                btnLimpiarBusqueda.Visibility = string.IsNullOrEmpty(txtBusqueda.Text)
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
            AplicarFiltrosYPaginacion(reiniciarPagina: true);
        }

        private void BtnLimpiarBusqueda_Click(object sender, RoutedEventArgs e)
        {
            txtBusqueda.Clear();
            txtBusqueda.Focus();
        }

        private void CmbFiltro_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            AplicarFiltrosYPaginacion(reiniciarPagina: true);
        }

        private void DgConsultas_Sorting(object sender, DataGridSortingEventArgs e)
        {
            e.Handled = true;
            string nuevaColumna = e.Column.SortMemberPath;

            if (_columnaOrden == nuevaColumna)
            {
                _direccionOrden = _direccionOrden == ListSortDirection.Ascending
                    ? ListSortDirection.Descending
                    : ListSortDirection.Ascending;
            }
            else
            {
                _columnaOrden = nuevaColumna;
                _direccionOrden = nuevaColumna == "Fecha"
                    ? ListSortDirection.Descending
                    : ListSortDirection.Ascending;
            }

            AplicarFiltrosYPaginacion(reiniciarPagina: true);
        }

        private void BtnPaginaAnterior_Click(object sender, RoutedEventArgs e)
        {
            if (_paginaActual > 1)
            {
                _paginaActual--;
                ActualizarPaginaActual();
            }
        }

        private void BtnPaginaSiguiente_Click(object sender, RoutedEventArgs e)
        {
            if (_paginaActual < _totalPaginas)
            {
                _paginaActual++;
                ActualizarPaginaActual();
            }
        }

        private void DgConsultas_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgConsultas.SelectedItem is ConsultaItem seleccionada)
            {
                MainWindow.Instance?.NavegarADetalleConsulta(seleccionada.ConsultaID);
            }
        }

        #endregion

        #region ACCIONES DE CONSULTA

        private void BtnNuevaConsulta_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Instance?.BtnAgregarConsulta_Click(sender, e);
        }

        private void BtnVerDetalle_Click(object sender, RoutedEventArgs e)
        {
            var consultaSeleccionada = ((FrameworkElement)sender).DataContext as ConsultaItem
                                       ?? dgConsultas.SelectedItem as ConsultaItem;

            if (consultaSeleccionada != null)
            {
                MainWindow.Instance?.NavegarADetalleConsulta(consultaSeleccionada.ConsultaID);
            }
            else
            {
                MessageBox.Show("Por favor, seleccione una consulta de la lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            var seleccion = ((FrameworkElement)sender).DataContext as ConsultaItem
                            ?? dgConsultas.SelectedItem as ConsultaItem;

            if (seleccion == null) return;

            var resultado = MessageBox.Show(
                $"¿Está seguro de que desea eliminar la consulta del paciente {seleccion.PacienteNombre}?\nEsta acción no se puede deshacer.",
                "Confirmar Eliminación",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (resultado != MessageBoxResult.Yes) return;

            try
            {
                using var context = new GoMed.Data.AppContext();
                var consulta = context.Consultas.Find(seleccion.ConsultaID);

                if (consulta != null)
                {
                    var fotosVinculadas = context.ConsultaFotos.Where(f => f.ConsultaId == seleccion.ConsultaID);
                    context.ConsultaFotos.RemoveRange(fotosVinculadas);

                    context.Consultas.Remove(consulta);
                    context.SaveChanges();

                    MessageBox.Show("Consulta eliminada correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                    CargarDesdeBase();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al eliminar la consulta: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnVolver_Click(object sender, RoutedEventArgs e) => MainWindow.Instance?.Volver();

        #endregion
    }
}