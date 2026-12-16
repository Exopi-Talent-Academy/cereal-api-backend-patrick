using CerealApi.Models;

namespace CerealApi.Repository
{
    public interface ICerealQueries
    {
        Task<IEnumerable<Cereal>> GetCerealsAsync(Guid? id);
        Task<IEnumerable<Cereal>> GetCerealsFromFilterAsync(CerealFilterRequest request);
        Task<bool> AddCereal(Cereal cereal);
        Task<bool> DeleteCereal(Guid id);
        Task<User> RegisterUserAsync(RegisterRequest request);
        Task<User?> GetUserByEmailAsync(string email);
        Task AddImageToCereal(Guid id, byte[] imageData);
        Task<byte[]?> GetImageFromCereal(Guid id);
    }
}
