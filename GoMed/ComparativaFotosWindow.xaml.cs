using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GoMed
{
    public partial class ComparativaFotosWindow : UserControl
    {
        private class PacienteItem
        {
            public int Id { get; set; }
            public string NombreCompleto { get; set; } = string.Empty;
        }

        private class ConsultaFotoItem
        {
            public int ConsultaId { get; set; }
            public string Fecha { get; set; } = string.Empty;
            public string RutaFoto { get; set; } = string.Empty;
            public string Descripcion { get; set; } = string.Empty;
        }

        private List<PacienteItem> _todosLosPacientes = new();
        private Point _puntoInicioArrastre;
        private bool _arrastrando = false;

        public ComparativaFotosWindow()
        {
            InitializeComponent();
            contenedor1.Tag = "1";
            CargarPacientes();
        }

        private void CargarPacientes()
        {
            _todosLosPacientes.Clear();
            try
            {
                using (var context = new GoMed.Data.AppContext())
                {
                    var pacientesDb = context.Pacientes
                        .OrderBy(p => p.Nombre)
                        .ThenBy(p => p.Apellido)
                        .ToList();

                    _todosLosPacientes = pacientesDb.Select(p => new PacienteItem
                    {
                        Id = p.PacienteID,
                        NombreCompleto = p.NombreCompleto
                    }).ToList();

                    cbPacientes.ItemsSource = _todosLosPacientes;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar pacientes: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CbPacientes_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Up || e.Key == Key.Down || e.Key == Key.Enter || e.Key == Key.Tab || e.Key == Key.Escape)
                return;

            string textoFiltro = cbPacientes.Text.Trim().ToLower();
            if (string.IsNullOrWhiteSpace(textoFiltro))
            {
                cbPacientes.ItemsSource = _todosLosPacientes;
            }
            else
            {
                var filtrados = _todosLosPacientes
                    .Where(p => p.NombreCompleto.ToLower().Contains(textoFiltro))
                    .ToList();

                cbPacientes.ItemsSource = filtrados;
                cbPacientes.IsDropDownOpen = true;
            }
        }

        private void CbPacientes_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbPacientes.SelectedItem != null)
            {
                LimpiarSlot(1);
                LimpiarSlot(2);
                LimpiarSlot(3);
                LimpiarSlot(4);
            }
        }

        #region MODOS DE VISTA Y AJUSTE DE IMAGEN

        private void BtnVista2_Click(object sender, RoutedEventArgs e)
        {
            cardSlot3.Visibility = Visibility.Collapsed;
            cardSlot4.Visibility = Visibility.Collapsed;
            rowSeparador.Height = new GridLength(0);
            rowInferior.Height = new GridLength(0);

            btnVista2.Style = (Style)FindResource("AccentButtonStyle");
            btnVista4.Style = (Style)FindResource("CancelButtonStyle");
        }

        private void BtnVista4_Click(object sender, RoutedEventArgs e)
        {
            cardSlot3.Visibility = Visibility.Visible;
            cardSlot4.Visibility = Visibility.Visible;
            rowSeparador.Height = new GridLength(12);
            rowInferior.Height = new GridLength(1, GridUnitType.Star);

            btnVista4.Style = (Style)FindResource("AccentButtonStyle");
            btnVista2.Style = (Style)FindResource("CancelButtonStyle");
        }

        private void ChkRellenar_Changed(object sender, RoutedEventArgs e)
        {
            Stretch modo = chkRellenar.IsChecked == true ? Stretch.UniformToFill : Stretch.Uniform;
            imgSlot1.Stretch = modo;
            imgSlot2.Stretch = modo;
            imgSlot3.Stretch = modo;
            imgSlot4.Stretch = modo;

            ResetearTransformacion(1);
            ResetearTransformacion(2);
            ResetearTransformacion(3);
            ResetearTransformacion(4);
        }

        #endregion

        #region ZOOM Y DESPLAZAMIENTO (PAN & ZOOM)

        private (Image img, ScaleTransform scale, TranslateTransform trans, StackPanel panelVacio) ObtenerControlesSlot(int slot)
        {
            return slot switch
            {
                1 => (imgSlot1, scale1, trans1, panelVacio1),
                2 => (imgSlot2, scale2, trans2, panelVacio2),
                3 => (imgSlot3, scale3, trans3, panelVacio3),
                _ => (imgSlot4, scale4, trans4, panelVacio4)
            };
        }

        private void ResetearTransformacion(int slot)
        {
            var (_, scale, trans, _) = ObtenerControlesSlot(slot);
            scale.ScaleX = 1;
            scale.ScaleY = 1;
            trans.X = 0;
            trans.Y = 0;
        }

        private void Contenedor_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is not Grid grid || !int.TryParse(grid.Tag?.ToString(), out int slot))
                return;

            var (img, scale, trans, _) = ObtenerControlesSlot(slot);
            if (img.Source == null) return;

            double factor = e.Delta > 0 ? 0.2 : -0.2;
            double nuevoZoom = Math.Clamp(scale.ScaleX + factor, 1.0, 5.0);

            scale.ScaleX = nuevoZoom;
            scale.ScaleY = nuevoZoom;

            if (nuevoZoom == 1.0)
            {
                trans.X = 0;
                trans.Y = 0;
            }

            e.Handled = true;
        }

        private void Contenedor_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Grid grid || !int.TryParse(grid.Tag?.ToString(), out int slot))
                return;

            var (img, _, trans, _) = ObtenerControlesSlot(slot);

            // Si está vacío, el clic abre directamente el selector de fotos
            if (img.Source == null)
            {
                AbrirSelectorFoto(slot);
                return;
            }

            // Doble clic restablece el zoom y centra la imagen
            if (e.ClickCount == 2)
            {
                ResetearTransformacion(slot);
                return;
            }

            _arrastrando = true;
            _puntoInicioArrastre = e.GetPosition(grid) - new Vector(trans.X, trans.Y);
            grid.CaptureMouse();
        }

        private void Contenedor_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_arrastrando || sender is not Grid grid || !int.TryParse(grid.Tag?.ToString(), out int slot))
                return;

            var (_, _, trans, _) = ObtenerControlesSlot(slot);
            Point posicionActual = e.GetPosition(grid);
            trans.X = posicionActual.X - _puntoInicioArrastre.X;
            trans.Y = posicionActual.Y - _puntoInicioArrastre.Y;
        }

        private void Contenedor_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is Grid grid)
            {
                _arrastrando = false;
                grid.ReleaseMouseCapture();
            }
        }

        #endregion

        #region SELECCIÓN Y CARGA DE FOTOS

        private void BtnSeleccionar1_Click(object sender, RoutedEventArgs e) => AbrirSelectorFoto(1);
        private void BtnSeleccionar2_Click(object sender, RoutedEventArgs e) => AbrirSelectorFoto(2);
        private void BtnSeleccionar3_Click(object sender, RoutedEventArgs e) => AbrirSelectorFoto(3);
        private void BtnSeleccionar4_Click(object sender, RoutedEventArgs e) => AbrirSelectorFoto(4);

        private void BtnLimpiar1_Click(object sender, RoutedEventArgs e) => LimpiarSlot(1);
        private void BtnLimpiar2_Click(object sender, RoutedEventArgs e) => LimpiarSlot(2);
        private void BtnLimpiar3_Click(object sender, RoutedEventArgs e) => LimpiarSlot(3);
        private void BtnLimpiar4_Click(object sender, RoutedEventArgs e) => LimpiarSlot(4);

        private void LimpiarSlot(int slot)
        {
            var (img, _, _, panelVacio) = ObtenerControlesSlot(slot);
            img.Source = null;
            panelVacio.Visibility = Visibility.Visible;
            ResetearTransformacion(slot);

            if (slot == 1) lblInfo1.Text = "Foto 1 — Sin seleccionar";
            else if (slot == 2) lblInfo2.Text = "Foto 2 — Sin seleccionar";
            else if (slot == 3) lblInfo3.Text = "Foto 3 — Sin seleccionar";
            else if (slot == 4) lblInfo4.Text = "Foto 4 — Sin seleccionar";
        }

        private int ObtenerPacienteSeleccionadoId()
        {
            if (cbPacientes.SelectedItem is PacienteItem pItem)
                return pItem.Id;

            if (cbPacientes.SelectedValue is int idVal)
                return idVal;

            string textoActual = cbPacientes.Text.Trim();
            if (!string.IsNullOrEmpty(textoActual))
            {
                var coincidencia = _todosLosPacientes.FirstOrDefault(
                    p => p.NombreCompleto.Equals(textoActual, StringComparison.OrdinalIgnoreCase));
                if (coincidencia != null)
                    return coincidencia.Id;
            }

            return 0;
        }

        private void AbrirSelectorFoto(int slotNumber)
        {
            int pacienteId = ObtenerPacienteSeleccionadoId();

            if (pacienteId == 0)
            {
                MessageBox.Show("Por favor, seleccione un paciente primero.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            List<ConsultaFotoItem> fotosPaciente = ObtenerFotosDePaciente(pacienteId);
            if (fotosPaciente.Count == 0)
            {
                MessageBox.Show("Este paciente no tiene consultas registradas con imágenes adjuntas.", "Sin fotos", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SeleccionarFotoDialogo(fotosPaciente, slotNumber);
        }

        private List<ConsultaFotoItem> ObtenerFotosDePaciente(int pacienteId)
        {
            var lista = new List<ConsultaFotoItem>();
            try
            {
                using (var context = new GoMed.Data.AppContext())
                {
                    var consultas = context.Consultas
                        .Where(c => c.PacienteID == pacienteId)
                        .OrderByDescending(c => c.Fecha)
                        .ToList();

                    if (consultas.Count == 0)
                        return lista;

                    var consultasIds = consultas.Select(c => c.ConsultaID).ToList();

                    var fotosDb = context.ConsultaFotos
                        .Where(f => consultasIds.Contains(f.ConsultaId) && !string.IsNullOrEmpty(f.RutaFoto))
                        .ToList();

                    foreach (var consulta in consultas)
                    {
                        var fotosDeConsulta = fotosDb
                            .Where(f => f.ConsultaId == consulta.ConsultaID)
                            .ToList();

                        int numeroFoto = 1;
                        foreach (var foto in fotosDeConsulta)
                        {
                            string motivo = !string.IsNullOrWhiteSpace(consulta.MotivoConsulta)
                                ? consulta.MotivoConsulta
                                : (!string.IsNullOrWhiteSpace(consulta.Diagnostico) ? consulta.Diagnostico : "Consulta médica");

                            string sufijo = fotosDeConsulta.Count > 1 ? $" (Foto #{numeroFoto})" : "";

                            lista.Add(new ConsultaFotoItem
                            {
                                ConsultaId = consulta.ConsultaID,
                                Fecha = consulta.Fecha.ToString("dd/MM/yyyy"),
                                RutaFoto = foto.RutaFoto,
                                Descripcion = $"{motivo}{sufijo}"
                            });

                            numeroFoto++;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar las fotos del paciente: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return lista;
        }

        private void SeleccionarFotoDialogo(List<ConsultaFotoItem> fotos, int slotNumber)
        {
            Window selector = new Window
            {
                Title = $"Seleccionar Foto — Espacio {slotNumber}",
                Width = 560,
                Height = 480,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Application.Current.MainWindow,
                Background = FindResource("AppBackgroundBrush") as Brush,
                ResizeMode = ResizeMode.NoResize
            };

            Grid rootGrid = new Grid { Margin = new Thickness(20) };
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock lblTitulo = new TextBlock
            {
                Text = "Seleccione el registro fotográfico que desea mostrar (doble clic para elegir):",
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 12),
                Foreground = FindResource("TextDarkBrush") as Brush
            };
            Grid.SetRow(lblTitulo, 0);
            rootGrid.Children.Add(lblTitulo);

            ListBox lb = new ListBox
            {
                Margin = new Thickness(0, 0, 0, 15),
                Background = FindResource("SurfaceBrush") as Brush,
                BorderBrush = FindResource("BorderCardBrush") as Brush,
                Foreground = FindResource("TextDarkBrush") as Brush,
                BorderThickness = new Thickness(1)
            };

            foreach (var f in fotos)
            {
                StackPanel itemPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(6, 6, 6, 6)
                };

                Border thumbBorder = new Border
                {
                    Width = 72,
                    Height = 72,
                    CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(0, 0, 14, 0),
                    Background = FindResource("InputBackgroundBrush") as Brush,
                    BorderBrush = FindResource("BorderLightBrush") as Brush,
                    BorderThickness = new Thickness(1),
                    ClipToBounds = true
                };

                BitmapImage? miniatura = CrearBitmapSeguro(f.RutaFoto);
                if (miniatura != null)
                {
                    thumbBorder.Child = new Image { Source = miniatura, Stretch = Stretch.UniformToFill };
                }

                StackPanel textoPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                textoPanel.Children.Add(new TextBlock
                {
                    Text = $"📅 Consulta del {f.Fecha}",
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Foreground = FindResource("TextDarkBrush") as Brush
                });
                textoPanel.Children.Add(new TextBlock
                {
                    Text = f.Descripcion,
                    FontSize = 13,
                    Foreground = FindResource("TextSecondaryBrush") as Brush,
                    Margin = new Thickness(0, 4, 0, 0)
                });

                itemPanel.Children.Add(thumbBorder);
                itemPanel.Children.Add(textoPanel);

                ListBoxItem lbi = new ListBoxItem
                {
                    Content = itemPanel,
                    Tag = f,
                    Padding = new Thickness(4),
                    Cursor = Cursors.Hand
                };

                lbi.MouseDoubleClick += (s, ev) =>
                {
                    CargarImagenEnSlot(f, slotNumber);
                    selector.Close();
                };

                lb.Items.Add(lbi);
            }

            if (lb.Items.Count > 0)
                lb.SelectedIndex = 0;

            Grid.SetRow(lb, 1);
            rootGrid.Children.Add(lb);

            Button btnAceptar = new Button
            {
                Content = "Cargar Foto Seleccionada",
                Style = (Style)FindResource("AccentButtonStyle"),
                HorizontalAlignment = HorizontalAlignment.Right
            };

            btnAceptar.Click += (s, ev) =>
            {
                if (lb.SelectedItem is ListBoxItem lbi && lbi.Tag is ConsultaFotoItem itemSeleccionado)
                {
                    CargarImagenEnSlot(itemSeleccionado, slotNumber);
                    selector.Close();
                }
            };

            Grid.SetRow(btnAceptar, 2);
            rootGrid.Children.Add(btnAceptar);

            selector.Content = rootGrid;
            selector.ShowDialog();
        }

        private BitmapImage? CrearBitmapSeguro(string rutaOriginal)
        {
            try
            {
                string rutaAbsoluta = rutaOriginal;
                if (!Path.IsPathRooted(rutaAbsoluta))
                {
                    rutaAbsoluta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, rutaOriginal);
                }

                if (!File.Exists(rutaAbsoluta))
                    return null;

                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(rutaAbsoluta, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private void CargarImagenEnSlot(ConsultaFotoItem item, int slotNumber)
        {
            BitmapImage? bitmap = CrearBitmapSeguro(item.RutaFoto);
            if (bitmap == null)
            {
                MessageBox.Show($"No se encontró el archivo de imagen en la ruta:\n{item.RutaFoto}", "Archivo no hallado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var (img, _, _, panelVacio) = ObtenerControlesSlot(slotNumber);
            img.Source = bitmap;
            panelVacio.Visibility = Visibility.Collapsed;
            ResetearTransformacion(slotNumber);

            string etiqueta = $"📅 {item.Fecha} — {item.Descripcion}";
            if (slotNumber == 1) lblInfo1.Text = etiqueta;
            else if (slotNumber == 2) lblInfo2.Text = etiqueta;
            else if (slotNumber == 3) lblInfo3.Text = etiqueta;
            else if (slotNumber == 4) lblInfo4.Text = etiqueta;
        }

        #endregion
    }
}