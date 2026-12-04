namespace Service.DTOs.TransferDTOs;

public class TransferOptionDto
{
    public int MaxDays { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    
    public decimal HoursPerDay { get; set; }

}