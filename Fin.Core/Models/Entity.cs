namespace Fin.Core.Models
{
    public sealed class Entity
    {
        public long Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Inn { get; set; }
        public string Ogrn { get; set; }
        public string IdentifierScheme { get; set; }
        public bool IsActive { get; set; }
    }
}
