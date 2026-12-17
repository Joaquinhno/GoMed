using GoMed.Models;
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
    public partial class VisualizarPacientesWindow : UserControl
    {
        private const double AlturaCabecera = 46;
        private const double AlturaFilaIdeal = 50;

        private List<Paciente> _todosLosPacientes = new();
        private List<Paciente> _pacientesFiltrados = new();
        private int _registrosPorPagina = 7;
        private int _paginaActual = 1;
        private int _totalPaginas = 1;
        private string _columnaOrden = "Apellido";
        private ListSortDirection _direccionOrden = ListSortDirection.Ascending;

        public VisualizarPacientesWindow()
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
                _todosLosPacientes = context.Pacientes
                    .Where(p => p.MedicoID == SesionUsuario.MedicoID)
                    .ToList();

                AplicarFiltrosYPaginacion(reiniciarPagina: false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar pacientes: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgPacientes_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!e.HeightChanged || dgPacientes.ActualHeight <= AlturaCabecera + 20)
                return;

            double alturaDisponible = dgPacientes.ActualHeight - AlturaCabecera - 1;
            int filasQueCaben = Math.Max(1, (int)Math.Round(alturaDisponible / AlturaFilaIdeal));

            // Reparte el alto libre exacto entre las filas de la página para eliminar el espacio inferior
            dgPacientes.RowHeight = alturaDisponible / filasQueCaben;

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
            if (dgPacientes == null) return;

            IEnumerable<Paciente> consulta = _todosLosPacientes;

            // 1. Filtro de texto (DNI, Nombre o Apellido)
            string texto = txtBusqueda?.Text?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(texto))
            {
                consulta = consulta.Where(p =>
                    (p.Dni?.Contains(texto, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (p.Nombre?.Contains(texto, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (p.Apellido?.Contains(texto, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            // 2. Filtro del desplegable lateral
            string filtroSeleccionado = (cmbFiltro?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Todos";
            consulta = filtroSeleccionado switch
            {
                "Con teléfono" => consulta.Where(p => !string.IsNullOrWhiteSpace(p.Telefono)),
                "Sin teléfono" => consulta.Where(p => string.IsNullOrWhiteSpace(p.Telefono)),
                "Masculino" => consulta.Where(p => string.Equals(p.Genero, "Masculino", StringComparison.OrdinalIgnoreCase)),
                "Femenino" => consulta.Where(p => string.Equals(p.Genero, "Femenino", StringComparison.OrdinalIgnoreCase)),
                _ => consulta
            };

            // 3. Ordenamiento sobre el padrón completo filtrado
            consulta = (_columnaOrden, _direccionOrden) switch
            {
                ("Dni", ListSortDirection.Ascending) => consulta.OrderBy(p => p.Dni),
                ("Dni", ListSortDirection.Descending) => consulta.OrderByDescending(p => p.Dni),
                ("Nombre", ListSortDirection.Ascending) => consulta.OrderBy(p => p.Nombre).ThenBy(p => p.Apellido),
                ("Nombre", ListSortDirection.Descending) => consulta.OrderByDescending(p => p.Nombre).ThenByDescending(p => p.Apellido),
                ("Telefono", ListSortDirection.Ascending) => consulta.OrderBy(p => p.Telefono ?? string.Empty),
                ("Telefono", ListSortDirection.Descending) => consulta.OrderByDescending(p => p.Telefono ?? string.Empty),
                ("FechaNacimiento", ListSortDirection.Ascending) => consulta.OrderBy(p => p.FechaNacimiento),
                ("FechaNacimiento", ListSortDirection.Descending) => consulta.OrderByDescending(p => p.FechaNacimiento),
                (_, ListSortDirection.Descending) => consulta.OrderByDescending(p => p.Apellido).ThenByDescending(p => p.Nombre),
                _ => consulta.OrderBy(p => p.Apellido).ThenBy(p => p.Nombre)
            };

            _pacientesFiltrados = consulta.ToList();

            if (reiniciarPagina)
                _paginaActual = 1;

            ActualizarPaginaActual();
        }

        private void ActualizarPaginaActual()
        {
            int total = _pacientesFiltrados.Count;
            _totalPaginas = Math.Max(1, (int)Math.Ceiling(total / (double)_registrosPorPagina));

            if (_paginaActual > _totalPaginas) _paginaActual = _totalPaginas;
            if (_paginaActual < 1) _paginaActual = 1;

            var pagina = _pacientesFiltrados
                .Skip((_paginaActual - 1) * _registrosPorPagina)
                .Take(_registrosPorPagina)
                .ToList();

            dgPacientes.ItemsSource = pagina;
            panelSinResultados.Visibility = total == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (total == 0)
            {
                lblContadorPaginacion.Text = "Mostrando 0 de 0 pacientes";
            }
            else
            {
                int desde = ((_paginaActual - 1) * _registrosPorPagina) + 1;
                int hasta = Math.Min(_paginaActual * _registrosPorPagina, total);
                string etiqueta = total == 1 ? "paciente" : "pacientes";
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

            // Muestra hasta 5 botones centrados en la página actual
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

        private void DgPacientes_Sorting(object sender, DataGridSortingEventArgs e)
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
                _direccionOrden = ListSortDirection.Ascending;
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

        private void DgPacientes_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgPacientes.SelectedItem is Paciente seleccionado)
            {
                MainWindow.Instance?.NavegarAVerFichaPaciente(seleccionado.PacienteID);
            }
        }

        #endregion

        #region ACCIONES DE PACIENTE

        private void BtnNuevoPaciente_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Instance?.BtnAgregarPaciente_Click(sender, e);
        }

        private void BtnVerFicha_Click(object sender, RoutedEventArgs e)
        {
            if (dgPacientes.SelectedItem is Paciente seleccionado)
            {
                MainWindow.Instance?.NavegarAVerFichaPaciente(seleccionado.PacienteID);
            }
            else
            {
                MessageBox.Show("Por favor, seleccione un paciente de la lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void BtnEditar_Click(object sender, RoutedEventArgs e)
        {
            if (dgPacientes.SelectedItem is Paciente seleccionado)
            {
                MainWindow.Instance?.NavegarAEditarPaciente(seleccionado.PacienteID);
            }
            else
            {
                MessageBox.Show("Por favor, seleccione un paciente de la lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (dgPacientes.SelectedItem is not Paciente seleccionado)
            {
                MessageBox.Show("Por favor, seleccione un paciente de la lista para eliminar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var resultado = MessageBox.Show(
                $"¿Está seguro de que desea eliminar al paciente {seleccionado.Nombre} {seleccionado.Apellido}?\n\nEsta acción borrará también su ficha clínica, consultas y fotos adjuntas de forma permanente.",
                "Confirmar Eliminación", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (resultado != MessageBoxResult.Yes) return;

            try
            {
                using var context = new GoMed.Data.AppContext();
                var pacienteDb = context.Pacientes
                    .Include(p => p.FichaClinica)
                    .Include(p => p.Consultas)
                        .ThenInclude(c => c.Fotos)
                    .FirstOrDefault(p => p.PacienteID == seleccionado.PacienteID);

                if (pacienteDb != null)
                {
                    foreach (var consulta in pacienteDb.Consultas)
                    {
                        if (consulta.Fotos != null && consulta.Fotos.Any())
                        {
                            context.ConsultaFotos.RemoveRange(consulta.Fotos);
                        }
                    }

                    if (pacienteDb.Consultas != null && pacienteDb.Consultas.Any())
                    {
                        context.Consultas.RemoveRange(pacienteDb.Consultas);
                    }

                    if (pacienteDb.FichaClinica != null)
                    {
                        context.Remove(pacienteDb.FichaClinica);
                    }

                    context.Pacientes.Remove(pacienteDb);
                    context.SaveChanges();

                    MessageBox.Show("Paciente y todo su historial eliminados correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                    CargarDesdeBase();
                }
            }
            catch (Exception ex)
            {
                Exception innerEx = ex;
                while (innerEx.InnerException != null)
                {
                    innerEx = innerEx.InnerException;
                }
                MessageBox.Show($"Error al eliminar:\n\n{innerEx.Message}", "Error de Base de Datos", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e) => MainWindow.Instance?.Volver();

        #endregion
    }
}