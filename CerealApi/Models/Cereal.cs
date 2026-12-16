namespace CerealApi.Models
{
    public record Cereal
    {
        public Guid? id { get; init; }
        public string? Name { get; init; }
        public string? Mfr { get; init; }
        public string? Type { get; init; }
        public int? Calories { get; init; }
        public int? Protein { get; init; }
        public int? Fat { get; init; }
        public int? Sodium { get; init; }
        public float? Fiber { get; init; }
        public float? Carbo { get; init; }
        public int? Sugars { get; init; }
        public int? Potass { get; init; }
        public int? Vitamins { get; init; }
        public int? Shelf { get; init; }
        public float? Weight { get; init; }
        public float? Cups { get; init; }
        public float? Rating { get; init; }
    }
}
