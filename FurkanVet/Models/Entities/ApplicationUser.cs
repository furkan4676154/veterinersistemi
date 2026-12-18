using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace FurkanVet.Models.Entities;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public Veterinary? Veterinary { get; set; }
}
