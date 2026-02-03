using GymAPI.Models;

namespace GymAPI.Repositories
{
    public interface IPasswordResetTokenRepository
    {
        Task<PasswordResetToken> CreateAsync(PasswordResetToken token);
        Task<PasswordResetToken?> GetValidTokenAsync(string token);
        Task MarkAsUsedAsync(int tokenId);
        Task DeleteExpiredTokensAsync();
    }
}