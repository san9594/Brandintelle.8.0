namespace Brandintelle.Application.DTOs.Auth;

public class User_DGPPDP
{
    public int UserID { get; set; }
    public string UserCode { get; set; } = string.Empty;
    public string UserPassword { get; set; } = string.Empty;
    public string EmailID { get; set; } = string.Empty;
    public bool? IsDeleted { get; set; }
    public DateTime? ValidTo { get; set; }
}
