using CerealApi.Models;
using CerealApi.Repository;

namespace CerealApi.Services
{
    public class CerealService(ICerealQueries cerealQueries) : ICerealService
    {
        public async Task<bool> AddCereal(Cereal cereal)
        {
           return (await cerealQueries.AddCereal(cereal));
        }

        public async Task<bool> DeleteCereal(Guid id)
        {
            return (await cerealQueries.DeleteCereal(id));
        }

        public async Task<List<Cereal>?> GetCereal(Guid? id)
        {
            return (await cerealQueries.GetCerealsAsync(id))?.ToList();
        }

        public async Task<List<Cereal>?> GetCerealFromFilter(CerealFilterRequest request)
        {
            return (await cerealQueries.GetCerealsFromFilterAsync(request))?.ToList();
        }

        public async Task<User?> RegisterUserAsync(RegisterRequest request)
        {
            return await cerealQueries.RegisterUserAsync(request);
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            return await cerealQueries.GetUserByEmailAsync(email);
        }

        public async Task SaveImageAsync(Guid id, byte[] imageData)
        {
            await cerealQueries.AddImageToCereal(id, imageData);
        }

        public async Task<byte[]?> GetImageAsync(Guid id)
        {
            return await cerealQueries.GetImageFromCereal(id);
        }
    }
}
