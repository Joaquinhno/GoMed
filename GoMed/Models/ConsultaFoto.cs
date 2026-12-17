using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using GoMed.Utils;

namespace GoMed.Models
{
    public class ConsultaFoto
    {
        [Key]
        public int ConsultaFotoID { get; set; }

        // Almacena solo el nombre/ruta relativa dentro de RutasApp.CarpetaFotos
        public string RutaFoto { get; set; } = null!;

        // Propiedad calculada en memoria para cargar la imagen desde la carpeta activa
        [NotMapped]
        public string RutaFotoCompleta => RutasApp.ResolverRutaFoto(RutaFoto);

        // CLAVE FORANEA
        public int ConsultaId { get; set; }

        [ForeignKey("ConsultaId")]
        public virtual Consulta Consulta { get; set; } = null!;
    }
}