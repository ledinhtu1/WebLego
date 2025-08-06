using System.ComponentModel.DataAnnotations;

namespace WebLego.Models.ViewModel
{
    public class VerifyOtpViewModel
    {
        [Required, StringLength(6, MinimumLength = 6)]
        public string Otp { get; set; }
    }
}
