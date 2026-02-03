namespace GymAPI.Services
{
    public interface IPaymentService
    {
        string CreateVNPayPaymentUrl(int orderId, decimal amount, string orderInfo, string returnUrl);
        Task<string> CreateMomoPaymentUrl(int orderId, decimal amount, string orderInfo, string returnUrl);
        bool VerifyVNPayCallback(Dictionary<string, string> queryParams);
        bool VerifyMomoCallback(Dictionary<string, string> queryParams);
    }
}
