using UserApi.Models;
using UserApi.Services;


namespace UserApi.Services;

public class UserRepository : IUserRepository
{
    private readonly Dictionary<string, User> _users =
        new(StringComparer.OrdinalIgnoreCase)
        {
            { "tarun.ghorui.i100", new User
                {
                    Name = "Tarun Ghorui",
                    Email = "partner.tarunkumar.ghorui@philips.com"
                }
            },
            { "akhil.kumar.i100", new User
                {
                    Name = "Akhil Kumar",
                    Email = "partner.akhil.kumar@philips.com"
                }
            }
        };

    public User? GetByKey(string key)
    {
        return _users.GetValueOrDefault(key);
    }
}
