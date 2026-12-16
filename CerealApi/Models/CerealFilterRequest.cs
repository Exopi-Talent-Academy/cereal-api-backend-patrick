using CerealApi.Models.Enums;

namespace CerealApi.Models
{
    public class CerealFilterRequest
    {
        public Dictionary<string, CerealFilter> Filters { get; set; } = new();
        public ItemType? ItemType { get; set; }

    }
}
