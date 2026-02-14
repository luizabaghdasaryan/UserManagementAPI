using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using UserManagementAPI.Models;

namespace UserManagementAPI.Services;
public class UserService : IUserService
{
    private readonly ConcurrentDictionary<int, User> users = new();
    private readonly IPasswordHasher<User> _passwordHasher; 
    public UserService(IPasswordHasher<User> passwordHasher)
    { 
        _passwordHasher = passwordHasher; 
    }

    // Add a new user
    public User AddUser(User user)
    {
        // validate user data before adding
        ValidateUserModel(user);
        if (users.Values.Any(u => u.UserName == user.UserName))
        {
            throw new ValidationException("Username already exists.");
        }

        int newId = !users.IsEmpty ? users.Keys.Max() + 1 : 1;
        user.Id = newId;
        user.Password = _passwordHasher.HashPassword(user, user.Password); // Hash password before storing
        users[newId] = user;
        return user;
    }

    public bool ValidateUser(string username, string password) 
    { 
        var user = users.Values.FirstOrDefault(u => u.UserName == username);

        return user is not null && _passwordHasher.VerifyHashedPassword(user, user.Password, password) == PasswordVerificationResult.Success; 
    }

    public User? GetUser(int id)
    {
        users.TryGetValue(id, out var user);
        return user;
    }

    public IEnumerable<User> GetAllUsers(string? search = null)
    {
        var filteredUsers = users.Values.AsEnumerable();
        if (!string.IsNullOrEmpty(search))
        {
            filteredUsers = filteredUsers.Where(u => 
                u.FirstName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                u.LastName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                u.UserName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        return filteredUsers;
    }

    public bool UpdateUser(int id, User updatedUser)
    {
        // validate user data before updating
        ValidateUserModel(updatedUser);
        var userExists = users.TryGetValue(id, out var existingUser);
        if (existingUser != null)
        {
            updatedUser.Password = _passwordHasher.HashPassword(updatedUser, updatedUser.Password); // Hash password before storing
            updatedUser.Id = id; // Ensure the Id remains unchanged
            users[id] = updatedUser;
        }
        
        return userExists;
    }

    public bool DeleteUser(int id)
    {
        return users.TryRemove(id, out _);
    }

    private static void ValidateUserModel(User user) 
    { 
        var context = new ValidationContext(user); 
        var results = new List<ValidationResult>(); 
        if (!Validator.TryValidateObject(user, context, results, true)) 
        { 
            var errors = string.Join("; ", results.Select(r => r.ErrorMessage)); 
            throw new ValidationException(errors); 
        } 
    }
}