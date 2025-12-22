using UserApi.Models;
using UserApi.Services;


namespace UserApi.Services;

public class UserRepository : IUserRepository
{
    private readonly Dictionary<string, User> _users =
        new(StringComparer.OrdinalIgnoreCase)
        {
            { "tarun.ghoruiI00", new User
                {
                    Name = "Tarun Ghorui",
                    Email = "partner.tarunkumar.ghorui@philips.com"
                }
            },
            { "akhil.kumarI00", new User
                {
                    Name = "Akhil Kumar",
                    Email = "partner.akhil.kumar@philips.com"
                }
            },

            { "suraj.kanugantiI00", new User
                {
                    Name = "Suraj Kanuganti",
                    Email = "partner.suraj.kanuganti@philips.com"
                }
            },
              { "jayanth.bandiI00", new User
                {
                    Name = "Jayanth Bandi",
                    Email = "partner.jayanth.bandi@philips.com"
                }
            },
               

        };

    public User? GetByKey(string key)
    {
        return _users.GetValueOrDefault(key);
    }
}
