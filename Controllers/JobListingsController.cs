using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using ElevateWorkforceSolutions.Data;
using ElevateWorkforceSolutions.Models;
using System.Diagnostics;

namespace ElevateWorkforceSolutions.Controllers
{
    [Authorize]
    public class JobListingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public JobListingsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: JobListings 
        [AllowAnonymous]
        public async Task<IActionResult> Index(int page = 1, string search = "", string jobType = "", string location = "")
        {
            int pageSize = 10;
            var jobsQuery = _context.JobListings
                .Where(j => j.Status == "Active")
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                jobsQuery = jobsQuery.Where(j => j.Title.Contains(search));
            if (!string.IsNullOrEmpty(jobType))
                jobsQuery = jobsQuery.Where(j => j.JobType == jobType);
            if (!string.IsNullOrEmpty(location))
                jobsQuery = jobsQuery.Where(j => j.Location == location);

            var totalJobs = await jobsQuery.CountAsync();
            var totalPages = (int)Math.Ceiling(totalJobs / (double)pageSize);
            page = Math.Max(1, Math.Min(page, totalPages));

            var jobs = await jobsQuery
                .OrderBy(j => j.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.Search = search;
            ViewBag.JobType = jobType;
            ViewBag.Location = location;

            return View(jobs);
        }

        // GET: JobListings/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var jobListing = await _context.JobListings
                .Include(j => j.Employer)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (jobListing == null)
                return NotFound();

            return View(jobListing);

        }


        // GET: JobListings/Create
        [Authorize(Roles = "Employer")]
        public IActionResult Create()
        {
            return View();
        }


        // POST: JobListings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Create(JobListing jobListing)
        {

            jobListing.EmployerId = _userManager.GetUserId(User);
            jobListing.Status = "Active";
            jobListing.CreatedAt = DateTime.Now;

           
            ModelState.Remove("EmployerId");
            ModelState.Remove("Status");
            ModelState.Remove("Employer");
            ModelState.Remove("CreatedAt");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(jobListing);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Job '{jobListing.Title}' posted successfully!";
                    Debug.WriteLine($"Job created: ID={jobListing.Id}, Title={jobListing.Title}, Status={jobListing.Status}, EmployerId={jobListing.EmployerId}");
                    return RedirectToAction(nameof(EmployerDashboard));
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error saving job: {ex.Message}");
                    ModelState.AddModelError("", "An error occurred while saving the job. Please try again.");
                }
            }
            else
            {
                Debug.WriteLine($"ModelState invalid. Submitted values: Title={jobListing.Title}, JobType={jobListing.JobType}, Deadline={jobListing.Deadline:yyyy-MM-dd}, Location={jobListing.Location}, Description={jobListing.Description}");
                Debug.WriteLine("Errors: " + string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            }
            return View(jobListing);
        }


        // GET: JobListings/Edit/5
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var jobListing = await _context.JobListings.FindAsync(id);
            if (jobListing == null || jobListing.EmployerId != _userManager.GetUserId(User))
                return NotFound();
            return View(jobListing);
        }

        // POST: JobListings/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Edit(int id, JobListing jobListing)
        {
            if (id != jobListing.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existingJob = await _context.JobListings.FindAsync(id);
                    if (existingJob.EmployerId != _userManager.GetUserId(User))
                        return Unauthorized();

                    existingJob.Title = jobListing.Title;
                    existingJob.Description = jobListing.Description;
                    existingJob.Location = jobListing.Location;
                    existingJob.JobType = jobListing.JobType;
                    existingJob.SalaryRange = jobListing.SalaryRange;
                    existingJob.Deadline = jobListing.Deadline;
                    existingJob.Status = jobListing.Status;

                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Job '{existingJob.Title}' updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.JobListings.Any(e => e.Id == id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(EmployerDashboard));
            }
            return View(jobListing);
        }

        // GET: JobListings/Delete/5
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var jobListing = await _context.JobListings
                .Include(j => j.Employer)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (jobListing == null || jobListing.EmployerId != _userManager.GetUserId(User))
                return NotFound();

            return View(jobListing);
        }

        // POST: JobListings/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var jobListing = await _context.JobListings.FindAsync(id);
            if (jobListing == null || jobListing.EmployerId != _userManager.GetUserId(User))
                return NotFound();

            var applications = await _context.Applications.Where(a => a.JobId == id).ToListAsync();
            _context.Applications.RemoveRange(applications); // Remove associated applications
            _context.JobListings.Remove(jobListing);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Job '{jobListing.Title}' deleted successfully!";
            return RedirectToAction(nameof(EmployerDashboard));
        }

        // GET: JobListings/EmployerDashboard
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> EmployerDashboard()
        {
            var userId = _userManager.GetUserId(User);
            var jobs = await _context.JobListings
                .Where(j => j.EmployerId == userId)
                .Include(j => j.Applications)
                .ThenInclude(a => a.Applicant)
                .ToListAsync();
            Debug.WriteLine($"EmployerDashboard: Found {jobs.Count} jobs for user {userId}");
            return View(jobs);
        }
    }
}