using System.ComponentModel.DataAnnotations;

namespace Brandintelle.Persistence.Entities;

public class Admin_ProductMaster
{
    [Key]
    public int ID { get; set; }
    public int Code { get; set; }
    public string? ProductName { get; set; }
    public int ProductType { get; set; }
    public string? AppSettings { get; set; }
    public DateTime? CreatedOn { get; set; }
    public DateTime? ModifiedOn { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}
