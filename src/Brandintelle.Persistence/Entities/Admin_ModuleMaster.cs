using System.ComponentModel.DataAnnotations;

namespace Brandintelle.Persistence.Entities;

public class Admin_ModuleMaster
{
    [Key]
    public int PkId { get; set; }
    public int ModuleCode { get; set; }
    public string? AppCode { get; set; }
    public Guid GUID { get; set; }
    public string? ModuleName { get; set; }
    public string? ModuleType { get; set; }
    public string? ModuleSubType { get; set; }
    public string? BaseUrl { get; set; }
    public int ModuleGroup { get; set; }
    public int IndexOrder { get; set; }
    public bool ChekerMarkerCheck { get; set; }
    public int TrackCreatedBy { get; set; }
    public DateTime TrackCreatedOn { get; set; }
    public int TrackModifiedBy { get; set; }
    public DateTime TrackModifiedOn { get; set; }
    public bool IsActive { get; set; } = true;
    public int? AgencyGroupID { get; set; }
    public int? Admin_ProductID { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}
