using System.ComponentModel.DataAnnotations;

namespace WebCliente.Models
{
    public class EditarClienteViewModel
    {
        // Mismas reglas que Validador.cs de WsAutenticacion.

        // Solo se muestra: el controlador usa siempre SesionWeb.Id.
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

        // Opcional: si queda vacía se conserva la contraseña actual.
        // Si se escribe, exactamente 14: mayúscula, minúscula, número y un carácter especial.
        [StringLength(14, MinimumLength = 14,
            ErrorMessage = "La contraseña debe tener exactamente 14 caracteres.")]
        [RegularExpression(
            @"^(?=.*\p{Lu})(?=.*\p{Ll})(?=.*\p{Nd})(?=.*[^\p{L}\p{Nd}\s]).{14}$",
            ErrorMessage = "Debe incluir mayúscula, minúscula, número y símbolo.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña (opcional)")]
        public string NuevaContrasena { get; set; }

        [Compare("NuevaContrasena",
            ErrorMessage = "Las contraseñas no coinciden.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar nueva contraseña")]
        public string ConfirmarContrasena { get; set; }

        // ---------- Datos de facturación (MySQL) ----------
      

        public bool TieneFacturacion { get; set; }

        [RegularExpression(@"^\s*[A-Za-z]{2}\s*$",
            ErrorMessage = "País: código de 2 letras (por ejemplo CR).")]
        [Display(Name = "País")]
        public string Pais { get; set; }

        [RegularExpression(@"^\s*(\+?506[ -]?)?[245678]\d{3}[ -]?\d{4}\s*$",
            ErrorMessage = "Teléfono: 8 dígitos y debe empezar con 2, 4, 5, 6, 7 u 8.")]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; }

        [StringLength(150, ErrorMessage = "Dirección: máximo 150 caracteres.")]
        [Display(Name = "Dirección")]
        public string Direccion { get; set; }
    }
}