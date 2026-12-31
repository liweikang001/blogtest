using System.ComponentModel.DataAnnotations;

namespace BlogApi.Dtos;

public class RoleSaveDto
{
    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [RegularExpression("^[a-zA-Z][a-zA-Z0-9_]*$", ErrorMessage = "编码只能包含字母、数字、下划线，且以字母开头")]
    public string Code { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }
}

public class AssignMenusDto
{
    public List<int> MenuIds { get; set; } = new();
}

public class AssignRolesDto
{
    public List<int> RoleIds { get; set; } = new();
}

public class UserCreateDto
{
    [Required, StringLength(50, MinimumLength = 3)]
    public string UserName { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;

    [StringLength(50)]
    public string? NickName { get; set; }

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }
}

public class UserUpdateDto
{
    [Required, StringLength(50)]
    public string NickName { get; set; } = string.Empty;

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }
}

public class ResetPasswordDto
{
    [Required, StringLength(100, MinimumLength = 6)]
    public string NewPassword { get; set; } = string.Empty;
}

public class ChangePasswordDto
{
    [Required]
    public string OldPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 6)]
    public string NewPassword { get; set; } = string.Empty;
}

public class MenuSaveDto
{
    public int ParentId { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    /// <summary>0=目录 1=页面 2=按钮</summary>
    [Range(0, 2)]
    public int Type { get; set; }

    [StringLength(100)]
    public string? Path { get; set; }

    [StringLength(100)]
    public string? PermCode { get; set; }

    [StringLength(50)]
    public string? Icon { get; set; }

    public int Sort { get; set; }
}
