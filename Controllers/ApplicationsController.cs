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
    public class ApplicationsController : Controller
    {
       
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;


        public ApplicationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // GET: Applications
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var applications = await _context.Applications
                .Include(a => a.Job)
                .Include(a => a.Applicant)
                .Where(a => a.Job.EmployerId == userId)
                .OrderBy(a => a.ApplicationDate) 
                .ToListAsync();
            return View(applications);
        }

        // GET: Applications/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var application = await _context.Applications
                .Include(a => a.Job)
                .Include(a => a.Applicant)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (application == null)
                return NotFound();

            return View(application);
        }

        // POST: Applications/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> Create(int JobId, IFormFile cvFile)
        {
            try
            {
              
                var job = await _context.JobListings
                    .FirstOrDefaultAsync(j => j.Id == JobId && j.Status == "Active");
                if (job == null)
                {
                    TempData[$"ApplyError_{JobId}"] = "Job not found or no longer active.";
                    return RedirectToAction("Index", "JobListings");
                }


                if (cvFile == null || cvFile.Length == 0)
                {
                    TempData[$"ApplyError_{JobId}"] = "Please upload a CV file.";
                    return RedirectToAction("Index", "JobListings");
                }
                if (cvFile.ContentType != "application/pdf")
                {
                    TempData[$"ApplyError_{JobId}"] = "Only PDF files are allowed.";
                    return RedirectToAction("Index", "JobListings");
                }
                if (cvFile.Length > 5 * 1024 * 1024) // 5MB limit
                {
                    TempData[$"ApplyError_{JobId}"] = "File size must be less than 5MB.";
                    return RedirectToAction("Index", "JobListings");
                }

                // Save file
                var uploadsDir = Path.Combine(_environment.WebRootPath, "uploads", "cvs");
                if (!Directory.Exists(uploadsDir))
                    Directory.CreateDirectory(uploadsDir);

                var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(cvFile.FileName)}";
                var filePath = Path.Combine(uploadsDir, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await cvFile.CopyToAsync(stream);
                }

                // Create application
                var application = new Application
                {
                    JobId = JobId,
                    ApplicantId = _userManager.GetUserId(User),
                    ApplicationDate = DateTime.Now,
                    Status = "Submitted",
                    CVFilePath = $"/Uploads/cvs/{fileName}"
                };

                _context.Add(application);
                await _context.SaveChangesAsync();
                TempData[$"ApplySuccess_{JobId}"] = "Application submitted successfully!";
                Debug.WriteLine($"Application created: ID={application.Id}, JobId={JobId}, CV={application.CVFilePath}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error creating application: {ex.Message}");
                TempData[$"ApplyError_{JobId}"] = "An error occurred while submitting your application. Please try again.";
            }
            return RedirectToAction("Index", "JobListings");
        }

        // GET: Applications/DownloadCV/5
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> DownloadCV(int id)
        {
            var application = await _context.Applications
                .Include(a => a.Job)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null || string.IsNullOrEmpty(application.CVFilePath))
                return NotFound();

            if (application.Job.EmployerId != _userManager.GetUserId(User))
                return Unauthorized();

            var filePath = Path.Combine(_environment.WebRootPath, application.CVFilePath.TrimStart('/'));
            if (!System.IO.File.Exists(filePath))
                return NotFound();

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(fileBytes, "application/pdf", Path.GetFileName(filePath));
        }

        // GET: Applications/Edit/5
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var application = await _context.Applications.FindAsync(id);
            if (application == null || (await _context.JobListings.FindAsync(application.JobId)).EmployerId != _userManager.GetUserId(User))
                return NotFound();
            return View(application);
        }

        // POST: Applications/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Edit(int id, Application application)
        {
            if (id != application.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existingApp = await _context.Applications.FindAsync(id);
                    if ((await _context.JobListings.FindAsync(existingApp.JobId)).EmployerId != _userManager.GetUserId(User))
                        return Unauthorized();

                    existingApp.Status = application.Status;
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Applications.Any(e => e.Id == id))
                        return NotFound();
                    throw;
                }
                return RedirectToAction("Index");
            }
            return View(application);
        }

        // GET: Applications/Delete/5
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var application = await _context.Applications
                .Include(a => a.Job)
                .Include(a => a.Applicant)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (application == null || (await _context.JobListings.FindAsync(application.JobId)).EmployerId != _userManager.GetUserId(User))
                return NotFound();

            return View(application);
        }

        // POST: Applications/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var application = await _context.Applications.FindAsync(id);
            if (application == null || (await _context.JobListings.FindAsync(application.JobId)).EmployerId != _userManager.GetUserId(User))
                return NotFound();

            _context.Applications.Remove(application);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }
    }
}