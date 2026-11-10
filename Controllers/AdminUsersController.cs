
using LibrarieOnline.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminUsersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminUsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Toți utilizatorii existenți.
            var users = await _context.Users
                .AsNoTracking()
                .OrderBy(u => u.Email)
                .ToListAsync();

            // Istoricul autentificărilor, de la cea mai recentă.
            var loginHistories = await _context.LoginHistories
                .AsNoTracking()
                .Include(h => h.User)
                .OrderByDescending(h => h.LoginDate)
                .ToListAsync();

            ViewBag.LoginHistories = loginHistories;

            return View(users);
        }
    }
}
