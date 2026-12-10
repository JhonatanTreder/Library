using API.Enums;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using Twilio.Rest.Video.V1.Room.Participant;

namespace API.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "O nome é obrigatório")]
        [StringLength(45, MinimumLength = 3, ErrorMessage = "O nome deve estar entre 3 a 45 caracteres")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "O tipo de usuário é obrigatório")]
        public UserType UserType { get; set; }
        public string? Matriculates { get; set; }

        public string? PendingPhoneNumber { get; set; }
        public string? PhoneNumberChangeCode { get; set; }
        public string? PhoneNumberChangeCancelToken { get; set; }
        public DateTime? PhoneNumberChangeCancelTokenExpiryTime { get; set; }
        public DateTime PhoneNumberChangeCodeExpiryTime { get; set; }

        public string? PendingPassword { get; set; }
        public string? PasswordChangeCode { get; set; }
        public DateTime PasswordChangeCodeExpiryTime { get; set; }

        public string? PendingEmail { get; set; }
        public string? EmailConfirmationCode { get; set; }
        public DateTime EmailConfirmationCodeExpiryTime { get; set; }
        public string? EmailChangeCancelToken { get; set; }
        public DateTime EmailChangeCancelTokenExpiryTime { get; set; }

        public string? PhoneConfirmationCode { get; set; }
        public DateTime PhoneConfirmationCodeExpiryTime { get; set; }

        public string? RefreshToken { get; set; }
        public DateTime RefreshTokenExpiryTime { get; set; }

        public ICollection<Loan>? Loans { get; set; }
        public ICollection<Event>? Events { get; set; }

        public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.Today);
        public ICollection<FavoriteBook>? FavoritedByUsers { get; set; }
    }
}
