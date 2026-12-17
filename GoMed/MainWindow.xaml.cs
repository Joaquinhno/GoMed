using GoMed.Utils;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GoMed
{
    public partial class MainWindow : Window
    {
        private readonly Stack<(UserControl Vista, string Titulo, Button? BotonSidebar)> _historialNavegacion = new();
        private Button? _botonSidebarActual;
        private bool _sidebarVisible = true;

        public static MainWindow? Instance => Application.Current.MainWindow as MainWindow;
        public bool EsSidebarVisible => _sidebarVisible;
        public event Action<bool>? SidebarVisibilidadCambiada;

        public MainWindow()
        {
            InitializeComponent();
            Application.Current.MainWindow = this;

            ActualizarNombreDoctor();
            MarcarBotonSidebarActivo(btnNavInicio);
            ActualizarIndicadorTema();
            ActualizarEstadoVentana();
        }

        public void ActualizarNombreDoctor()
        {
            lblNombreDoctor.Text = string.IsNullOrWhiteSpace(SesionUsuario.NombreCompleto)
                ? "Dr. Daniel Infante"
                : $"Dr. {SesionUsuario.NombreCompleto}";
        }

        #region CONTROLES DE VENTANA PERSONALIZADOS

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            ActualizarEstadoVentana();
        }

        private void ActualizarEstadoVentana()
        {
            bool maximizada = WindowState == WindowState.Maximized;
            RootGrid.Margin = maximizada ? new Thickness(7) : new Thickness(0);
            iconMaximizar.Visibility = maximizada ? Visibility.Collapsed : Visibility.Visible;
            iconRestaurar.Visibility = maximizada ? Visibility.Visible : Visibility.Collapsed;
            btnMaximizar.ToolTip = maximizada ? "Restaurar tamaño" : "Maximizar";
        }

        private void BtnMinimizar_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnMaximizar_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        #endregion

        #region CONTROL DEL MENÚ LATERAL (SIDEBAR)

        public void EstablecerSidebarVisible(bool visible)
        {
            _sidebarVisible = visible;
            if (visible)
            {
                SidebarContainer.Visibility = Visibility.Visible;
                colSidebar.Width = new GridLength(248);
                btnToggleSidebar.ToolTip = "Ocultar menú lateral";
            }
            else
            {
                SidebarContainer.Visibility = Visibility.Collapsed;
                colSidebar.Width = new GridLength(0);
                btnToggleSidebar.ToolTip = "Mostrar menú lateral";
            }

            SidebarVisibilidadCambiada?.Invoke(_sidebarVisible);
        }

        public void AlternarSidebar()
        {
            EstablecerSidebarVisible(!_sidebarVisible);
        }

        private void BtnToggleSidebar_Click(object sender, RoutedEventArgs e)
        {
            AlternarSidebar();
        }

        #endregion

        #region MODO OSCURO / CLARO

        private void BtnTema_MouseDown(object sender, MouseButtonEventArgs e)
        {
            App.AlternarTema();
            ActualizarIndicadorTema();
        }

        private void ActualizarIndicadorTema()
        {
            if (App.EsModoOscuro)
            {
                iconSol.Visibility = Visibility.Visible;
                iconLuna.Visibility = Visibility.Collapsed;
                lblTextoTema.Text = "Claro";
            }
            else
            {
                iconSol.Visibility = Visibility.Collapsed;
                iconLuna.Visibility = Visibility.Visible;
                lblTextoTema.Text = "Oscuro";
            }
        }

        #endregion

        #region MOTOR DE NAVEGACIÓN UNIFICADO (SHELL)

        public void NavegarA(UserControl nuevaVista, string tituloSeccion, Button? botonSidebar = null, bool guardarEnHistorial = false)
        {
            if (!guardarEnHistorial && MainContent.Content is CargarConsultaWindow consultaActual)
            {
                consultaActual.DetenerServidorWeb();
            }

            if (guardarEnHistorial && MainContent.Content is UserControl vistaAnterior)
            {
                _historialNavegacion.Push((vistaAnterior, lblSeccionActual.Text, _botonSidebarActual));
            }
            else if (!guardarEnHistorial)
            {
                _historialNavegacion.Clear();
            }

            VistaInicio.Visibility = Visibility.Collapsed;
            MainContent.Content = nuevaVista;
            MainContent.Visibility = Visibility.Visible;

            lblSeccionActual.Text = tituloSeccion;
            btnVolver.Visibility = _historialNavegacion.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            if (botonSidebar != null)
            {
                MarcarBotonSidebarActivo(botonSidebar);
            }
        }

        public void Volver()
        {
            if (MainContent.Content is CargarConsultaWindow consultaActual)
            {
                consultaActual.DetenerServidorWeb();
            }

            if (_historialNavegacion.Count > 0)
            {
                var (vistaPrevia, tituloPrevio, botonPrevio) = _historialNavegacion.Pop();

                if (vistaPrevia is VisualizarPacientesWindow listadoPacientes)
                {
                    listadoPacientes.RefrescarDatos();
                }
                else if (vistaPrevia is VerConsultasWindow listadoConsultas)
                {
                    listadoConsultas.RefrescarDatos();
                }
                else if (vistaPrevia is AgendaCitasWindow agenda)
                {
                    agenda.RefrescarTodo();
                }

                MainContent.Content = vistaPrevia;
                MainContent.Visibility = Visibility.Visible;
                VistaInicio.Visibility = Visibility.Collapsed;

                lblSeccionActual.Text = tituloPrevio;
                btnVolver.Visibility = _historialNavegacion.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

                if (botonPrevio != null)
                {
                    MarcarBotonSidebarActivo(botonPrevio);
                }
            }
            else
            {
                IrAInicio();
            }
        }

        public void IrAInicio()
        {
            if (MainContent.Content is CargarConsultaWindow consultaActual)
            {
                consultaActual.DetenerServidorWeb();
            }

            _historialNavegacion.Clear();
            MainContent.Content = null;
            MainContent.Visibility = Visibility.Collapsed;
            VistaInicio.Visibility = Visibility.Visible;

            lblSeccionActual.Text = "Panel Principal";
            btnVolver.Visibility = Visibility.Collapsed;
            MarcarBotonSidebarActivo(btnNavInicio);
        }

        private void MarcarBotonSidebarActivo(Button botonActivo)
        {
            var botones = new[]
            {
                btnNavInicio,
                btnNavPacientes,
                btnNavNuevoPaciente,
                btnNavFichaEditar,
                btnNavFichaVer,
                btnNavConsultas,
                btnNavNuevaConsulta,
                btnNavComparativa,
                btnNavRecetas,
                btnNavCitas,
                btnNavContaduria
            };

            Style estiloNormal = (Style)FindResource("SidebarButtonStyle");
            Style estiloActivo = (Style)FindResource("SidebarButtonActiveStyle");

            foreach (var btn in botones)
            {
                if (btn != null)
                {
                    btn.Style = (btn == botonActivo) ? estiloActivo : estiloNormal;
                }
            }

            if (btnNavConfiguracion != null)
            {
                btnNavConfiguracion.Style = (botonActivo == btnNavConfiguracion)
                    ? (Style)FindResource("SidebarGearButtonActiveStyle")
                    : (Style)FindResource("SidebarGearButtonStyle");
            }

            _botonSidebarActual = botonActivo;
        }

        public void AbrirSubMenuPacientes()
        {
            NavegarA(new VisualizarPacientesWindow(), "Pacientes — Listado General", btnNavPacientes, false);
        }

        public void NavegarAAtenderCita(int citaId)
        {
            NavegarA(new CargarConsultaWindow(citaId), "Consultas — Atender Cita Programada", btnNavNuevaConsulta, guardarEnHistorial: true);
        }

        #endregion

        #region EVENTOS DEL SIDEBAR Y DASHBOARD

        private void BtnNavInicio_Click(object sender, RoutedEventArgs e) => IrAInicio();
        private void BtnVolver_Click(object sender, RoutedEventArgs e) => Volver();

        private void BtnPacientes_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new VisualizarPacientesWindow(), "Pacientes — Listado General", btnNavPacientes, false);
        }

        private void BtnFichaMenu_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new FichaClinicaWindow(), "Historia Clínica — Editar Ficha", btnNavFichaEditar, false);
        }

        private void BtnConsultaMenu_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new VerConsultasWindow(), "Consultas — Historial de Atenciones", btnNavConsultas, false);
        }

        public void BtnAgregarPaciente_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new CargarPacienteWindow(), "Pacientes — Nuevo Paciente", btnNavNuevoPaciente, false);
        }

        public void BtnVisualizarPacientes_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new VisualizarPacientesWindow(), "Pacientes — Listado General", btnNavPacientes, false);
        }

        public void NavegarAEditarPaciente(int pacienteId)
        {
            NavegarA(new CargarPacienteWindow(pacienteId), "Pacientes — Editar Paciente", btnNavPacientes, guardarEnHistorial: true);
        }

        public void NavegarAVerFichaPaciente(int pacienteId)
        {
            NavegarA(new VerFichaPacienteWindow(pacienteId), "Historia Clínica — Revisión de Ficha", btnNavFichaVer, guardarEnHistorial: true);
        }

        public void BtnAgregarFicha_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new FichaClinicaWindow(), "Historia Clínica — Editar Ficha", btnNavFichaEditar, false);
        }

        public void BtnRevisionFicha_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                NavegarA(new VerFichaPacienteWindow(), "Historia Clínica — Revisión de Ficha", btnNavFichaVer, false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al abrir la consulta de fichas: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void BtnAgregarConsulta_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new CargarConsultaWindow(), "Consultas — Nueva Consulta", btnNavNuevaConsulta, false);
        }

        public void BtnVisualizarConsultas_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                NavegarA(new VerConsultasWindow(), "Consultas — Historial de Atenciones", btnNavConsultas, false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al abrir el historial: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void NavegarADetalleConsulta(int consultaId)
        {
            NavegarA(new DetalleConsultaWindow(consultaId), "Consultas — Detalle de Atención", btnNavConsultas, guardarEnHistorial: true);
        }

        private void BtnAbrirRecetas_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new GenerarRecetaWindow(), "Prescripciones — Generar Receta Médica", btnNavRecetas, false);
        }

        private void BtnComparativaFotos_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new ComparativaFotosWindow(), "Consultas — Comparativa de Avance Fotográfico", btnNavComparativa, false);
        }

        private void BtnConfiguracion_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new ConfiguracionWindow(), "Sistema — Configuración", btnNavConfiguracion, false);
        }

        public void BtnAgendaCitas_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new AgendaCitasWindow(), "Agenda — Planificación de Citas", btnNavCitas, false);
        }

        public void BtnContaduria_Click(object sender, RoutedEventArgs e)
        {
            NavegarA(new ContaduriaWindow(), "Finanzas — Contaduría y Facturación", btnNavContaduria, false);
        }
        #endregion

        #region RESPALDO Y RESTAURACIÓN DE BASE DE DATOS

        private void BtnBackup_MouseDown(object sender, MouseButtonEventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "Archivo Zip (*.zip)|*.zip",
                FileName = $"GoMed_Backup_{DateTime.Now:yyyyMMdd_HHmm}.zip",
                Title = "Guardar copia de seguridad"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                string carpetaTemp = Path.Combine(Path.GetTempPath(), $"GoMedBackupTemp_{Guid.NewGuid():N}");

                try
                {
                    Directory.CreateDirectory(carpetaTemp);

                    string rutaDb = RutasApp.RutaBaseDatos;
                    string rutaFotos = RutasApp.CarpetaFotos;
                    string rutaFirmas = RutasApp.CarpetaFirmas;

                    if (File.Exists(rutaDb))
                    {
                        string dbDestinoTemp = Path.Combine(carpetaTemp, "GoMed.db");

                        // Backup nativo de SQLite: seguro incluso con conexiones abiertas o modo WAL
                        using (var origen = new SqliteConnection($"Data Source={rutaDb};Pooling=False"))
                        using (var destino = new SqliteConnection($"Data Source={dbDestinoTemp};Pooling=False"))
                        {
                            origen.Open();
                            destino.Open();
                            origen.BackupDatabase(destino);
                        }
                    }
                    else
                    {
                        MessageBox.Show(
                            "No se encontró la base de datos en la carpeta de datos de GoMed.",
                            "Advertencia",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    if (Directory.Exists(rutaFotos))
                    {
                        RutasApp.CopiarDirectorioRecursivo(
                            rutaFotos,
                            Path.Combine(carpetaTemp, "FotosConsultas"),
                            sobrescribir: true);
                    }

                    if (Directory.Exists(rutaFirmas))
                    {
                        RutasApp.CopiarDirectorioRecursivo(
                            rutaFirmas,
                            Path.Combine(carpetaTemp, "Firmas"),
                            sobrescribir: true);
                    }

                    if (File.Exists(saveFileDialog.FileName))
                        File.Delete(saveFileDialog.FileName);

                    ZipFile.CreateFromDirectory(carpetaTemp, saveFileDialog.FileName);

                    MessageBox.Show(
                        "Copia de seguridad creada exitosamente.\n\nGuarda este archivo .zip en un lugar seguro (Google Drive o un Pendrive).",
                        "Respaldo Exitoso",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Error al crear la copia de seguridad: {ex.Message}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
                finally
                {
                    if (Directory.Exists(carpetaTemp))
                    {
                        try { Directory.Delete(carpetaTemp, true); } catch { }
                    }
                }
            }
        }

        private void BtnRestaurar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var advertencia = MessageBox.Show(
                "¡ATENCIÓN!\n\nRestaurar una copia de seguridad reemplazará TODOS los datos actuales (pacientes, consultas, fotos y recetas).\n\n¿Estás completamente seguro de que deseas continuar?",
                "Confirmar Restauración",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (advertencia != MessageBoxResult.Yes) return;

            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Archivo Zip (*.zip)|*.zip",
                Title = "Seleccionar archivo de copia de seguridad"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                string carpetaTemp = Path.Combine(Path.GetTempPath(), $"GoMedRestoreTemp_{Guid.NewGuid():N}");

                try
                {
                    Directory.CreateDirectory(carpetaTemp);
                    ZipFile.ExtractToDirectory(openFileDialog.FileName, carpetaTemp);

                    // Compatibilidad con respaldos nuevos (GoMed.db) y anteriores (gomed.db)
                    string dbExtraida = Path.Combine(carpetaTemp, "GoMed.db");
                    if (!File.Exists(dbExtraida))
                        dbExtraida = Path.Combine(carpetaTemp, "gomed.db");

                    if (!File.Exists(dbExtraida))
                    {
                        MessageBox.Show(
                            "El archivo ZIP seleccionado no parece ser un respaldo válido de GoMed.",
                            "Error de Archivo",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                        return;
                    }

                    string rutaDb = RutasApp.RutaBaseDatos;
                    string rutaFotos = RutasApp.CarpetaFotos;
                    string rutaFirmas = RutasApp.CarpetaFirmas;

                    SqliteConnection.ClearAllPools();
                    GC.Collect();
                    GC.WaitForPendingFinalizers();

                    // Limpia posibles archivos auxiliares de SQLite para evitar corrupción al restaurar
                    if (File.Exists(rutaDb + "-wal")) File.Delete(rutaDb + "-wal");
                    if (File.Exists(rutaDb + "-shm")) File.Delete(rutaDb + "-shm");

                    File.Copy(dbExtraida, rutaDb, overwrite: true);

                    string fotosExtraidas = Path.Combine(carpetaTemp, "FotosConsultas");
                    if (Directory.Exists(fotosExtraidas))
                    {
                        if (Directory.Exists(rutaFotos)) Directory.Delete(rutaFotos, true);
                        RutasApp.CopiarDirectorioRecursivo(fotosExtraidas, rutaFotos, sobrescribir: true);
                    }

                    string firmasExtraidas = Path.Combine(carpetaTemp, "Firmas");
                    if (Directory.Exists(firmasExtraidas))
                    {
                        if (Directory.Exists(rutaFirmas)) Directory.Delete(rutaFirmas, true);
                        RutasApp.CopiarDirectorioRecursivo(firmasExtraidas, rutaFirmas, sobrescribir: true);
                    }

                    MessageBox.Show(
                        "¡Los datos han sido restaurados con éxito!\n\nLa aplicación se reiniciará automáticamente para cargar la nueva información.",
                        "Restauración Exitosa",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                    if (!string.IsNullOrEmpty(exePath))
                    {
                        System.Diagnostics.Process.Start(exePath);
                    }
                    Application.Current.Shutdown();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Ocurrió un error al restaurar la copia de seguridad:\n\n{ex.Message}\n\nNota: Si el error indica que el archivo está en uso, cerrá la app manualmente y copiá el contenido del ZIP en:\n{RutasApp.CarpetaDatos}",
                        "Error Crítico",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
                finally
                {
                    if (Directory.Exists(carpetaTemp))
                    {
                        try { Directory.Delete(carpetaTemp, true); } catch { }
                    }
                }
            }
        }

        #endregion
    }
}