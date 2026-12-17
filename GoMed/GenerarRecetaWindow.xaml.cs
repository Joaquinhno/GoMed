using GoMed.Models;
using GoMed.Utils;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GoMed
{
    public class MedicamentoReceta
    {
        public string Nombre { get; set; } = "";
        public string Dosis { get; set; } = "";
        public string Instrucciones { get; set; } = "";
    }

    public partial class GenerarRecetaWindow : UserControl
    {
        // ==================== PALETA DEL RECETARIO ====================
        private const string ColorAzulPrimario = "#0084FF";
        private const string ColorAzulClaro = "#56B2FF";
        private const string ColorTextoOscuro = "#1E293B";
        private const string ColorTextoSecundario = "#64748B";
        private const string ColorLineaCampo = "#94A3B8";
        private const string ColorSeparadorSuave = "#E2E8F0";

        public ObservableCollection<MedicamentoReceta> ListaMedicamentos { get; set; }

        public GenerarRecetaWindow()
        {
            InitializeComponent();
            ListaMedicamentos = new ObservableCollection<MedicamentoReceta>();
            dgRecetaTemporal.ItemsSource = ListaMedicamentos;

            CargarListaPacientes();
            QuestPDF.Settings.License = LicenseType.Community;
        }

        private void CargarListaPacientes()
        {
            using (var context = new GoMed.Data.AppContext())
            {
                var pacientes = context.Pacientes
                    .Where(p => p.MedicoID == SesionUsuario.MedicoID)
                    .OrderBy(p => p.Nombre)
                    .ThenBy(p => p.Apellido)
                    .ToList();

                cmbPaciente.ItemsSource = pacientes;
            }
        }

        private Paciente? ObtenerPacienteSeleccionado()
        {
            if (cmbPaciente.SelectedItem is Paciente seleccionado)
                return seleccionado;

            string texto = cmbPaciente.Text.Trim();
            if (!string.IsNullOrEmpty(texto) && cmbPaciente.ItemsSource is System.Collections.Generic.IEnumerable<Paciente> lista)
            {
                return lista.FirstOrDefault(p =>
                    p.NombreCompleto.Equals(texto, StringComparison.OrdinalIgnoreCase));
            }

            return null;
        }

        private void BtnAgregarLista_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMedicamento.Text) || string.IsNullOrWhiteSpace(txtDosis.Text))
            {
                MessageBox.Show("Por favor, complete al menos el nombre y la dosis.", "GoMed", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ListaMedicamentos.Add(new MedicamentoReceta
            {
                Nombre = txtMedicamento.Text.Trim(),
                Dosis = txtDosis.Text.Trim(),
                Instrucciones = txtInstrucciones.Text.Trim()
            });

            txtMedicamento.Clear();
            txtDosis.Clear();
            txtInstrucciones.Clear();
            txtMedicamento.Focus();
        }

        private void BtnQuitarMedicamento_Click(object sender, RoutedEventArgs e)
        {
            if (((FrameworkElement)sender).DataContext is MedicamentoReceta seleccionado)
            {
                ListaMedicamentos.Remove(seleccionado);
            }
        }

        private void BtnLimpiarTodo_Click(object sender, RoutedEventArgs e)
        {
            ListaMedicamentos.Clear();
            txtMedicamento.Clear();
            txtDosis.Clear();
            txtInstrucciones.Clear();
        }

        private void BtnVolverInicio_Click(object sender, RoutedEventArgs e) => MainWindow.Instance?.IrAInicio();

        private void BtnGenerarPDF_Click(object sender, RoutedEventArgs e)
        {
            var paciente = ObtenerPacienteSeleccionado();
            if (paciente == null || ListaMedicamentos.Count == 0)
            {
                MessageBox.Show("Asegúrese de seleccionar un paciente y añadir al menos un medicamento.",
                                "Datos Incompletos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"Receta_{paciente.Apellido}_{DateTime.Now:yyyyMMdd}",
                DefaultExt = ".pdf",
                Filter = "Documento PDF (.pdf)|*.pdf"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                GenerarDocumentoPDF(sfd.FileName, paciente);
                MessageBox.Show("La receta se ha generado correctamente.", "GoMed", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al generar el PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnPrevisualizar_Click(object sender, RoutedEventArgs e)
        {
            var paciente = ObtenerPacienteSeleccionado();
            if (paciente == null || ListaMedicamentos.Count == 0)
            {
                MessageBox.Show("Debe seleccionar un paciente y agregar al menos un medicamento para ver la vista previa.",
                                "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string nombreTemporal = $"Previsualizacion_{paciente.Apellido}_{DateTime.Now:HHmmss}.pdf";
            string rutaTemporal = Path.Combine(Path.GetTempPath(), nombreTemporal);

            try
            {
                GenerarDocumentoPDF(rutaTemporal, paciente);

                var proceso = new System.Diagnostics.ProcessStartInfo(rutaTemporal)
                {
                    UseShellExecute = true
                };
                System.Diagnostics.Process.Start(proceso);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo abrir la previsualización: {ex.Message}",
                                "Error de Sistema", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerarDocumentoPDF(string ruta, Paciente paciente)
        {
            Medico? medico;
            using (var context = new GoMed.Data.AppContext())
            {
                medico = context.Medicos.FirstOrDefault(m => m.MedicoID == SesionUsuario.MedicoID);
            }

            // Encabezado: nombre y apellido desde BD (con fallback a la sesión)
            (string prefijoYNombre, string apellidoMedico) = medico != null
                ? FormatearNombreDoctor(medico.Nombre, medico.Apellido)
                : SepararNombreDoctor(SesionUsuario.NombreCompleto ?? string.Empty);

            string especialidadPdf = !string.IsNullOrWhiteSpace(medico?.Especialidad)
                ? medico.Especialidad.Trim()
                : "MEDICINA GENERAL";

            string matriculaLimpia = medico?.Matricula?.Trim() ?? string.Empty;
            bool mostrarMatricula = !string.IsNullOrWhiteSpace(matriculaLimpia) &&
                                    !matriculaLimpia.Equals("Pendiente", StringComparison.OrdinalIgnoreCase);

            string subtituloEncabezado = mostrarMatricula
                ? $"{especialidadPdf.ToUpperInvariant()}  •  M.P. {matriculaLimpia}"
                : especialidadPdf.ToUpperInvariant();

            // Pie de página: datos del consultorio configurados por el médico
            string consultorioPdf = !string.IsNullOrWhiteSpace(medico?.NombreConsultorio)
                ? medico.NombreConsultorio.Trim()
                : "CONSULTORIO MÉDICO";

            string direccionPdf = medico?.DireccionConsultorio?.Trim() ?? string.Empty;
            string telefonoPdf = medico?.TelefonoConsultorio?.Trim() ?? string.Empty;

            // Firma digital leída en memoria para evitar bloqueos de archivo en Windows
            string rutaFirma = ObtenerRutaFirmaMedico(SesionUsuario.MedicoID, medico?.RutaFirmaImagen);
            byte[]? firmaBytes = (!string.IsNullOrEmpty(rutaFirma) && File.Exists(rutaFirma))
                ? File.ReadAllBytes(rutaFirma)
                : null;

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A5);
                    page.Margin(0);
                    page.PageColor(QuestPDF.Helpers.Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Segoe UI").FontColor(ColorTextoOscuro));

                    // Barras decorativas azules en los bordes laterales inferiores
                    page.Background().AlignBottom().Row(bgRow =>
                    {
                        bgRow.ConstantItem(6).Height(115).Svg(SvgBarraLateralIzquierda).FitArea();
                        bgRow.RelativeItem();
                        bgRow.ConstantItem(6).Height(115).Svg(SvgBarraLateralDerecha).FitArea();
                    });

                    // ==================== ENCABEZADO ====================
                    page.Header().Column(headerCol =>
                    {
                        headerCol.Item().PaddingHorizontal(28).PaddingTop(22).PaddingBottom(14).Row(row =>
                        {
                            row.RelativeItem().AlignMiddle().Column(col =>
                            {
                                col.Item().Text(t =>
                                {
                                    t.Span(prefijoYNombre).FontSize(21).Bold().FontColor(ColorAzulPrimario);
                                    if (!string.IsNullOrEmpty(apellidoMedico))
                                    {
                                        t.Span(" " + apellidoMedico).FontSize(21).Light().FontColor(ColorAzulClaro);
                                    }
                                });

                                col.Item().PaddingTop(3)
                                    .Text(subtituloEncabezado)
                                    .FontSize(8)
                                    .FontColor(ColorTextoSecundario)
                                    .LetterSpacing(0.16f);
                            });

                            row.ConstantItem(74).Height(62).AlignRight().AlignMiddle()
                                .Svg(SvgCaduceo).FitArea();
                        });

                        // Línea divisoria azul degradada de borde a borde
                        headerCol.Item().Height(3).Svg(SvgLineaHorizontalAzul).FitArea();
                    });

                    // ==================== CONTENIDO PRINCIPAL ====================
                    page.Content().PaddingHorizontal(28).PaddingTop(20).PaddingBottom(14).Column(col =>
                    {
                        // Únicos campos superiores: Paciente y Fecha
                        col.Item().Row(row =>
                        {
                            row.AutoItem().AlignBottom().PaddingRight(6)
                                .Text("Paciente:")
                                .FontSize(9.5f)
                                .SemiBold()
                                .FontColor(ColorTextoSecundario);

                            row.RelativeItem(3.2f)
                                .BorderBottom(1)
                                .BorderColor(ColorLineaCampo)
                                .PaddingBottom(2)
                                .PaddingHorizontal(4)
                                .Text($"{paciente.Nombre} {paciente.Apellido}")
                                .FontSize(10.5f)
                                .SemiBold()
                                .FontColor(ColorTextoOscuro);

                            row.ConstantItem(16);

                            row.AutoItem().AlignBottom().PaddingRight(6)
                                .Text("Fecha:")
                                .FontSize(9.5f)
                                .SemiBold()
                                .FontColor(ColorTextoSecundario);

                            row.RelativeItem(1.3f)
                                .BorderBottom(1)
                                .BorderColor(ColorLineaCampo)
                                .PaddingBottom(2)
                                .PaddingHorizontal(4)
                                .AlignCenter()
                                .Text(DateTime.Now.ToString("dd/MM/yyyy"))
                                .FontSize(10)
                                .FontColor(ColorTextoOscuro);
                        });

                        // Cuerpo de la prescripción (sin símbolo Rx)
                        col.Item().PaddingTop(24).Column(medsCol =>
                        {
                            medsCol.Spacing(12);

                            foreach (var med in ListaMedicamentos)
                            {
                                medsCol.Item()
                                    .BorderBottom(0.75f)
                                    .BorderColor(ColorSeparadorSuave)
                                    .PaddingBottom(10)
                                    .Column(itemCol =>
                                    {
                                        itemCol.Item().Row(medRow =>
                                        {
                                            medRow.RelativeItem(3)
                                                .Text(med.Nombre)
                                                .FontSize(11)
                                                .SemiBold()
                                                .FontColor(ColorTextoOscuro);

                                            medRow.RelativeItem(1.4f)
                                                .AlignRight()
                                                .Text(med.Dosis)
                                                .FontSize(10)
                                                .FontColor(ColorTextoSecundario);
                                        });

                                        if (!string.IsNullOrWhiteSpace(med.Instrucciones))
                                        {
                                            itemCol.Item().PaddingTop(4)
                                                .Text(med.Instrucciones)
                                                .FontSize(9)
                                                .Italic()
                                                .FontColor(ColorTextoSecundario);
                                        }
                                    });
                            }
                        });
                    });

                    // ==================== FIRMA Y PIE DE PÁGINA ====================
                    page.Footer().Column(footerCol =>
                    {
                        // Bloque de firma alineado a la derecha
                        footerCol.Item().PaddingHorizontal(28).PaddingBottom(16).AlignRight().Width(130).Column(firmaCol =>
                        {
                            if (firmaBytes != null)
                            {
                                firmaCol.Item().Height(44).AlignCenter().Image(firmaBytes).FitArea();
                            }
                            else
                            {
                                firmaCol.Item().Height(26);
                            }

                            firmaCol.Item()
                                .BorderTop(1)
                                .BorderColor(ColorLineaCampo)
                                .PaddingTop(4)
                                .AlignCenter()
                                .Text("Firma")
                                .FontSize(9)
                                .FontColor(ColorTextoSecundario);
                        });

                        // Línea divisoria azul inferior de borde a borde
                        footerCol.Item().Height(3).Svg(SvgLineaHorizontalAzul).FitArea();

                        // Barra inferior: Nombre del consultorio + Dirección + Teléfono
                        footerCol.Item().PaddingHorizontal(20).PaddingVertical(11).Row(infoRow =>
                        {
                            infoRow.RelativeItem(1.1f).AlignMiddle()
                                .Text(consultorioPdf.ToUpperInvariant())
                                .FontSize(8)
                                .FontColor(ColorTextoSecundario)
                                .LetterSpacing(0.12f);

                            if (!string.IsNullOrEmpty(direccionPdf))
                            {
                                infoRow.ConstantItem(8);

                                infoRow.RelativeItem(1.6f).AlignMiddle().Row(dirRow =>
                                {
                                    dirRow.ConstantItem(10).Height(10).AlignMiddle()
                                        .Svg(SvgIconoUbicacion).FitArea();
                                    dirRow.RelativeItem().PaddingLeft(4).AlignMiddle()
                                        .Text(direccionPdf)
                                        .FontSize(7.5f)
                                        .FontColor(ColorTextoSecundario);
                                });
                            }

                            if (!string.IsNullOrEmpty(telefonoPdf))
                            {
                                infoRow.ConstantItem(8);

                                infoRow.ConstantItem(94).AlignMiddle().Row(telRow =>
                                {
                                    telRow.ConstantItem(10).Height(10).AlignMiddle()
                                        .Svg(SvgIconoTelefono).FitArea();
                                    telRow.RelativeItem().PaddingLeft(4).AlignMiddle()
                                        .Text(telefonoPdf)
                                        .FontSize(7.5f)
                                        .FontColor(ColorTextoSecundario);
                                });
                            }
                        });
                    });
                });
            }).GeneratePdf(ruta);
        }

        private static (string PrefijoYNombre, string Apellido) FormatearNombreDoctor(string nombre, string apellido)
        {
            string nombreLimpio = nombre.Trim();
            string prefijo = "Dr.";

            if (nombreLimpio.StartsWith("Dra.", StringComparison.OrdinalIgnoreCase))
            {
                prefijo = "Dra.";
                nombreLimpio = nombreLimpio.Substring(4).Trim();
            }
            else if (nombreLimpio.StartsWith("Dr.", StringComparison.OrdinalIgnoreCase))
            {
                nombreLimpio = nombreLimpio.Substring(3).Trim();
            }

            string prefijoYNombre = string.IsNullOrEmpty(nombreLimpio) ? prefijo : $"{prefijo} {nombreLimpio}";
            return (prefijoYNombre, apellido.Trim());
        }

        private static (string PrefijoYNombre, string Apellido) SepararNombreDoctor(string nombreCompleto)
        {
            string limpio = nombreCompleto.Trim();
            string prefijo = "Dr.";

            if (limpio.StartsWith("Dra.", StringComparison.OrdinalIgnoreCase))
            {
                prefijo = "Dra.";
                limpio = limpio.Substring(4).Trim();
            }
            else if (limpio.StartsWith("Dr.", StringComparison.OrdinalIgnoreCase))
            {
                limpio = limpio.Substring(3).Trim();
            }

            var partes = limpio.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length == 0)
                return (prefijo, string.Empty);
            if (partes.Length == 1)
                return ($"{prefijo} {partes[0]}", string.Empty);

            return ($"{prefijo} {partes[0]}", string.Join(" ", partes.Skip(1)));
        }

        private string ObtenerRutaFirmaMedico(int usuarioId, string? rutaFirmaGuardada)
        {
            if (!string.IsNullOrWhiteSpace(rutaFirmaGuardada))
            {
                string resuelta = RutasApp.ResolverRutaFirma(rutaFirmaGuardada);
                if (File.Exists(resuelta))
                    return resuelta;
            }

            // Compatibilidad con firmas guardadas por convención de nombre
            string[] extensiones = { ".png", ".jpg", ".jpeg" };
            foreach (string ext in extensiones)
            {
                string candidata = Path.Combine(RutasApp.CarpetaFirmas, $"firma_{usuarioId}{ext}");
                if (File.Exists(candidata))
                    return candidata;
            }

            return string.Empty;
        }

        // ==================== RECURSOS VECTORIALES SVG ====================

        private const string SvgLineaHorizontalAzul = @"
<svg width='420' height='3' viewBox='0 0 420 3' xmlns='http://www.w3.org/2000/svg'>
  <defs>
    <linearGradient id='hGrad' x1='0%' y1='0%' x2='100%' y2='0%'>
      <stop offset='0%' stop-color='#00B8FF'/>
      <stop offset='100%' stop-color='#0066FF'/>
    </linearGradient>
  </defs>
  <rect x='0' y='0' width='420' height='3' fill='url(#hGrad)'/>
</svg>";

        private const string SvgBarraLateralIzquierda = @"
<svg width='6' height='115' viewBox='0 0 6 115' xmlns='http://www.w3.org/2000/svg'>
  <defs>
    <linearGradient id='lGrad' x1='0%' y1='0%' x2='0%' y2='100%'>
      <stop offset='0%' stop-color='#2563EB'/>
      <stop offset='100%' stop-color='#0044FF'/>
    </linearGradient>
  </defs>
  <rect x='0' y='0' width='6' height='115' fill='url(#lGrad)'/>
</svg>";

        private const string SvgBarraLateralDerecha = @"
<svg width='6' height='115' viewBox='0 0 6 115' xmlns='http://www.w3.org/2000/svg'>
  <defs>
    <linearGradient id='rGrad' x1='0%' y1='0%' x2='0%' y2='100%'>
      <stop offset='0%' stop-color='#00C6FF'/>
      <stop offset='100%' stop-color='#007BFF'/>
    </linearGradient>
  </defs>
  <rect x='0' y='0' width='6' height='115' fill='url(#rGrad)'/>
</svg>";

        private const string SvgCaduceo = @"
<svg width='120' height='105' viewBox='0 0 120 105' xmlns='http://www.w3.org/2000/svg'>
  <defs>
    <linearGradient id='cadGrad' x1='0%' y1='0%' x2='0%' y2='100%'>
      <stop offset='0%' stop-color='#00C2FF'/>
      <stop offset='55%' stop-color='#0084FF'/>
      <stop offset='100%' stop-color='#0055EE'/>
    </linearGradient>
  </defs>
  <circle cx='60' cy='10' r='5.5' fill='url(#cadGrad)'/>
  <rect x='57.5' y='14' width='5' height='84' rx='2.5' fill='url(#cadGrad)'/>
  <path d='M56,22 C42,10 20,12 5,18 C11,26 21,30 31,30 L17,36 C26,41 37,40 44,37 L29,44 C38,47 48,44 56,37 Z' fill='url(#cadGrad)'/>
  <path d='M64,22 C78,10 100,12 115,18 C109,26 99,30 89,30 L103,36 C94,41 83,40 76,37 L91,44 C82,47 72,44 64,37 Z' fill='url(#cadGrad)'/>
  <path d='M44,36 C37,45 77,48 77,58 C77,67 45,69 45,77 C45,84 56,88 60,94'
        fill='none' stroke='url(#cadGrad)' stroke-width='5.2' stroke-linecap='round'/>
  <path d='M76,36 C83,45 43,48 43,58 C43,67 75,69 75,77 C75,84 64,88 60,94'
        fill='none' stroke='url(#cadGrad)' stroke-width='5.2' stroke-linecap='round'/>
</svg>";

        private const string SvgIconoUbicacion = @"
<svg width='24' height='24' viewBox='0 0 24 24' xmlns='http://www.w3.org/2000/svg'>
  <path d='M12,2 C8.13,2 5,5.13 5,9 C5,14.25 12,22 12,22 C12,22 19,14.25 19,9 C19,5.13 15.87,2 12,2 Z M12,11.5 C10.62,11.5 9.5,10.38 9.5,9 C9.5,7.62 10.62,6.5 12,6.5 C13.38,6.5 14.5,7.62 14.5,9 C14.5,10.38 13.38,11.5 12,11.5 Z' fill='#1E3A5F'/>
</svg>";

        private const string SvgIconoTelefono = @"
<svg width='24' height='24' viewBox='0 0 24 24' xmlns='http://www.w3.org/2000/svg'>
  <path d='M6.62,10.79 C8.06,13.62 10.38,15.94 13.21,17.38 L15.41,15.18 C15.69,14.9 16.08,14.82 16.43,14.93 C17.55,15.3 18.75,15.5 20,15.5 C20.55,15.5 21,15.95 21,16.5 V20 C21,20.55 20.55,21 20,21 C10.61,21 3,13.39 3,4 C3,3.45 3.45,3 4,3 H7.5 C8.05,3 8.5,3.45 8.5,4 C8.5,5.25 8.7,6.45 9.07,7.57 C9.18,7.92 9.1,8.31 8.82,8.59 L6.62,10.79 Z' fill='#1E3A5F'/>
</svg>";
    }
}