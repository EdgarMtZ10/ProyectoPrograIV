using System.ComponentModel.DataAnnotations;

namespace WebCliente.Models
{
    public class RegistroClienteViewModel
    {
        // Mismas reglas que Validador.cs de WsAutenticacion.

        [Required(ErrorMessage = "La identificación es obligatoria.")]
        [RegularExpression(@"^([0-9]{9}|[0-9]{10})$",
            ErrorMessage = "La identificación debe tener 9 o 10 dígitos.")]
        [Display(Name = "Identificación")]
        public string Identificacion { get; set; }

        // Solo letras y espacios entre palabras, máximo 20 letras (los espacios no cuentan).
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [RegularExpression(@"^(?=(?:\s*[A-Za-zÁÉÍÓÚáéíóúÑñÜü]){1,20}\s*$)\s*[A-Za-zÁÉÍÓÚáéíóúÑñÜü]+(?: [A-Za-zÁÉÍÓÚáéíóúÑñÜü]+)*\s*$",
            ErrorMessage = "El nombre solo puede contener letras y espacios (máximo 20 letras).")]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "El primer apellido es obligatorio.")]
        [RegularExpression(@"^(?=(?:\s*[A-Za-zÁÉÍÓÚáéíóúÑñÜü]){1,20}\s*$)\s*[A-Za-zÁÉÍÓÚáéíóúÑñÜü]+(?: [A-Za-zÁÉÍÓÚáéíóúÑñÜü]+)*\s*$",
            ErrorMessage = "El primer apellido solo puede contener letras y espacios (máximo 20 letras).")]
        [Display(Name = "Primer apellido")]
        public string PrimerApellido { get; set; }

        [Required(ErrorMessage = "El segundo apellido es obligatorio.")]
        [RegularExpression(@"^(?=(?:\s*[A-Za-zÁÉÍÓÚáéíóúÑñÜü]){1,20}\s*$)\s*[A-Za-zÁÉÍÓÚáéíóúÑñÜü]+(?: [A-Za-zÁÉÍÓÚáéíóúÑñÜü]+)*\s*$",
            ErrorMessage = "El segundo apellido solo puede contener letras y espacios (máximo 20 letras).")]
        [Display(Name = "Segundo apellido")]
        public string SegundoApellido { get; set; }

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$",
            ErrorMessage = "Ingrese un correo válido.")]
        [StringLength(100, ErrorMessage = "El correo admite máximo 100 caracteres.")]
        [Display(Name = "Correo electrónico")]
        public string Correo { get; set; }

        [Required(ErrorMessage = "El usuario es obligatorio.")]
        [StringLength(50, ErrorMessage = "El usuario admite máximo 50 caracteres.")]
        [RegularExpression(@"^\S+$",
            ErrorMessage = "El usuario no puede contener espacios.")]
        [Display(Name = "Usuario")]
        public string Usuario { get; set; }

        // Exactamente 14: mayúscula, minúscula, número y un carácter especial.
        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(14, MinimumLength = 14,
            ErrorMessage = "La contraseña debe tener exactamente 14 caracteres.")]
        [RegularExpression(
            @"^(?=.*[A-ZÁÉÍÓÚÑÜ])(?=.*[a-záéíóúñü])(?=.*\d)(?=.*[^A-Za-zÁÉÍÓÚÑÜáéíóúñü0-9\s]).{14}$",
            ErrorMessage = "Debe incluir mayúscula, minúscula, número y símbolo.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Contrasena { get; set; }

        [Required(ErrorMessage = "Debe confirmar la contraseña.")]
        [Compare("Contrasena",
            ErrorMessage = "Las contraseñas no coinciden.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar contraseña")]
        public string ConfirmarContrasena { get; set; }
    }
}