using BlogApi.Common;
using BlogApi.Dtos;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize]
public class RolesController : ControllerBase
{
    private readonly ISqlSugarClient _db;

    public RolesController(ISqlSugarClient db) => _db = db;

    /// <summary>角色列表（含用户数）</summary>
    [HttpGet]
    [Permission("role:list", "user:assign-role")]
    public ApiResult List()
    {
        var items = _db.Queryable<Role>()
            .OrderBy(r => r.Id)
            .Select(r => new
            {
                r.Id, r.Name, r.Code, r.Description, r.CreatedAt,
                UserCount = SqlFunc.Subqueryable<UserRole>().Where(ur => ur.RoleId == r.Id).Count()
            }).ToList();
        return ApiResult.Ok(items);
    }

    /// <summary>新建角色</summary>
    [HttpPost]
    [Permission("role:add")]
    public ApiResult Create(RoleSaveDto dto)
    {
        if (dto.Code == "super_admin") return ApiResult.Fail("不允许创建系统内置超管编码");
        if (_db.Queryable<Role>().Any(r => r.Code == dto.Code || r.Name == dto.Name))
            return ApiResult.Fail("角色编码或名称已存在");
        var id = _db.Insertable(new Role { Name = dto.Name, Code = dto.Code, Description = dto.Description })
            .ExecuteReturnIdentity();
        return ApiResult.Ok(id);
    }

    /// <summary>修改角色</summary>
    [HttpPut("{id:int}")]
    [Permission("role:edit")]
    public ApiResult Update(int id, RoleSaveDto dto)
    {
        var role = _db.Queryable<Role>().InSingle(id);
        if (role == null) return ApiResult.Fail("角色不存在", 404);
        if (role.Code == "super_admin") return ApiResult.Fail("系统内置超管角色不允许修改");
        if (_db.Queryable<Role>().Any(r => (r.Code == dto.Code || r.Name == dto.Name) && r.Id != id))
            return ApiResult.Fail("角色编码或名称已存在");
        role.Name = dto.Name;
        role.Code = dto.Code;
        role.Description = dto.Description;
        _db.Updateable(role).ExecuteCommand();
        return ApiResult.Ok();
    }

    /// <summary>删除角色（同时解除用户关联与菜单授权）</summary>
    [HttpDelete("{id:int}")]
    [Permission("role:delete")]
    public ApiResult Delete(int id)
    {
        var role = _db.Queryable<Role>().InSingle(id);
        if (role == null) return ApiResult.Fail("角色不存在", 404);
        if (role.Code == "super_admin") return ApiResult.Fail("系统内置超管角色不允许删除");
        _db.Deleteable<Role>().In(id).ExecuteCommand();
        _db.Deleteable<RoleMenu>().Where(rm => rm.RoleId == id).ExecuteCommand();
        _db.Deleteable<UserRole>().Where(ur => ur.RoleId == id).ExecuteCommand();
        return ApiResult.Ok();
    }

    /// <summary>查询角色已授权的菜单 Id</summary>
    [HttpGet("{id:int}/menus")]
    [Permission("role:assign-menu", "role:list")]
    public ApiResult GetMenus(int id)
        => ApiResult.Ok(_db.Queryable<RoleMenu>().Where(rm => rm.RoleId == id).Select(rm => rm.MenuId).ToList());

    /// <summary>为角色分配菜单/按钮权限</summary>
    [HttpPut("{id:int}/menus")]
    [Permission("role:assign-menu")]
    public ApiResult AssignMenus(int id, AssignMenusDto dto)
    {
        var role = _db.Queryable<Role>().InSingle(id);
        if (role == null) return ApiResult.Fail("角色不存在", 404);
        if (role.Code == "super_admin") return ApiResult.Fail("超管角色默认拥有全部权限，无需分配");

        var valid = _db.Queryable<Menu>().Where(m => dto.MenuIds.Contains(m.Id)).Select(m => m.Id).ToList();
        _db.Deleteable<RoleMenu>().Where(rm => rm.RoleId == id).ExecuteCommand();
        if (valid.Count > 0)
            _db.Insertable(valid.Select(mid => new RoleMenu { RoleId = id, MenuId = mid }).ToList()).ExecuteCommand();
        return ApiResult.Ok();
    }
}
