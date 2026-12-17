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
            public string? CarpetaDatos { get; set; } = null;
        }

        public static readonly string CarpetaPorDefecto = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GoMed");

        private static readonly string RutaArchivo = Path.Combine(CarpetaPorDefecto, "preferencias.json");

        public static bool CargarModoOscuro()
        {
            return LeerPreferencias().EsModoOscuro;
        }

        public static void GuardarModoOscuro(bool esModoOscuro)
        {
            ActualizarPreferencias(d => d.EsModoOscuro = esModoOscuro);
        }

        public static string? CargarCarpetaDatos()
        {
            return LeerPreferencias().CarpetaDatos;
        }

        public static void GuardarCarpetaDatos(string? carpetaDatos)
        {
            ActualizarPreferencias(d => d.CarpetaDatos = carpetaDatos);
        }

        private static DatosPreferencias LeerPreferencias()
        {
            try
            {
                if (!File.Exists(RutaArchivo))
                    return new DatosPreferencias();

                string json = File.ReadAllText(RutaArchivo);
                return JsonSerializer.Deserialize<DatosPreferencias>(json) ?? new DatosPreferencias();
            }
            catch
            {
                return new DatosPreferencias();
            }
        }

        private static void ActualizarPreferencias(Action<DatosPreferencias> modificar)
        {
            try
            {
                Directory.CreateDirectory(CarpetaPorDefecto);

                var datos = LeerPreferencias();
                modificar(datos);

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