using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using UserApi.Services;

namespace UserApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly IUserRepository _userRepository;
        public UsersController(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        [HttpGet("{key}")]
        public IActionResult GetUser(string key)
        {
            var user = _userRepository.GetByKey(key);

            if (user == null)
                return NotFound($"User not found for key '{key}'");

            return Ok(user);
        }
    }
}
