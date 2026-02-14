using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.Models;
// Model for login request
class UserLogin
{
    [MinLength(6)]
    required public string UserName { get; set; }

    [MinLength(8)]
    required public string Password { get; set; }
}