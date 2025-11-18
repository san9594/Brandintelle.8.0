using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Brandintelle.Persistence.Entities;

public class BrandAccessRights
{
    [Key]
    public int PkId { get; set; }
    public int Fk_Admin_ProfileTemplate { get; set; }
    public int Fk_Sec_BrandMaster { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}

public class BranchAccessRights
{
    [Key]
    public int PkId { get; set; }
    public int BranchID { get; set; }
    public int Fk_ProfileTemplate { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}

[Table("Admin_DepartmentAccessRights")]
public class DepartmentAccessRights
{
    [Key]
    public int PkId { get; set; }
    public int? DepartmentID { get; set; }
    public int? UserID { get; set; }
    public int? Fk_Admin_ProfileTemplate { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? CreatedOn { get; set; }
    public int? ModifiedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}
