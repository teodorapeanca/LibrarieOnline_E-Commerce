
using LibrarieOnline.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace LibrarieOnline.Areas.Identity.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        // Conturi permise pentru demonstratia locala.
        private static readonly string[] DemoEmails =
        {
            "andreea.popescu@example.com",
            "maria.ionescu@example.com"
        };

        public ForgotPasswordModel(
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _environment = environment;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? Message { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Introdu adresa de email.")]
            [EmailAddress(ErrorMessage = "Adresa de email nu este valida.")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Introdu parola noua.")]
            [DataType(DataType.Password)]
            public string NewPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Confirma parola noua.")]
            [DataType(DataType.Password)]
            [Compare(
                "NewPassword",
                ErrorMessage = "Cele doua parole nu coincid.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public IActionResult OnGet()
        {
            if (!_environment.IsDevelopment())
                return NotFound();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!_environment.IsDevelopment())
                return NotFound();

            if (!ModelState.IsValid)
                return Page();

            string email = Input.Email.Trim();

            // Resetarea este permisa doar pentru conturile demo.
            if (!DemoEmails.Contains(
                email,
                StringComparer.OrdinalIgnoreCase))
            {
                Message = "Resetarea demonstrativa nu este disponibila pentru acest cont.";
                return Page();
            }

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null ||
                await _userManager.IsInRoleAsync(user, "Admin"))
            {
                Message = "Contul demonstrativ nu este disponibil.";
                return Page();
            }

            // Generam tokenul necesar pentru resetarea Identity.
            var token =
                await _userManager.GeneratePasswordResetTokenAsync(user);

            // Inlocuim parola veche cu parola noua.
            var result = await _userManager.ResetPasswordAsync(
                user,
                token,
                Input.NewPassword);

            if (result.Succeeded)
            {
                Message = "Parola a fost resetata cu succes! Te poti autentifica folosind noua parola.";

                ModelState.Clear();
                Input = new InputModel();
            }
            else
            {
                Message = string.Join(
                    " ",
                    result.Errors.Select(e => e.Description));
            }

            return Page();
        }
    }
}
