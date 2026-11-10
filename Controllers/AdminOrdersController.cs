
using LibrarieOnline.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibrarieOnline.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                    .ThenInclude(item => item.Book)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var users = await _context.Users
                .AsNoTracking()
                .ToDictionaryAsync(u => u.Id, u => u.Email);

            ViewBag.UserEmails = users;

            return View(orders);
        }
    }
}
