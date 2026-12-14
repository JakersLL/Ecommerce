using Ecommerce.WebApi.Business;
using Ecommerce.WebApi.Dtos;
using Ecommerce.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.WebApi.Controllers
{
    // Todo este controlador es solo para administradores.
    [Route("api/admin")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminController(UserBusiness _users, RoleBusiness _roles) : ControllerBase
    {
        #region usuarios
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers() => Ok(await _users.GetAll());

        [HttpPost("users")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request) =>
            Ok(await _users.Create(request));

        [HttpPut("users/{userId:int}")]
        public async Task<IActionResult> UpdateUser(int userId, [FromBody] UpdateUserRequest request)
        {
            await _users.Update(userId, request, User.GetUserId());
            return NoContent();
        }

        [HttpDelete("users/{userId:int}")]
        public async Task<IActionResult> DeleteUser(int userId)
        {
            await _users.Delete(userId, User.GetUserId());
            return NoContent();
        }
        #endregion

        #region roles
        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles() => Ok(await _roles.GetAll());

        [HttpPost("roles")]
        public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequest request) =>
            Ok(await _roles.Create(request));

        [HttpDelete("roles/{roleId:int}")]
        public async Task<IActionResult> DeleteRole(int roleId)
        {
            await _roles.Delete(roleId);
            return NoContent();
        }
        #endregion
    }
}
