using demoapis.repositories;

namespace demoapis.Data
{
    public class OrderProductDTO
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }


    public class OrderProductsDTO
    {
        public int Id { get; set; }
        public required List<OrderProductDTO> OrderProducts { get; set; }
        public  decimal TotalPrice { get; set; }
        public DateTime OrderDate { get; set; }

    }
}
