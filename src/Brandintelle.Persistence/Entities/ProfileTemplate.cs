using System.ComponentModel.DataAnnotations;

namespace Brandintelle.Persistence.Entities;

public class ProfileTemplate
{
    [Key]
    public int PkId { get; set; }
    public int Code { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public bool IsAdminTemplate { get; set; }
    public int TrackCreatedBy { get; set; }
    public DateTime TrackCreatedOn { get; set; }
    public int TrackCreateAuthorizedBy { get; set; }
    public DateTime TrackCreateAuthorizedOn { get; set; }
    public int TrackUpdateAuthorizedBy { get; set; }
    public DateTime TrackUpdateAuthorizedOn { get; set; }
    public bool TrackAuthorizationPending { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}
