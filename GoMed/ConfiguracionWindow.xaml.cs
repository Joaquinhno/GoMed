using GoMed.Utils;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace GoMed
{
    public partial class ConfiguracionWindow : UserControl
    {
        private readonly int _medicoId;

        public ConfiguracionWindow()
        {
            InitializeComponent();
            _medicoId = SesionUsuario.MedicoID;

            cmbEspecialidad.ItemsSource = ListasEstaticas.EspecialidadesMedicas;
            txtCarpetaDatos.Text = RutasApp.CarpetaDatos;

            CargarDatosMedico();
        }

        private void CargarDatosMedico()
        {
            try
            {
                using var context = new GoMed.Data.AppContext();
                var medico = context.Medicos.FirstOrDefault(m => m.MedicoID == _medicoId);
                if (medico == null) return;

                txtNombre.Text = medico.Nombre;
                txtApellido.Text = medico.Apellido;
                cmbEspecialidad.Text = medico.Especialidad;
                txtMatricula.Text = medico.Matricula;
                txtNombreConsultorio.Text = medico.NombreConsultorio ?? string.Empty;
                txtCuit.Text = medico.CUIT ?? string.Empty;
                txtDireccion.Text = medico.DireccionConsultorio ?? string.Empty;
                txtTelefono.Text = medico.TelefonoConsultorio ?? string.Empty;
                txtEmailConsultorio.Text = medico.EmailConsultorio ?? string.Empty;
                txtValorConsulta.Text = medico.ValorConsultaDefecto.ToString("0.##", CultureInfo.InvariantCulture);

                MostrarVistaPreviaFirma(ResolverRutaFirmaActual(medico.RutaFirmaImagen));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar la configuración: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnGuardarDatos_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(txtApellido.Text))
            {
                MessageBox.Show("El nombre y el apellido son obligatorios.", "Datos incompletos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal valorConsulta = 0;
            string textoValor = txtValorConsulta.Text.Trim();
            if (!string.IsNullOrEmpty(textoValor))
            {
                if (!decimal.TryParse(textoValor.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out valorConsulta) || valorConsulta < 0)
                {
                    MessageBox.Show("Ingresá un valor de consulta válido (solo números positivos).", "Valor inválido", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtValorConsulta.Focus();
                    return;
                }
            }

            try
            {
                using var context = new GoMed.Data.AppContext();
                var medico = context.Medicos.FirstOrDefault(m => m.MedicoID == _medicoId);
                if (medico == null) return;

                medico.Nombre = txtNombre.Text.Trim();
                medico.Apellido = txtApellido.Text.Trim();
                medico.Especialidad = string.IsNullOrWhiteSpace(cmbEspecialidad.Text) ? "Medicina General" : cmbEspecialidad.Text.Trim();
                medico.Matricula = txtMatricula.Text.Trim();
                medico.NombreConsultorio = string.IsNullOrWhiteSpace(txtNombreConsultorio.Text) ? null : txtNombreConsultorio.Text.Trim();
                medico.CUIT = string.IsNullOrWhiteSpace(txtCuit.Text) ? null : txtCuit.Text.Trim();
                medico.DireccionConsultorio = string.IsNullOrWhiteSpace(txtDireccion.Text) ? null : txtDireccion.Text.Trim();
                medico.TelefonoConsultorio = string.IsNullOrWhiteSpace(txtTelefono.Text) ? null : txtTelefono.Text.Trim();
                medico.EmailConsultorio = string.IsNullOrWhiteSpace(txtEmailConsultorio.Text) ? null : txtEmailConsultorio.Text.Trim();
                medico.ValorConsultaDefecto = valorConsulta;

                context.SaveChanges();

                SesionUsuario.NombreCompleto = $"{medico.Nombre} {medico.Apellido}";
                MainWindow.Instance?.ActualizarNombreDoctor();

                MessageBox.Show("Datos guardados correctamente.", "Configuración", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudieron guardar los cambios: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #region GESTIÓN DE FIRMA DIGITAL

        private string ResolverRutaFirmaActual(string? rutaGuardadaEnDb)
        {
            if (!string.IsNullOrWhiteSpace(rutaGuardadaEnDb))
            {
                string resuelta = RutasApp.ResolverRutaFirma(rutaGuardadaEnDb);
                if (File.Exists(resuelta))
                    return resuelta;
            }

            // Compatibilidad con firmas guardadas antes por convención de nombre
            string convencional = Path.Combine(RutasApp.CarpetaFirmas, $"firma_{_medicoId}.png");
            return File.Exists(convencional) ? convencional : string.Empty;
        }

        private void MostrarVistaPreviaFirma(string rutaCompleta)
        {
            if (string.IsNullOrEmpty(rutaCompleta) || !File.Exists(rutaCompleta))
            {
                imgFirmaPreview.Source = null;
                txtSinFirma.Visibility = Visibility.Visible;
                btnQuitarFirma.IsEnabled = false;
                return;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(rutaCompleta);
                using var ms = new MemoryStream(bytes);

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = ms;
                bmp.EndInit();
                bmp.Freeze();

                imgFirmaPreview.Source = bmp;
                txtSinFirma.Visibility = Visibility.Collapsed;
                btnQuitarFirma.IsEnabled = true;
            }
            catch
            {
                imgFirmaPreview.Source = null;
                txtSinFirma.Visibility = Visibility.Visible;
                btnQuitarFirma.IsEnabled = false;
            }
        }

        private void BtnSubirFirma_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Seleccionar imagen de firma",
                Filter = "Imágenes (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                Directory.CreateDirectory(RutasApp.CarpetaFirmas);

                string extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
                string nombreArchivo = $"firma_{_medicoId}{extension}";
                string rutaDestino = Path.Combine(RutasApp.CarpetaFirmas, nombreArchivo);

                using var context = new GoMed.Data.AppContext();
                var medico = context.Medicos.FirstOrDefault(m => m.MedicoID == _medicoId);
                if (medico == null) return;

                // Si antes había una firma con otra extensión (ej. .jpg y ahora sube .png), la limpia
                string rutaAnterior = ResolverRutaFirmaActual(medico.RutaFirmaImagen);
                if (!string.IsNullOrEmpty(rutaAnterior) &&
                    File.Exists(rutaAnterior) &&
                    !string.Equals(rutaAnterior, rutaDestino, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(rutaAnterior);
                }

                File.Copy(dialog.FileName, rutaDestino, overwrite: true);

                // Guardamos solo el nombre del archivo (ruta relativa a RutasApp.CarpetaFirmas)
                medico.RutaFirmaImagen = nombreArchivo;
                context.SaveChanges();

                MostrarVistaPreviaFirma(rutaDestino);
                MessageBox.Show("Firma actualizada correctamente.", "Firma Digital", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo cargar la firma: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnQuitarFirma_Click(object sender, RoutedEventArgs e)
        {
            var confirmar = MessageBox.Show(
                "¿Seguro que querés eliminar la firma digital actual?",
                "Confirmar",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmar != MessageBoxResult.Yes) return;

            try
            {
                using var context = new GoMed.Data.AppContext();
                var medico = context.Medicos.FirstOrDefault(m => m.MedicoID == _medicoId);
                if (medico == null) return;

                string rutaActual = ResolverRutaFirmaActual(medico.RutaFirmaImagen);
                if (!string.IsNullOrEmpty(rutaActual) && File.Exists(rutaActual))
                {
                    File.Delete(rutaActual);
                }

                medico.RutaFirmaImagen = null;
                context.SaveChanges();

                MostrarVistaPreviaFirma(string.Empty);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo quitar la firma: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region CARPETA DE DATOS

        private void BtnAbrirCarpeta_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Directory.CreateDirectory(RutasApp.CarpetaDatos);
                Process.Start(new ProcessStartInfo("explorer.exe", RutasApp.CarpetaDatos)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo abrir la carpeta: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCambiarCarpeta_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Seleccionar carpeta para los datos de GoMed",
                InitialDirectory = RutasApp.CarpetaDatos,
                Multiselect = false
            };

            if (dialog.ShowDialog() != true) return;

            string nuevaCarpeta = dialog.FolderName;

            if (string.Equals(
                Path.GetFullPath(nuevaCarpeta).TrimEnd('\\'),
                Path.GetFullPath(RutasApp.CarpetaDatos).TrimEnd('\\'),
                StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Esa ya es la carpeta de datos activa.", "Información", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Aviso preventivo si la ruta parece estar sincronizada en la nube
            string rutaLower = nuevaCarpeta.ToLowerInvariant();
            if (rutaLower.Contains("onedrive") || rutaLower.Contains("google drive") || rutaLower.Contains("dropbox"))
            {
                var avisoNube = MessageBox.Show(
                    "La carpeta elegida parece estar sincronizada en la nube (OneDrive/Google Drive/Dropbox).\n\nGuardar una base de datos SQLite en carpetas sincronizadas puede causar bloqueos o conflictos. ¿Querés usarla de todos modos?",
                    "Advertencia de sincronización",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (avisoNube != MessageBoxResult.Yes) return;
            }

            var confirmar = MessageBox.Show(
                $"Se copiarán tus datos actuales (si no existen todavía en el destino) hacia:\n\n{nuevaCarpeta}\n\nAl finalizar, GoMed se reiniciará automáticamente para usar la nueva ubicación. ¿Deseás continuar?",
                "Cambiar carpeta de datos",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmar != MessageBoxResult.Yes) return;

            try
            {
                RutasApp.CambiarCarpetaDatos(nuevaCarpeta, copiarDatosActuales: true);

                MessageBox.Show(
                    "La carpeta de datos se cambió correctamente.\n\nGoMed se reiniciará ahora para aplicar los cambios.",
                    "Cambio exitoso",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                var exePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath))
                {
                    Process.Start(exePath);
                }
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo cambiar la carpeta de datos:\n\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        private void BtnVolverInicio_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Instance?.IrAInicio();
        }
    }
}