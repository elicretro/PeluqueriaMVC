using System.ComponentModel.DataAnnotations;
using PeluqueriaCanina.Models;

namespace PeluqueriaCanina.ViewModels
{
    public class PromoverEmpleadoViewModel
    {
        public string? NombreCompleto { get; set; }
        public string? Email { get; set; }
        public bool TieneCuenta { get; set; }
        public bool ExisteEmpleadoConMismoDni { get; set; }

        [Display(Name = "Puesto")]
        [EnumDataType(typeof(TipoPuesto), ErrorMessage = "Seleccioná un puesto válido.")]
        public TipoPuesto Puesto { get; set; } = TipoPuesto.Peluquero;

        [Display(Name = "Especialidad")]
        [EnumDataType(typeof(TipoServicio), ErrorMessage = "Seleccioná una especialidad válida.")]
        public TipoServicio Especialidad { get; set; } = TipoServicio.Peluqueria;

        public bool ConfirmarEliminacionDatosCliente { get; set; }

        [Required(ErrorMessage = "El sueldo es obligatorio.")]
        [Range(1, 5000000, ErrorMessage = "El sueldo debe estar entre 1 y 5.000.000.")]
        [Display(Name = "Sueldo")]
        public decimal Sueldo { get; set; }
    }
}
