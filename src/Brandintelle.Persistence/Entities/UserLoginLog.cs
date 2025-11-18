using System.ComponentModel.DataAnnotations;

namespace Brandintelle.Persistence.Entities;

public class UserLoginLog
{
    [Key]
    public int PkId { get; set; }
    public string EmailId { get; set; } = string.Empty;
    public string? App { get; set; }
    public DateTime LoginDnT { get; set; }
    public DateTime? LogoutDnT { get; set; }
    public int? UserId { get; set; }
    public string? UserAgent { get; set; }
    public string? IPAddress { get; set; }
    public bool IsSuccessful { get; set; } = true;
    // Navigation properties removed to avoid EF auto-generated foreign keys
}
