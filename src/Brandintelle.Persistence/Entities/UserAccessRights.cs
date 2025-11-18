using System.ComponentModel.DataAnnotations;

namespace Brandintelle.Persistence.Entities;

public class UserAccessRights
{
    [Key]
    public int PkId { get; set; }
    public int? Fk_Admin_ModuleMaster { get; set; }
    public int? Fk_Admin_ActivityMaster { get; set; }
    public int? Fk_Admin_SubActivityMaster { get; set; }
    public int Fk_Admin_ProfileTemplate { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? CreatedOn { get; set; }
    public int? ModifiedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}
