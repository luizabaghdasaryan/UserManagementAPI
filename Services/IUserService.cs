
using UserManagementAPI.Models;

namespace UserManagementAPI.Services;
public interface IUserService
{
    User AddUser(User user);
    bool ValidateUser(string username, string password);
    User? GetUser(int id);
    IEnumerable<User> GetAllUsers(string? search = null);
    bool UpdateUser(int id, User updatedUser);
    bool DeleteUser(int id);
}