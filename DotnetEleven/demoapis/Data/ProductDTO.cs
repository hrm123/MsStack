using demoapis.repositories;

namespace demoapis.Data
{
    public class ProductDTO
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }

        public ProductDTO(string name, decimal price, int id)
        {
            Name = name;
            Price = price;
            Id = id;
        }

    }
}
