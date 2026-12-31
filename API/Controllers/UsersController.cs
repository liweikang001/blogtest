using BlogApi.Common;
using BlogApi.Dtos;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly ISqlSugarClient _db;

    public UsersController(ISqlSugarClient db) => _db = db;

    /// <summary>用户分页列表（含已分配角色）</summary>
    [HttpGet]
    [Permission("user:list")]
    public ApiResult List(int page = 1, int pageSize = 10, string? keyword = null)
    {
        var total = 0;
        var users = _db.Queryable<User>()
            .WhereIF(!string.IsNullOrWhiteSpace(keyword),
                u => u.UserName.Contains(keyword!) || u.NickName.Contains(keyword!))
            .OrderBy(u => u.Id)
            .ToPageList(page, pageSize, ref total);

        var ids = users.Select(u => u.Id).ToList();
        var links = _db.Queryable<UserRole>().Where(ur => ids.Contains(ur.UserId)).ToList();
        var roleIds = links.Select(l => l.RoleId).Distinct().ToList();
        var roles = _db.Queryable<Role>().Where(r => roleIds.Contains(r.Id)).ToList()
            .ToDictionary(r => r.Id);

        var items = users.Select(u => new
        {
            u.Id, u.UserName, u.NickName, u.Email, u.Role, u.CreatedAt,
            Roles = links.Where(l => l.UserId == u.Id && roles.ContainsKey(l.RoleId))
                .Select(l => new { roles[l.RoleId].Id, roles[l.RoleId].Name, roles[l.RoleId].Code }).ToList()
        }).ToList();
        return ApiResult.Ok(new { total, items });
    }

    /// <summary>新增用户</summary>
    [HttpPost]
    [Permission("user:add")]
    public ApiResult Create(UserCreateDto dto)
    {
        if (_db.Queryable<User>().Any(u => u.UserName == dto.UserName))
            return ApiResult.Fail("用户名已存在");
        var salt = PasswordHelper.CreateSalt();
        var id = _db.Insertable(new User
        {
            UserName = dto.UserName,
            NickName = string.IsNullOrWhiteSpace(dto.NickName) ? dto.UserName : dto.NickName!,
            Email = dto.Email,
            Salt = salt,
            PasswordHash = PasswordHelper.Hash(dto.Password, salt),
            Role = 0
        }).ExecuteReturnIdentity();
        return ApiResult.Ok(id);
    }

    /// <summary>编辑用户资料（昵称、邮箱）</summary>
    [HttpPut("{id:int}")]
    [Permission("user:edit")]
    public ApiResult Update(int id, UserUpdateDto dto)
    {
        var user = _db.Queryable<User>().InSingle(id);
        if (user == null) return ApiResult.Fail("用户不存在", 404);
        user.NickName = dto.NickName;
        user.Email = dto.Email;
        _db.Updateable(user).UpdateColumns(u => new { u.NickName, u.Email }).ExecuteCommand();
        return ApiResult.Ok();
    }

    /// <summary>删除用户（系统管理员与当前登录账号禁止删除）</summary>
    [HttpDelete("{id:int}")]
    [Permission("user:delete")]
    public ApiResult Delete(int id)
    {
        var user = _db.Queryable<User>().InSingle(id);
        if (user == null) return ApiResult.Fail("用户不存在", 404);
        if (user.Role == 1) return ApiResult.Fail("系统管理员不允许删除", 403);
        if (id == User.GetUserId()) return ApiResult.Fail("不能删除当前登录账号", 403);
        if (_db.Queryable<Article>().Any(a => a.AuthorId == id))
            return ApiResult.Fail("该用户发布过文章，请先处理其文章后再删除");

        _db.Deleteable<User>().In(id).ExecuteCommand();
        _db.Deleteable<UserRole>().Where(ur => ur.UserId == id).ExecuteCommand();
        _db.Deleteable<ArticleLike>().Where(l => l.UserId == id).ExecuteCommand();
        var commentIds = _db.Queryable<Comment>().Where(c => c.UserId == id).Select(c => c.Id).ToList();
        if (commentIds.Count > 0)
            _db.Deleteable<Comment>().Where(c => commentIds.Contains(c.Id) || commentIds.Contains(c.ParentId)).ExecuteCommand();
        return ApiResult.Ok();
    }

    /// <summary>重置用户密码（管理员操作，无需旧密码）</summary>
    [HttpPut("{id:int}/password")]
    [Permission("user:reset-password")]
    public ApiResult ResetPassword(int id, ResetPasswordDto dto)
    {
        var user = _db.Queryable<User>().InSingle(id);
        if (user == null) return ApiResult.Fail("用户不存在", 404);
        user.Salt = PasswordHelper.CreateSalt();
        user.PasswordHash = PasswordHelper.Hash(dto.NewPassword, user.Salt);
        _db.Updateable(user).UpdateColumns(u => new { u.Salt, u.PasswordHash }).ExecuteCommand();
        return ApiResult.Ok();
    }

    /// <summary>查询用户已分配的角色 Id</summary>
    [HttpGet("{id:int}/roles")]
    [Permission("user:list", "user:assign-role")]
    public ApiResult GetRoles(int id)
        => ApiResult.Ok(_db.Queryable<UserRole>().Where(ur => ur.UserId == id).Select(ur => ur.RoleId).ToList());

    /// <summary>为用户分配角色</summary>
    [HttpPut("{id:int}/roles")]
    [Permission("user:assign-role")]
    public ApiResult AssignRoles(int id, AssignRolesDto dto)
    {
        var user = _db.Queryable<User>().InSingle(id);
        if (user == null) return ApiResult.Fail("用户不存在", 404);
        if (user.Role == 1) return ApiResult.Fail("系统管理员 admin 固定拥有全部权限，无需分配角色");

        var valid = _db.Queryable<Role>().Where(r => dto.RoleIds.Contains(r.Id)).Select(r => r.Id).ToList();
        _db.Deleteable<UserRole>().Where(ur => ur.UserId == id).ExecuteCommand();
        if (valid.Count > 0)
            _db.Insertable(valid.Select(rid => new UserRole { UserId = id, RoleId = rid }).ToList()).ExecuteCommand();
        return ApiResult.Ok();
    }
}
