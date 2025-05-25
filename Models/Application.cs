using ElevateWorkforceSolutions.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ElevateWorkforceSolutions.Models
{
    public class Application
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int JobId { get; set; }

        [Required]
        public string ApplicantId { get; set; }

        public DateTime ApplicationDate { get; set; } = DateTime.Now;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Submitted";

        [StringLength(200)]
        public string CVFilePath { get; set; }

        [ForeignKey("JobId")]
        public JobListing Job { get; set; }

        [ForeignKey("ApplicantId")]
        public ApplicationUser Applicant { get; set; }
    }
}