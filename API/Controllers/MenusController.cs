using BlogApi.Common;
using BlogApi.Dtos;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/menus")]
[Authorize]
public class MenusController : ControllerBase
{
    private readonly ISqlSugarClient _db;

    public MenusController(ISqlSugarClient db) => _db = db;

    /// <summary>完整菜单树（菜单管理、角色授权使用）</summary>
    [HttpGet]
    [Permission("menu:list", "role:assign-menu")]
    public ApiResult Tree()
    {
        var all = _db.Queryable<Menu>().OrderBy(m => m.Sort).ToList();
        return ApiResult.Ok(PermissionService.BuildTree(all));
    }

    /// <summary>新建菜单/按钮</summary>
    [HttpPost]
    [Permission("menu:add")]
    public ApiResult Create(MenuSaveDto dto)
    {
        var err = Validate(dto);
        if (err != null) return ApiResult.Fail(err);
        var id = _db.Insertable(new Menu
        {
            ParentId = dto.ParentId, Name = dto.Name, Type = dto.Type,
            Path = dto.Path, PermCode = dto.PermCode, Icon = dto.Icon, Sort = dto.Sort
        }).ExecuteReturnIdentity();
        return ApiResult.Ok(id);
    }

    /// <summary>修改菜单/按钮</summary>
    [HttpPut("{id:int}")]
    [Permission("menu:edit")]
    public ApiResult Update(int id, MenuSaveDto dto)
    {
        var menu = _db.Queryable<Menu>().InSingle(id);
        if (menu == null) return ApiResult.Fail("菜单不存在", 404);
        if (dto.ParentId == id) return ApiResult.Fail("父级不能选择自己");
        var err = Validate(dto);
        if (err != null) return ApiResult.Fail(err);

        menu.ParentId = dto.ParentId;
        menu.Name = dto.Name;
        menu.Type = dto.Type;
        menu.Path = dto.Path;
        menu.PermCode = dto.PermCode;
        menu.Icon = dto.Icon;
        menu.Sort = dto.Sort;
        _db.Updateable(menu).ExecuteCommand();
        return ApiResult.Ok();
    }

    /// <summary>删除菜单/按钮（存在子级时禁止删除）</summary>
    [HttpDelete("{id:int}")]
    [Permission("menu:delete")]
    public ApiResult Delete(int id)
    {
        if (_db.Queryable<Menu>().Any(m => m.ParentId == id))
            return ApiResult.Fail("存在子菜单/按钮，请先删除子级");
        _db.Deleteable<Menu>().In(id).ExecuteCommand();
        _db.Deleteable<RoleMenu>().Where(rm => rm.MenuId == id).ExecuteCommand();
        return ApiResult.Ok();
    }

    private string? Validate(MenuSaveDto dto)
    {
        if (dto.ParentId != 0)
        {
            var parent = _db.Queryable<Menu>().InSingle(dto.ParentId);
            if (parent == null) return "父级菜单不存在";
            if (parent.Type == 2) return "按钮下不能再挂子级";
        }
        if (dto.Type == 1 && string.IsNullOrWhiteSpace(dto.Path)) return "页面类型必须填写路由路径";
        if (dto.Type == 2 && string.IsNullOrWhiteSpace(dto.PermCode)) return "按钮类型必须填写权限码";
        return null;
    }
}
