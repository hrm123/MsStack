using demoapis.repositories;

namespace demoapis.Data
{
    public class UserDTO
    {
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string UserName { get; set; }

        public UserDTO(string firstName, string lastName, int id, string userName)
        {
            FirstName = firstName;
            LastName = lastName;
            Id = id;
            UserName = userName;
        }

    }
    
}
