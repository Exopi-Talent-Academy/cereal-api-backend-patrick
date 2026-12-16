using CerealApi.Models.Enums;

namespace CerealApi.Models
{
    public class CerealFilter
    {
        public FilterOperator Filter { get; set; }
        public object Value { get; set; }
        
    }
}
