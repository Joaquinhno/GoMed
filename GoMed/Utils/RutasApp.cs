using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace GoMed.Utils
{
    public static class RutasApp
    {
        private static string? _carpetaDatos;

        public static string CarpetaDatos => _carpetaDatos ??= CargarCarpetaDatos();
        public static string RutaBaseDatos => Path.Combine(CarpetaDatos, "GoMed.db");
        public static string CarpetaFotos => Path.Combine(CarpetaDatos, "FotosConsultas");
        public static string CarpetaFirmas => Path.Combine(CarpetaDatos, "Firmas");

        public static void Inicializar()
        {
            Directory.CreateDirectory(PreferenciasApp.CarpetaPorDefecto);
            Directory.CreateDirectory(CarpetaDatos);
            Directory.CreateDirectory(CarpetaFotos);
            Directory.CreateDirectory(CarpetaFirmas);

            MigrarDatosLegadosSiCorresponde();
        }

        private static string CargarCarpetaDatos()
        {
            string? carpetaGuardada = PreferenciasApp.CargarCarpetaDatos();

            if (!string.IsNullOrWhiteSpace(carpetaGuardada) && TienePermisoEscritura(carpetaGuardada))
                return carpetaGuardada;

            return PreferenciasApp.CarpetaPorDefecto;
        }

        public static bool TienePermisoEscritura(string carpeta)
        {
            try
            {
                Directory.CreateDirectory(carpeta);
                string prueba = Path.Combine(carpeta, $".test_{Guid.NewGuid():N}.tmp");
                File.WriteAllText(prueba, "ok");
                File.Delete(prueba);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string ResolverRutaFoto(string? rutaGuardada)
        {
            return ResolverRutaEnCarpeta(rutaGuardada, CarpetaFotos);
        }

        public static string ResolverRutaFirma(string? rutaGuardada)
        {
            return ResolverRutaEnCarpeta(rutaGuardada, CarpetaFirmas);
        }

        private static string ResolverRutaEnCarpeta(string? rutaGuardada, string carpetaBase)
        {
            if (string.IsNullOrWhiteSpace(rutaGuardada))
                return string.Empty;

            if (Path.IsPathRooted(rutaGuardada))
            {
                if (File.Exists(rutaGuardada))
                    return rutaGuardada;

                return Path.Combine(carpetaBase, Path.GetFileName(rutaGuardada));
            }

            return Path.Combine(carpetaBase, rutaGuardada);
        }

        public static void CambiarCarpetaDatos(string nuevaCarpeta, bool copiarDatosActuales = true)
        {
            if (!TienePermisoEscritura(nuevaCarpeta))
                throw new UnauthorizedAccessException("Windows no permite escribir en la carpeta seleccionada.");

            string origenDatos = CarpetaDatos;
            if (string.Equals(Path.GetFullPath(origenDatos).TrimEnd('\\'),
                              Path.GetFullPath(nuevaCarpeta).TrimEnd('\\'),
                              StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Directory.CreateDirectory(nuevaCarpeta);
            string nuevaDb = Path.Combine(nuevaCarpeta, "GoMed.db");
            string nuevasFotos = Path.Combine(nuevaCarpeta, "FotosConsultas");
            string nuevasFirmas = Path.Combine(nuevaCarpeta, "Firmas");

            Directory.CreateDirectory(nuevasFotos);
            Directory.CreateDirectory(nuevasFirmas);

            if (copiarDatosActuales)
            {
                SqliteConnection.ClearAllPools();
                GC.Collect();
                GC.WaitForPendingFinalizers();

                if (File.Exists(RutaBaseDatos) && !File.Exists(nuevaDb))
                    File.Copy(RutaBaseDatos, nuevaDb);

                if (Directory.Exists(CarpetaFotos))
                    CopiarDirectorioRecursivo(CarpetaFotos, nuevasFotos, sobrescribir: false);

                if (Directory.Exists(CarpetaFirmas))
                    CopiarDirectorioRecursivo(CarpetaFirmas, nuevasFirmas, sobrescribir: false);
            }

            PreferenciasApp.GuardarCarpetaDatos(nuevaCarpeta);
            _carpetaDatos = nuevaCarpeta;
        }

        public static void CopiarDirectorioRecursivo(string origen, string destino, bool sobrescribir)
        {
            if (!Directory.Exists(origen)) return;

            Directory.CreateDirectory(destino);

            foreach (string archivo in Directory.GetFiles(origen, "*", SearchOption.AllDirectories))
            {
                string relativo = Path.GetRelativePath(origen, archivo);
                string rutaDestino = Path.Combine(destino, relativo);
                Directory.CreateDirectory(Path.GetDirectoryName(rutaDestino)!);

                if (sobrescribir || !File.Exists(rutaDestino))
                    File.Copy(archivo, rutaDestino, sobrescribir);
            }
        }

        private static void MigrarDatosLegadosSiCorresponde()
        {
            string baseExe = System.AppContext.BaseDirectory;

            if (string.Equals(Path.GetFullPath(baseExe).TrimEnd('\\'),
                              Path.GetFullPath(CarpetaDatos).TrimEnd('\\'),
                              StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string dbVieja = Path.Combine(baseExe, "GoMed.db");
            if (File.Exists(dbVieja) && !File.Exists(RutaBaseDatos))
                File.Copy(dbVieja, RutaBaseDatos);

            string fotosViejas = Path.Combine(baseExe, "FotosConsultas");
            if (Directory.Exists(fotosViejas))
                CopiarDirectorioRecursivo(fotosViejas, CarpetaFotos, sobrescribir: false);

            string firmasViejas = Path.Combine(baseExe, "Firmas");
            if (Directory.Exists(firmasViejas))
                CopiarDirectorioRecursivo(firmasViejas, CarpetaFirmas, sobrescribir: false);
        }
    }
}