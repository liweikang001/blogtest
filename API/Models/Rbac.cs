using SqlSugar;

namespace BlogApi.Models;

/// <summary>角色</summary>
[SugarTable("Blog_Role")]
public class Role
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    [SugarColumn(Length = 50)]
    public string Name { get; set; } = string.Empty;

    /// <summary>角色编码，super_admin 为系统内置超管角色</summary>
    [SugarColumn(Length = 50)]
    public string Code { get; set; } = string.Empty;

    [SugarColumn(Length = 200, IsNullable = true)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>菜单/权限（目录、页面、按钮）</summary>
[SugarTable("Blog_Menu")]
public class Menu
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    public int ParentId { get; set; }

    [SugarColumn(Length = 50)]
    public string Name { get; set; } = string.Empty;

    /// <summary>0=目录 1=页面 2=按钮</summary>
    public int Type { get; set; }

    /// <summary>前端路由路径（页面类型使用）</summary>
    [SugarColumn(Length = 100, IsNullable = true)]
    public string? Path { get; set; }

    /// <summary>权限码，如 article:add</summary>
    [SugarColumn(Length = 100, IsNullable = true)]
    public string? PermCode { get; set; }

    [SugarColumn(Length = 50, IsNullable = true)]
    public string? Icon { get; set; }

    public int Sort { get; set; }

    [SugarColumn(IsIgnore = true)]
    public List<Menu> Children { get; set; } = new();
}

/// <summary>角色-菜单关联</summary>
[SugarTable("Blog_RoleMenu")]
public class RoleMenu
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    public int RoleId { get; set; }

    public int MenuId { get; set; }
}

/// <summary>用户-角色关联</summary>
[SugarTable("Blog_UserRole")]
public class UserRole
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    public int UserId { get; set; }

    public int RoleId { get; set; }
}
