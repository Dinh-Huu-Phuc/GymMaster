using GymAPI.DTOs;

namespace GymAPI.Services
{
    public interface ICommissionService
    {
        Task<CommissionDto> CalculateAndCreateCommissionAsync(int bookingId, int completedByUserId);
        Task<List<CommissionDetailDto>> GetCommissionReportAsync(CommissionFilterDto filter);
        Task<List<CommissionByPTDto>> GetCommissionSummaryByPTAsync(CommissionFilterDto filter);
        Task<List<CommissionByMonthDto>> GetCommissionSummaryByMonthAsync(CommissionFilterDto filter);
        Task<bool> ValidateBookingForCompletionAsync(int bookingId);
    }
}
