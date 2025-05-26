using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ElevateWorkforceSolutions.Data;
using ElevateWorkforceSolutions.Models;
using System.Threading.Tasks;

namespace ElevateWorkforceSolutions.Controllers
{
    [Authorize(Roles = "JobSeeker")]
    public class JobSeekerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public JobSeekerController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Dashboard()
        {
            var userId = _userManager.GetUserId(User);
            var applications = await _context.Applications
                .Include(a => a.Job)
                    .ThenInclude(j => j.Employer)
                .Where(a => a.ApplicantId == userId)
                .ToListAsync();
            return View(applications);
        }
    }
}