using Brandintelle.Shared;

namespace Brandintelle.Persistence.Entities;

public class Admin_ProductMasterMapping : BaseEntity
{
    public int ProductMappingID { get; set; }
    public int ProductID { get; set; }
    public int PairCode { get; set; }
    public string Product1Key { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
}
