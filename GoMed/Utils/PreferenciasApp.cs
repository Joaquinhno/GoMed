using System;
using System.IO;
using System.Text.Json;

namespace GoMed.Utils
{
    public static class PreferenciasApp
    {
        private class DatosPreferencias
        {
            public bool EsModoOscuro { get; set; } = false;
        }

        private static readonly string CarpetaConfig = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GoMed");

        private static readonly string RutaArchivo = Path.Combine(CarpetaConfig, "preferencias.json");

        public static bool CargarModoOscuro()
        {
            try
            {
                if (!File.Exists(RutaArchivo))
                    return false;

                string json = File.ReadAllText(RutaArchivo);
                var datos = JsonSerializer.Deserialize<DatosPreferencias>(json);
                return datos?.EsModoOscuro ?? false;
            }
            catch
            {
                return false;
            }
        }

        public static void GuardarModoOscuro(bool esModoOscuro)
        {
            try
            {
                Directory.CreateDirectory(CarpetaConfig);

                DatosPreferencias datos = new();
                if (File.Exists(RutaArchivo))
                {
                    try
                    {
                        string existente = File.ReadAllText(RutaArchivo);
                        datos = JsonSerializer.Deserialize<DatosPreferencias>(existente) ?? new DatosPreferencias();
                    }
                    catch
                    {
                        datos = new DatosPreferencias();
                    }
                }

                datos.EsModoOscuro = esModoOscuro;

                string json = JsonSerializer.Serialize(datos, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(RutaArchivo, json);
            }
            catch
            {
                // Si no se puede escribir en disco, la app sigue funcionando con normalidad
            }
        }
    }
}