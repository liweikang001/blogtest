using BlogApi.Common;
using BlogApi.Dtos;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ISqlSugarClient _db;
    private readonly JwtHelper _jwt;
    private readonly PermissionService _permissions;

    public AuthController(ISqlSugarClient db, JwtHelper jwt, PermissionService permissions)
    {
        _db = db;
        _jwt = jwt;
        _permissions = permissions;
    }

    /// <summary>用户注册</summary>
    [HttpPost("register")]
    public ApiResult Register(RegisterDto dto)
    {
        if (_db.Queryable<User>().Any(u => u.UserName == dto.UserName))
            return ApiResult.Fail("用户名已存在");

        var salt = PasswordHelper.CreateSalt();
        var user = new User
        {
            UserName = dto.UserName,
            NickName = string.IsNullOrWhiteSpace(dto.NickName) ? dto.UserName : dto.NickName!,
            Email = dto.Email,
            Salt = salt,
            PasswordHash = PasswordHelper.Hash(dto.Password, salt),
            Role = 0
        };
        user.Id = _db.Insertable(user).ExecuteReturnIdentity();
        return ApiResult.Ok(new { token = _jwt.CreateToken(user), user = ToProfile(user) });
    }

    /// <summary>登录（管理员与普通用户通用）</summary>
    [HttpPost("login")]
    public ApiResult Login(LoginDto dto)
    {
        var user = _db.Queryable<User>().First(u => u.UserName == dto.UserName);
        if (user == null || !PasswordHelper.Verify(dto.Password, user.Salt, user.PasswordHash))
            return ApiResult.Fail("用户名或密码错误");
        return ApiResult.Ok(new { token = _jwt.CreateToken(user), user = ToProfile(user) });
    }

    /// <summary>获取当前登录用户信息</summary>
    [HttpGet("me")]
    [Authorize]
    public ApiResult Me()
    {
        var user = _db.Queryable<User>().InSingle(User.GetUserId());
        return user == null ? ApiResult.Fail("用户不存在") : ApiResult.Ok(ToProfile(user));
    }

    /// <summary>修改自己的密码（需验证旧密码）</summary>
    [HttpPost("change-password")]
    [Authorize]
    public ApiResult ChangePassword(ChangePasswordDto dto)
    {
        var user = _db.Queryable<User>().InSingle(User.GetUserId());
        if (user == null) return ApiResult.Fail("用户不存在", 404);
        if (!PasswordHelper.Verify(dto.OldPassword, user.Salt, user.PasswordHash))
            return ApiResult.Fail("旧密码不正确");
        if (dto.OldPassword == dto.NewPassword)
            return ApiResult.Fail("新密码不能与旧密码相同");
        user.Salt = PasswordHelper.CreateSalt();
        user.PasswordHash = PasswordHelper.Hash(dto.NewPassword, user.Salt);
        _db.Updateable(user).UpdateColumns(u => new { u.Salt, u.PasswordHash }).ExecuteCommand();
        return ApiResult.Ok(null, "密码修改成功");
    }

    /// <summary>当前用户的后台菜单树与权限码（前端动态菜单与按钮显隐依据）</summary>
    [HttpGet("menus")]
    [Authorize]
    public ApiResult Menus()
    {
        var userId = User.GetUserId();
        var menus = _permissions.GetUserMenus(userId);
        var permissions = _permissions.IsSuperAdmin(userId)
            ? _db.Queryable<Menu>().Where(m => m.PermCode != null).Select(m => m.PermCode!).ToList()
            : menus.Where(m => m.PermCode != null).Select(m => m.PermCode!).ToList();
        return ApiResult.Ok(new
        {
            menus = PermissionService.BuildTree(menus),
            permissions = permissions.Distinct().ToList(),
            isSuperAdmin = _permissions.IsSuperAdmin(userId)
        });
    }

    private static object ToProfile(User u) => new
    {
        u.Id, u.UserName, u.NickName, u.Email, u.Avatar, u.Role, u.CreatedAt
    };
}
