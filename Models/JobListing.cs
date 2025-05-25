using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ElevateWorkforceSolutions.Models
{
    public class JobListing
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "The EmployerId field is required.")]
        public string EmployerId { get; set; }

        [Required(ErrorMessage = "The Title field is required.")]
        [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters.")]
        public string Title { get; set; }

        [Required(ErrorMessage = "The Description field is required.")]
        public string Description { get; set; }

        [Required(ErrorMessage = "The Location field is required.")]
        [StringLength(100, ErrorMessage = "Location cannot exceed 100 characters.")]
        public string Location { get; set; }

        [Required(ErrorMessage = "The Job Type field is required.")]
        [StringLength(50, ErrorMessage = "Job Type cannot exceed 50 characters.")]
        public string JobType { get; set; }

        [StringLength(50, ErrorMessage = "Salary Range cannot exceed 50 characters.")]
        public string SalaryRange { get; set; }

        [Required(ErrorMessage = "The Deadline field is required.")]
        [DataType(DataType.Date)]
        public DateTime Deadline { get; set; }

        [StringLength(20, ErrorMessage = "Status cannot exceed 20 characters.")]
        public string? Status { get; set; } 

        public DateTime CreatedAt { get; set; }

        [ForeignKey("EmployerId")]
        public ApplicationUser? Employer { get; set; } 

        public List<Application> Applications { get; set; } = new List<Application>();
    }
}