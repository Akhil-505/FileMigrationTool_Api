using UserApi.Models;

namespace UserApi.Services;

public interface IUserRepository
{
    User? GetByKey(string key);
}
