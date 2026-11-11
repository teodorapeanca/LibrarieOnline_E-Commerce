
using LibrarieOnline.Data;
using LibrarieOnline.Models;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;

using ApplicationUser = LibrarieOnline.Models.ApplicationUser;


namespace LibrarieOnline.Areas.Identity.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<LoginModel> _logger;
        private readonly ApplicationDbContext _context;

        public LoginModel(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ILogger<LoginModel> logger,
            ApplicationDbContext context)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public IList<AuthenticationScheme> ExternalLogins { get; set; }
            = new List<AuthenticationScheme>();

        public string ReturnUrl { get; set; }

        [TempData]
        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }

            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            [Display(Name = "Remember me?")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(
                    string.Empty,
                    ErrorMessage);
            }

            returnUrl ??= Url.Content("~/");

            await HttpContext.SignOutAsync(
                IdentityConstants.ExternalScheme);

            ExternalLogins =
                (await _signInManager
                    .GetExternalAuthenticationSchemesAsync())
                    .ToList();

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(
            string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            ExternalLogins =
                (await _signInManager
                    .GetExternalAuthenticationSchemesAsync())
                    .ToList();

            if (ModelState.IsValid)
            {
                var email = Input.Email.Trim();
                var adminId = _configuration["PersonalAdminUserId"];

                ApplicationUser user;

                if (string.Equals(
                    email,
                    "teodora.peanca@gmail.com",
                    StringComparison.OrdinalIgnoreCase))
                {
                    user = string.IsNullOrWhiteSpace(adminId)
                        ? null
                        : await _userManager.FindByIdAsync(adminId);

                    if (user == null ||
                        !string.Equals(
                            user.Email,
                            email,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            "Contul nu a putut fi identificat.");

                        return Page();
                    }
                }
                else
                {
                    user = await _userManager.FindByEmailAsync(email);

                    if (user == null)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            "Invalid login attempt.");

                        return Page();
                    }
                }

                var result =
                    await _signInManager.PasswordSignInAsync(
                        user,
                        Input.Password,
                        Input.RememberMe,
                        lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    // Salvăm autentificarea reușită în baza de date.
                    _context.LoginHistories.Add(new LoginHistory
                    {
                        UserId = user.Id,
                        LoginDate = DateTime.UtcNow
                    });

                    await _context.SaveChangesAsync();

                    _logger.LogInformation("User logged in.");

                    return LocalRedirect(returnUrl);
                }

                if (result.RequiresTwoFactor)
                {
                    return RedirectToPage(
                        "./LoginWith2fa",
                        new
                        {
                            ReturnUrl = returnUrl,
                            RememberMe = Input.RememberMe
                        });
                }

                if (result.IsLockedOut)
                {
                    _logger.LogWarning("User account locked out.");

                    return RedirectToPage("./Lockout");
                }

                ModelState.AddModelError(
                    string.Empty,
                    "Invalid login attempt.");

                return Page();
            }

            return Page();
        }
    }
}
