using System.ComponentModel.DataAnnotations;

namespace JournalApp.Models
{
    // Data Transfer Objects for PIN-based security operations.
    // Following local-first device security principles.

    public class SetJournalPinDto
    {
        [Required(ErrorMessage = "PIN is required")]
        [StringLength(6, MinimumLength = 4, ErrorMessage = "PIN must be between 4 and 6 digits")]
        [RegularExpression(@"^[0-9]+$", ErrorMessage = "PIN must contain only numbers")]
        public string Pin { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm PIN is required")]
        [Compare("Pin", ErrorMessage = "PINs do not match")]
        public string ConfirmPin { get; set; } = string.Empty;
    }

    public class VerifyJournalPinDto
    {
        [Required(ErrorMessage = "PIN is required")]
        public string Pin { get; set; } = string.Empty;
    }

    public class ChangePinDto
    {
        [Required(ErrorMessage = "Current PIN is required")]
        public string CurrentPin { get; set; } = string.Empty;

        [Required(ErrorMessage = "New PIN is required")]
        [StringLength(6, MinimumLength = 4, ErrorMessage = "PIN must be between 4 and 6 digits")]
        [RegularExpression(@"^[0-9]+$", ErrorMessage = "PIN must contain only numbers")]
        public string NewPin { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm PIN is required")]
        [Compare("NewPin", ErrorMessage = "PINs do not match")]
        public string ConfirmNewPin { get; set; } = string.Empty;
    }
}