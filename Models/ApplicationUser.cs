using Microsoft.AspNetCore.Identity;

namespace ElevateWorkforceSolutions.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string Name { get; set; }
        public string Role { get; set; } // JobSeeker, Employer, Admin
    }
}