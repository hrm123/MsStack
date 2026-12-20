using demoapis.repositories;

namespace demoapis.Data
{
    public static class DtoExtensions
    {
        public static User FromDTO(this UserDTO userDTO)
        {
            return new User
            {
                Id = userDTO.Id,
                FirstName = userDTO.FirstName,
                LastName = userDTO.LastName,
                UserName = userDTO.UserName
            };
        }
        public static UserDTO ToDTO(this User user)
        {
            return new UserDTO(user.FirstName, user.LastName, user.Id, user.UserName);
        }

        public static Order FromDTO(this OrderProductsDTO orderDTO)
        {
            return new Order
            {
                Id = orderDTO.Id,
                OrderProducts = orderDTO.OrderProducts.Select(opdto => new OrderProduct
                {
                    Id = opdto.Id,
                    Product = new Product
                    {
                        Id = opdto.ProductId
                    },
                    Quantity = opdto.Quantity
                }).ToList()
            };
        }

        public static Order FromDTO(this OrderDTO orderDTO)
        {
            return new Order
            {
                Id = orderDTO.Id
            };
        }


        public static OrderDTO ToDTO(this Order order)
        {
            return new OrderDTO
            {
                Id = order.Id,
                TotalPrice = order.TotalPrice,
                OrderDate = order.OrderDate
            };
        }

        public static OrderProductsDTO ToOrderProductsDTO(this Order order)
        {
            return new OrderProductsDTO
            {
                Id = order.Id,
                OrderProducts = order.OrderProducts.Select(op => new OrderProductDTO
                {
                    Id = op.Id,
                    ProductId = op.Product?.Id ?? 0,
                    Quantity = op.Quantity
                }).ToList(),
                TotalPrice = order.TotalPrice,
                OrderDate = order.OrderDate
            };
        }




        public static ProductDTO ToDTO(this Product product)
        {
            return new ProductDTO(product.Name, product.Price, product.Id);
        }

        public static Product FromDTO(this ProductDTO productDTO)
        {
            return new Product
            {
                Id = productDTO.Id,
                Name = productDTO.Name,
                Price = productDTO.Price
            };
        }
    }
}