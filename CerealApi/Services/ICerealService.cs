using CerealApi.Models;

namespace CerealApi.Services
{
    public interface ICerealService
    {
        Task<List<Cereal>?> GetCereal(Guid? id);
        Task<List<Cereal>?> GetCerealFromFilter(CerealFilterRequest request);
        Task<bool> AddCereal(Cereal cereal);
        Task<bool> DeleteCereal(Guid id);
        Task<User?> RegisterUserAsync(RegisterRequest request);
        Task<User?> GetUserByEmailAsync(string email);
        Task SaveImageAsync(Guid id, byte[] imageData);
        Task<byte[]?> GetImageAsync(Guid id);
    }
}
