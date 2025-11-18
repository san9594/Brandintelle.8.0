using System.ComponentModel.DataAnnotations;

namespace Brandintelle.Persistence.Entities;

public class Sec_UserMaster
{
    [Key]
    public int UserID { get; set; }
    public Guid? GUID { get; set; }
    public string? BranchName { get; set; }
    public string? EmployeeName { get; set; }
    public string? UserName { get; set; }
    public byte[]? UserPassword { get; set; }
    public DateTime ActiveFrom { get; set; }
    public DateTime ValidUpto { get; set; }
    public bool IsActive { get; set; }
    public bool? IsLoggedIn { get; set; }
    public DateTime? LastLoggedIn { get; set; }
    public DateTime? LastLogout { get; set; }
    public int? LoginAttempts { get; set; }
    public int? PasswordExpirationDays { get; set; }
    public DateTime? PasswordModifiedOn { get; set; }
    public int ModifiedBy { get; set; }
    public DateTime ModifiedOn { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedOn { get; set; }
    public bool? IsAllowAlert { get; set; }
    public int? ApprovalLevel { get; set; }
    public int? BranchID { get; set; }
    public string? EmailID { get; set; }
    public byte[]? OffUserPassword { get; set; }
    public int? ProfileID { get; set; }
    public byte[]? Signature { get; set; }
    public int? VendorID { get; set; }
    public long? Timestamps { get; set; }
    public byte[]? UserImage { get; set; }
    public bool IsTestUser { get; set; }
    public string? UserType { get; set; }
    public int ProfileDetails_PKID { get; set; }
    public int TrackCreateAuthorizedBy { get; set; }
    public DateTime TrackCreateAuthorizedOn { get; set; }
    public int TrackUpdateAuthorizedBy { get; set; }
    public DateTime TrackUpdateAuthorizedOn { get; set; }
    public bool TrackAuthorizationPending { get; set; }
    public string? UserCode { get; set; }
    public bool confidentialSettingUpdate { get; set; }
    public bool allowVendorUploadConfidential { get; set; }
    public int? UserTypeID { get; set; }
    public string? UserTypeDetails { get; set; }
    public string? Designation { get; set; }
    public bool IsSystemUser { get; set; }
    // Navigation properties removed to avoid EF auto-generated foreign keys
}
