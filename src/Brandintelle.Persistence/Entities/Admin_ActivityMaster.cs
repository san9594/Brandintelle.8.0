using System.ComponentModel.DataAnnotations;

namespace Brandintelle.Persistence.Entities;

public class Admin_ActivityMaster
{
    [Key]
    public int PkId { get; set; }
    public int FK_Admin_ModuleMaster { get; set; }
    public Guid GUID { get; set; }
    public int ActivityCode { get; set; }
    public string? ActivityName { get; set; }
    public string? Contoller { get; set; }
    public string? Method { get; set; }
    public int IndexOrder { get; set; }
    public bool IsDocApprovalRequired { get; set; }
    public string? Medium { get; set; }
    public bool ChekerMarkerCheck { get; set; }
    public int TrackCreatedBy { get; set; }
    public DateTime TrackCreatedOn { get; set; }
    public int TrackModifiedBy { get; set; }
    public DateTime TrackModifiedOn { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}
