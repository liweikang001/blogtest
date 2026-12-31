using System.Reflection;
using BlogApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using SqlSugar;

namespace BlogApi.Common;

/// <summary>标注接口所需权限码（满足任意一个即可）；系统管理员自动放行</summary>
[AttributeUsage(AttributeTargets.Method)]
public class PermissionAttribute : Attribute
{
    public string[] Codes { get; }

    public PermissionAttribute(params string[] codes) => Codes = codes;
}

/// <summary>当前请求范围内的用户权限查询（带请求级缓存）</summary>
public class PermissionService
{
    private readonly ISqlSugarClient _db;
    private readonly Dictionary<int, HashSet<string>> _permCache = new();
    private readonly Dictionary<int, bool> _superCache = new();

    public PermissionService(ISqlSugarClient db) => _db = db;

    public bool IsSuperAdmin(int userId)
    {
        if (_superCache.TryGetValue(userId, out var cached)) return cached;
        var result = _db.Queryable<User>().Any(u => u.Id == userId && u.Role == 1)
            || _db.Queryable<UserRole>()
                .InnerJoin<Role>((ur, r) => ur.RoleId == r.Id)
                .Any((ur, r) => ur.UserId == userId && r.Code == "super_admin");
        _superCache[userId] = result;
        return result;
    }

    public HashSet<string> GetPermissions(int userId)
    {
        if (_permCache.TryGetValue(userId, out var cached)) return cached;
        var codes = _db.Queryable<UserRole>()
            .InnerJoin<RoleMenu>((ur, rm) => ur.RoleId == rm.RoleId)
            .InnerJoin<Menu>((ur, rm, m) => rm.MenuId == m.Id)
            .Where((ur, rm, m) => ur.UserId == userId && m.PermCode != null)
            .Select((ur, rm, m) => m.PermCode!)
            .ToList();
        var set = codes.ToHashSet();
        _permCache[userId] = set;
        return set;
    }

    public bool Has(int userId, string code) => IsSuperAdmin(userId) || GetPermissions(userId).Contains(code);

    public bool HasAny(int userId, string[] codes) => IsSuperAdmin(userId) || codes.Any(c => GetPermissions(userId).Contains(c));

    /// <summary>用户可见的菜单（超管返回全部）</summary>
    public List<Menu> GetUserMenus(int userId)
    {
        if (IsSuperAdmin(userId))
            return _db.Queryable<Menu>().OrderBy(m => m.Sort).ToList();

        var menuIds = _db.Queryable<UserRole>()
            .InnerJoin<RoleMenu>((ur, rm) => ur.RoleId == rm.RoleId)
            .Where((ur, rm) => ur.UserId == userId)
            .Select((ur, rm) => rm.MenuId)
            .Distinct()
            .ToList();
        return _db.Queryable<Menu>().Where(m => menuIds.Contains(m.Id)).OrderBy(m => m.Sort).ToList();
    }

    public static List<Menu> BuildTree(List<Menu> menus, int parentId = 0)
    {
        return menus.Where(m => m.ParentId == parentId)
            .OrderBy(m => m.Sort)
            .Select(m =>
            {
                m.Children = BuildTree(menus, m.Id);
                return m;
            }).ToList();
    }
}

/// <summary>全局权限过滤器：检查 Action 上的 PermissionAttribute</summary>
public class PermissionFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var attr = (context.ActionDescriptor as ControllerActionDescriptor)?
            .MethodInfo.GetCustomAttribute<PermissionAttribute>();
        if (attr == null)
        {
            await next();
            return;
        }

        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new ObjectResult(ApiResult.Fail("未登录", 401)) { StatusCode = 401 };
            return;
        }

        var svc = context.HttpContext.RequestServices.GetRequiredService<PermissionService>();
        if (!svc.HasAny(user.GetUserId(), attr.Codes))
        {
            context.Result = new ObjectResult(ApiResult.Fail("无权限执行此操作", 403)) { StatusCode = 403 };
            return;
        }

        await next();
    }
}
