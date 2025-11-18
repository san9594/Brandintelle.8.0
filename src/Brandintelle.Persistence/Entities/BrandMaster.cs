using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Brandintelle.Persistence.Entities;

[Table("BrandMaster")]
public class BrandMaster
{
    public BrandMaster()
    {
        IsRangeBrand = false;
    }

    [Key]
    public int BrandId { get; set; }
    public int ClientId { get; set; }
    public string? BrandName { get; set; }
    public string? ShortName { get; set; }
    public string? BrandCategory { get; set; }
    public decimal? SACPercentage { get; set; }
    public decimal? AACPercentage { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? CreatedOn { get; set; }
    public int? ModifiedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    public string? EmailID { get; set; }
    public string? TargetGroup { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int? MasterBrandID { get; set; }
    public int? DivisionID { get; set; }
    public int? CategoryID { get; set; }
    public int? ProductID { get; set; }
    public int? VariantID { get; set; }
    public int? SKUID { get; set; }
    public int? UOMID { get; set; }
    public string? AACOn { get; set; }
    public decimal? SACPercentageRAdio { get; set; }
    public decimal? AACPercentageRAdio { get; set; }
    public string? AAcOnRadio { get; set; }
    public decimal? SACPercentagePrint { get; set; }
    public decimal? AACPercentagePrint { get; set; }
    public string? AAcOnPrint { get; set; }
    public decimal? SACPercentageOOH { get; set; }
    public decimal? AACPercentageOOH { get; set; }
    public string? AAcOnOOH { get; set; }
    public decimal? SACPercentageDigital { get; set; }
    public decimal? AACPercentageDigital { get; set; }
    public string? AAcOnDigital { get; set; }
    public decimal? SACPercentageActivation { get; set; }
    public decimal? AACPercentageActivation { get; set; }
    public string? AAcOnActivation { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? DateOfCreation { get; set; }
    public DateTime? DateOfSuspend { get; set; }
    public int? FinancePeriodID { get; set; }
    public bool? IsRangeBrand { get; set; }
    public int BrandCode { get; set; }
    public decimal? SACPercentageTV { get; set; }
    public decimal? AACPercentageTV { get; set; }
    public string? AAcOnTV { get; set; }
    public decimal? SACPercentageBTL { get; set; }
    public decimal? AACPercentageBTL { get; set; }
    public string? AAcOnBTL { get; set; }
    public int? ClientCode { get; set; }
    public string? ProductCode { get; set; }
    public string? CostCentre { get; set; }
    public int? BrandCategoryCode { get; set; }
    
    // Navigation properties removed to avoid EF auto-generated foreign keys
    // public virtual ICollection<RangeBrandMaster> RangeBrandMasters { get; set; } = new List<RangeBrandMaster>();
}
