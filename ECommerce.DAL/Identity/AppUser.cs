using ECommerce.DAL.Entities;
using Microsoft.AspNetCore.Identity;

namespace ECommerce.DAL.Identity;

public class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public Cart? Cart { get; set; }
    public ICollection<Address> Addresses { get; set; } = new List<Address>();
    public ICollection<InventoryReservation> Reservations { get; set; } = new List<InventoryReservation>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
