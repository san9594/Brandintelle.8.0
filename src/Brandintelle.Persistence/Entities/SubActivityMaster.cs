using System.ComponentModel.DataAnnotations;

namespace Brandintelle.Persistence.Entities;

public class SubActivityMaster
{
    [Key]
    public int PkId { get; set; }
    public int Fk_Admin_ActivityMaster { get; set; }
    public Guid GUID { get; set; }
    public int SubActivityCode { get; set; }
    public string SubActivityName { get; set; } = string.Empty;
    public string Contoller { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public int IndexOrder { get; set; }
    public bool ChekerMarkerCheck { get; set; }
    public int TrackCreatedBy { get; set; }
    public DateTime TrackCreatedOn { get; set; }
    public int TrackModifiedBy { get; set; }
    public DateTime TrackModifiedOn { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}
