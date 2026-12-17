using GoMed.Utils;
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
        private enum ModoDisposicion
        {
            DosColumnas,
            TresColumnas,
            CuatroColumnas,
            Cuadricula2x2
        }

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

        private static readonly Brush FondoVisorConFoto = new SolidColorBrush(Color.FromRgb(18, 22, 30));

        private List<PacienteItem> _todosLosPacientes = new();
        private Point _puntoInicioArrastre;
        private bool _arrastrando = false;
        private ModoDisposicion _modoActual = ModoDisposicion.Cuadricula2x2;
        private int? _slotEnFoco = null;

        public ComparativaFotosWindow()
        {
            InitializeComponent();
            Loaded += ComparativaFotosWindow_Loaded;
            Unloaded += ComparativaFotosWindow_Unloaded;
            CargarPacientes();
            AplicarDisposicion(ModoDisposicion.Cuadricula2x2);
        }

        private void ComparativaFotosWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (MainWindow.Instance != null)
            {
                MainWindow.Instance.SidebarVisibilidadCambiada += ActualizarBotonMenu;
                ActualizarBotonMenu(MainWindow.Instance.EsSidebarVisible);
            }
        }

        private void ComparativaFotosWindow_Unloaded(object sender, RoutedEventArgs e)
        {
            if (MainWindow.Instance != null)
            {
                MainWindow.Instance.SidebarVisibilidadCambiada -= ActualizarBotonMenu;
            }
        }

        private void BtnToggleMenu_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Instance?.AlternarSidebar();
        }

        private void ActualizarBotonMenu(bool sidebarVisible)
        {
            btnToggleMenu.Content = sidebarVisible ? "◧ Ocultar" : "◨ Menú";
            btnToggleMenu.ToolTip = sidebarVisible ? "Ocultar barra lateral" : "Mostrar barra lateral";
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
                SalirDeFocoSiActivo();
                LimpiarSlot(1);
                LimpiarSlot(2);
                LimpiarSlot(3);
                LimpiarSlot(4);
            }
        }

        #region MODOS DE VISTA, FOCO Y AJUSTE DE IMAGEN

        private void AplicarDisposicion(ModoDisposicion modo)
        {
            _modoActual = modo;
            _slotEnFoco = null;
            ActualizarEstilosBotonesFoco();

            switch (modo)
            {
                case ModoDisposicion.DosColumnas:
                    gridFotos.Rows = 1;
                    gridFotos.Columns = 2;
                    cardSlot1.Visibility = Visibility.Visible;
                    cardSlot2.Visibility = Visibility.Visible;
                    cardSlot3.Visibility = Visibility.Collapsed;
                    cardSlot4.Visibility = Visibility.Collapsed;
                    break;

                case ModoDisposicion.TresColumnas:
                    gridFotos.Rows = 1;
                    gridFotos.Columns = 3;
                    cardSlot1.Visibility = Visibility.Visible;
                    cardSlot2.Visibility = Visibility.Visible;
                    cardSlot3.Visibility = Visibility.Visible;
                    cardSlot4.Visibility = Visibility.Collapsed;
                    break;

                case ModoDisposicion.CuatroColumnas:
                    gridFotos.Rows = 1;
                    gridFotos.Columns = 4;
                    cardSlot1.Visibility = Visibility.Visible;
                    cardSlot2.Visibility = Visibility.Visible;
                    cardSlot3.Visibility = Visibility.Visible;
                    cardSlot4.Visibility = Visibility.Visible;
                    break;

                case ModoDisposicion.Cuadricula2x2:
                    gridFotos.Rows = 2;
                    gridFotos.Columns = 2;
                    cardSlot1.Visibility = Visibility.Visible;
                    cardSlot2.Visibility = Visibility.Visible;
                    cardSlot3.Visibility = Visibility.Visible;
                    cardSlot4.Visibility = Visibility.Visible;
                    break;
            }

            Style activo = (Style)FindResource("AccentButtonStyle");
            Style normal = (Style)FindResource("CancelButtonStyle");

            btnVista2.Style = modo == ModoDisposicion.DosColumnas ? activo : normal;
            btnVista3.Style = modo == ModoDisposicion.TresColumnas ? activo : normal;
            btnVista4Col.Style = modo == ModoDisposicion.CuatroColumnas ? activo : normal;
            btnVista4Grid.Style = modo == ModoDisposicion.Cuadricula2x2 ? activo : normal;
        }

        private void BtnVista2_Click(object sender, RoutedEventArgs e) => AplicarDisposicion(ModoDisposicion.DosColumnas);
        private void BtnVista3_Click(object sender, RoutedEventArgs e) => AplicarDisposicion(ModoDisposicion.TresColumnas);
        private void BtnVista4Col_Click(object sender, RoutedEventArgs e) => AplicarDisposicion(ModoDisposicion.CuatroColumnas);
        private void BtnVista4Grid_Click(object sender, RoutedEventArgs e) => AplicarDisposicion(ModoDisposicion.Cuadricula2x2);

        private void BtnFoco_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || !int.TryParse(btn.Tag?.ToString(), out int slot))
                return;

            if (_slotEnFoco == slot)
            {
                AplicarDisposicion(_modoActual);
                return;
            }

            _slotEnFoco = slot;
            gridFotos.Rows = 1;
            gridFotos.Columns = 1;

            cardSlot1.Visibility = slot == 1 ? Visibility.Visible : Visibility.Collapsed;
            cardSlot2.Visibility = slot == 2 ? Visibility.Visible : Visibility.Collapsed;
            cardSlot3.Visibility = slot == 3 ? Visibility.Visible : Visibility.Collapsed;
            cardSlot4.Visibility = slot == 4 ? Visibility.Visible : Visibility.Collapsed;

            ActualizarEstilosBotonesFoco();
        }

        private void SalirDeFocoSiActivo()
        {
            if (_slotEnFoco != null)
            {
                AplicarDisposicion(_modoActual);
            }
        }

        private void ActualizarEstilosBotonesFoco()
        {
            Style activo = (Style)FindResource("AccentButtonStyle");
            Style normal = (Style)FindResource("CancelButtonStyle");

            Button[] botones = { btnFoco1, btnFoco2, btnFoco3, btnFoco4 };
            for (int i = 0; i < botones.Length; i++)
            {
                bool enFoco = _slotEnFoco == (i + 1);
                botones[i].Style = enFoco ? activo : normal;
                botones[i].Content = enFoco ? "⤡" : "⤢";
                botones[i].ToolTip = enFoco ? "Volver a la vista comparativa" : "Maximizar este cuadro";
            }
        }

        private void ChkRellenar_Changed(object sender, RoutedEventArgs e)
        {
            Stretch modo = chkRellenar.IsChecked == true ? Stretch.UniformToFill : Stretch.Uniform;
            imgSlot1.Stretch = modo;
            imgSlot2.Stretch = modo;
            imgSlot3.Stretch = modo;
            imgSlot4.Stretch = modo;

            ResetearTransformacion(1, resetearRotacion: false);
            ResetearTransformacion(2, resetearRotacion: false);
            ResetearTransformacion(3, resetearRotacion: false);
            ResetearTransformacion(4, resetearRotacion: false);
        }

        #endregion

        #region ZOOM, DESPLAZAMIENTO Y ROTACIÓN

        private (Image img, ScaleTransform scale, TranslateTransform trans, RotateTransform rotate, StackPanel panelVacio, Border visorBorder) ObtenerControlesSlot(int slot)
        {
            return slot switch
            {
                1 => (imgSlot1, scale1, trans1, rotate1, panelVacio1, visorBorder1),
                2 => (imgSlot2, scale2, trans2, rotate2, panelVacio2, visorBorder2),
                3 => (imgSlot3, scale3, trans3, rotate3, panelVacio3, visorBorder3),
                _ => (imgSlot4, scale4, trans4, rotate4, panelVacio4, visorBorder4)
            };
        }

        private void ResetearTransformacion(int slot, bool resetearRotacion = false)
        {
            var (_, scale, trans, rotate, _, _) = ObtenerControlesSlot(slot);
            scale.ScaleX = 1;
            scale.ScaleY = 1;
            trans.X = 0;
            trans.Y = 0;

            if (resetearRotacion)
            {
                rotate.Angle = 0;
            }
        }

        private void BtnRotarIzq_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int slot))
            {
                RotarSlot(slot, -90);
            }
        }

        private void BtnRotarDer_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int slot))
            {
                RotarSlot(slot, 90);
            }
        }

        private void RotarSlot(int slot, double deltaGrados)
        {
            var (img, _, trans, rotate, _, _) = ObtenerControlesSlot(slot);
            if (img.Source == null) return;

            double nuevoAngulo = (rotate.Angle + deltaGrados) % 360;
            if (nuevoAngulo < 0) nuevoAngulo += 360;

            rotate.Angle = nuevoAngulo;
            trans.X = 0;
            trans.Y = 0;
        }

        private void Contenedor_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is not Grid grid || !int.TryParse(grid.Tag?.ToString(), out int slot))
                return;

            var (img, scale, trans, _, _, _) = ObtenerControlesSlot(slot);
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

            var (img, _, trans, _, _, _) = ObtenerControlesSlot(slot);

            if (img.Source == null)
            {
                AbrirSelectorFoto(slot);
                return;
            }

            if (e.ClickCount == 2)
            {
                ResetearTransformacion(slot, resetearRotacion: false);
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

            var (_, _, trans, _, _, _) = ObtenerControlesSlot(slot);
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

        #region SELECCIÓN Y CARGA DE FOTOS (CON CORRECCIÓN EXIF)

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
            var (img, _, _, _, panelVacio, visorBorder) = ObtenerControlesSlot(slot);
            img.Source = null;
            panelVacio.Visibility = Visibility.Visible;
            visorBorder.SetResourceReference(Border.BackgroundProperty, "InputBackgroundBrush");
            ResetearTransformacion(slot, resetearRotacion: true);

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

        private void BtnCargarVarias_Click(object sender, RoutedEventArgs e)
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

            SeleccionarVariasFotosDialogo(fotosPaciente);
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

        private void SeleccionarVariasFotosDialogo(List<ConsultaFotoItem> fotos)
        {
            Brush bgApp = TryFindResource("AppBackgroundBrush") as Brush ?? Brushes.White;
            Brush bgSurface = TryFindResource("SurfaceBrush") as Brush ?? Brushes.White;
            Brush bgInput = TryFindResource("InputBackgroundBrush") as Brush ?? Brushes.WhiteSmoke;
            Brush bgSelected = TryFindResource("SidebarBackgroundActiveBrush") as Brush ?? Brushes.AliceBlue;
            Brush borderNormal = TryFindResource("BorderCardBrush") as Brush ?? Brushes.LightGray;
            Brush borderLight = TryFindResource("BorderLightBrush") as Brush ?? Brushes.LightGray;
            Brush primaryBlue = TryFindResource("PrimaryBlueBrush") as Brush ?? Brushes.DodgerBlue;
            Brush textDark = TryFindResource("TextDarkBrush") as Brush ?? Brushes.Black;
            Brush textSecondary = TryFindResource("TextSecondaryBrush") as Brush ?? Brushes.Gray;

            Window selector = new Window
            {
                Title = "Cargar varias fotos (máximo 4)",
                Width = 600,
                Height = 540,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Application.Current.MainWindow,
                Background = bgApp,
                ResizeMode = ResizeMode.NoResize
            };

            Grid rootGrid = new Grid { Margin = new Thickness(20) };
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            DockPanel headerPanel = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            TextBlock lblContador = new TextBlock
            {
                Text = "Seleccionadas: 0 / 4",
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Foreground = primaryBlue,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(lblContador, Dock.Right);
            headerPanel.Children.Add(lblContador);

            TextBlock lblTitulo = new TextBlock
            {
                Text = "Haga clic en hasta 4 fotos en el orden en que desea compararlas:",
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                Foreground = textDark,
                VerticalAlignment = VerticalAlignment.Center
            };
            headerPanel.Children.Add(lblTitulo);
            Grid.SetRow(headerPanel, 0);
            rootGrid.Children.Add(headerPanel);

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 0, 0, 14)
            };

            StackPanel listaPanel = new StackPanel();
            scroll.Content = listaPanel;
            Grid.SetRow(scroll, 1);
            rootGrid.Children.Add(scroll);

            var seleccionadas = new List<ConsultaFotoItem>();
            var filasUi = new List<(ConsultaFotoItem Item, Border Card, CheckBox Chk, Border Badge, TextBlock BadgeTxt)>();

            Button btnAceptar = new Button
            {
                Content = "Cargar fotos seleccionadas",
                Style = (Style)FindResource("AccentButtonStyle"),
                IsDefault = true
            };

            void ActualizarEstadosVisuales()
            {
                foreach (var fila in filasUi)
                {
                    int idx = seleccionadas.IndexOf(fila.Item);
                    bool marcada = idx >= 0;

                    fila.Chk.IsChecked = marcada;
                    fila.Card.Background = marcada ? bgSelected : bgSurface;
                    fila.Card.BorderBrush = marcada ? primaryBlue : borderNormal;
                    fila.Badge.Visibility = marcada ? Visibility.Visible : Visibility.Collapsed;
                    fila.BadgeTxt.Text = marcada ? $"#{idx + 1}" : string.Empty;
                }

                lblContador.Text = $"Seleccionadas: {seleccionadas.Count} / 4";
                btnAceptar.IsEnabled = seleccionadas.Count > 0;
            }

            foreach (var f in fotos)
            {
                Border card = new Border
                {
                    Background = bgSurface,
                    BorderBrush = borderNormal,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 8, 12, 8),
                    Margin = new Thickness(0, 0, 6, 8),
                    Cursor = Cursors.Hand
                };

                Grid rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                CheckBox chk = new CheckBox
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(2, 0, 12, 0),
                    IsHitTestVisible = false
                };
                Grid.SetColumn(chk, 0);
                rowGrid.Children.Add(chk);

                Border thumbBorder = new Border
                {
                    Width = 64,
                    Height = 64,
                    CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(0, 0, 14, 0),
                    Background = bgInput,
                    BorderBrush = borderLight,
                    BorderThickness = new Thickness(1),
                    ClipToBounds = true
                };

                BitmapImage? miniatura = CrearBitmapSeguro(f.RutaFoto, maxAncho: 180);
                if (miniatura != null)
                {
                    thumbBorder.Child = new Image { Source = miniatura, Stretch = Stretch.UniformToFill };
                }
                Grid.SetColumn(thumbBorder, 1);
                rowGrid.Children.Add(thumbBorder);

                StackPanel textoPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                textoPanel.Children.Add(new TextBlock
                {
                    Text = $"📅 Consulta del {f.Fecha}",
                    FontWeight = FontWeights.Bold,
                    FontSize = 13.5,
                    Foreground = textDark
                });
                textoPanel.Children.Add(new TextBlock
                {
                    Text = f.Descripcion,
                    FontSize = 12.5,
                    Foreground = textSecondary,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 3, 0, 0)
                });
                Grid.SetColumn(textoPanel, 2);
                rowGrid.Children.Add(textoPanel);

                TextBlock badgeTxt = new TextBlock
                {
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold,
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Border badge = new Border
                {
                    Background = primaryBlue,
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(9, 3, 9, 3),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 0, 0),
                    Visibility = Visibility.Collapsed,
                    Child = badgeTxt
                };
                Grid.SetColumn(badge, 3);
                rowGrid.Children.Add(badge);

                card.Child = rowGrid;

                var itemActual = f;
                card.MouseLeftButtonDown += (s, ev) =>
                {
                    if (seleccionadas.Contains(itemActual))
                    {
                        seleccionadas.Remove(itemActual);
                    }
                    else if (seleccionadas.Count < 4)
                    {
                        seleccionadas.Add(itemActual);
                    }
                    else
                    {
                        lblContador.Text = "Máximo 4 fotos (desmarque una para cambiar)";
                        return;
                    }

                    ActualizarEstadosVisuales();
                };

                filasUi.Add((f, card, chk, badge, badgeTxt));
                listaPanel.Children.Add(card);
            }

            if (fotos.Count <= 4)
            {
                seleccionadas.AddRange(fotos);
            }
            ActualizarEstadosVisuales();

            DockPanel footerPanel = new DockPanel();

            StackPanel accionesRapidas = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnUltimas4 = new Button
            {
                Content = fotos.Count <= 4 ? "Seleccionar todas" : "Últimas 4",
                Style = (Style)FindResource("CancelButtonStyle"),
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 8, 0)
            };
            btnUltimas4.Click += (s, ev) =>
            {
                seleccionadas.Clear();
                seleccionadas.AddRange(fotos.Take(4));
                ActualizarEstadosVisuales();
            };

            Button btnLimpiarSel = new Button
            {
                Content = "Limpiar",
                Style = (Style)FindResource("CancelButtonStyle"),
                Padding = new Thickness(12, 6, 12, 6)
            };
            btnLimpiarSel.Click += (s, ev) =>
            {
                seleccionadas.Clear();
                ActualizarEstadosVisuales();
            };

            accionesRapidas.Children.Add(btnUltimas4);
            accionesRapidas.Children.Add(btnLimpiarSel);
            DockPanel.SetDock(accionesRapidas, Dock.Left);
            footerPanel.Children.Add(accionesRapidas);

            btnAceptar.HorizontalAlignment = HorizontalAlignment.Right;
            btnAceptar.Click += (s, ev) =>
            {
                if (seleccionadas.Count == 0) return;

                LimpiarSlot(1);
                LimpiarSlot(2);
                LimpiarSlot(3);
                LimpiarSlot(4);

                int verticales = 0;
                int cargadas = 0;

                for (int i = 0; i < seleccionadas.Count && i < 4; i++)
                {
                    BitmapImage? bmp = CargarImagenEnSlot(seleccionadas[i], i + 1);
                    if (bmp != null)
                    {
                        cargadas++;
                        if (bmp.PixelHeight >= bmp.PixelWidth)
                            verticales++;
                    }
                }

                // Adapta automáticamente la grilla a la cantidad y orientación de las fotos
                if (cargadas <= 2)
                    AplicarDisposicion(ModoDisposicion.DosColumnas);
                else if (cargadas == 3)
                    AplicarDisposicion(ModoDisposicion.TresColumnas);
                else if (verticales >= 2)
                    AplicarDisposicion(ModoDisposicion.CuatroColumnas);
                else
                    AplicarDisposicion(ModoDisposicion.Cuadricula2x2);

                selector.Close();
            };
            DockPanel.SetDock(btnAceptar, Dock.Right);
            footerPanel.Children.Add(btnAceptar);

            Grid.SetRow(footerPanel, 2);
            rootGrid.Children.Add(footerPanel);

            selector.Content = rootGrid;
            selector.ShowDialog();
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

                BitmapImage? miniatura = CrearBitmapSeguro(f.RutaFoto, maxAncho: 180);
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

        private static Rotation ObtenerRotacionExif(byte[] bytesImagen)
        {
            try
            {
                using var ms = new MemoryStream(bytesImagen);
                var frame = BitmapFrame.Create(ms, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);

                if (frame.Metadata is BitmapMetadata metadata)
                {
                    object? orientacionObj = null;
                    if (metadata.ContainsQuery("System.Photo.Orientation"))
                        orientacionObj = metadata.GetQuery("System.Photo.Orientation");
                    else if (metadata.ContainsQuery("/app1/ifd/{ushort=274}"))
                        orientacionObj = metadata.GetQuery("/app1/ifd/{ushort=274}");

                    if (orientacionObj != null)
                    {
                        ushort orientacion = Convert.ToUInt16(orientacionObj);
                        return orientacion switch
                        {
                            6 => Rotation.Rotate90,
                            3 => Rotation.Rotate180,
                            8 => Rotation.Rotate270,
                            _ => Rotation.Rotate0
                        };
                    }
                }
            }
            catch
            {
                // PNG, BMP u otros formatos sin EXIF continúan sin rotación
            }

            return Rotation.Rotate0;
        }

        private BitmapImage? CrearBitmapSeguro(string rutaOriginal, int? maxAncho = null)
        {
            try
            {
                string rutaAbsoluta = RutasApp.ResolverRutaFoto(rutaOriginal);

                if (string.IsNullOrEmpty(rutaAbsoluta) || !File.Exists(rutaAbsoluta))
                    return null;

                byte[] bytes = File.ReadAllBytes(rutaAbsoluta);
                Rotation rotacionExif = ObtenerRotacionExif(bytes);

                using var ms = new MemoryStream(bytes);
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = ms;
                bitmap.Rotation = rotacionExif;
                if (maxAncho.HasValue)
                {
                    bitmap.DecodePixelWidth = maxAncho.Value;
                }
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private BitmapImage? CargarImagenEnSlot(ConsultaFotoItem item, int slotNumber)
        {
            BitmapImage? bitmap = CrearBitmapSeguro(item.RutaFoto);
            if (bitmap == null)
            {
                MessageBox.Show(
                    $"No se encontró el archivo de imagen en la ruta:\n{RutasApp.ResolverRutaFoto(item.RutaFoto)}",
                    "Archivo no hallado",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return null;
            }

            var (img, _, _, _, panelVacio, visorBorder) = ObtenerControlesSlot(slotNumber);
            img.Source = bitmap;
            panelVacio.Visibility = Visibility.Collapsed;
            visorBorder.Background = FondoVisorConFoto;
            ResetearTransformacion(slotNumber, resetearRotacion: true);

            string etiqueta = $"📅 {item.Fecha} — {item.Descripcion}";
            if (slotNumber == 1) lblInfo1.Text = etiqueta;
            else if (slotNumber == 2) lblInfo2.Text = etiqueta;
            else if (slotNumber == 3) lblInfo3.Text = etiqueta;
            else if (slotNumber == 4) lblInfo4.Text = etiqueta;

            return bitmap;
        }

        #endregion
    }
}