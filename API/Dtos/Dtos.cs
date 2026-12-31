using System.ComponentModel.DataAnnotations;

namespace BlogApi.Dtos;

public class RegisterDto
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

public class LoginDto
{
    [Required] public string UserName { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class ArticleSaveDto
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Summary { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    [StringLength(500)]
    public string? CoverImage { get; set; }

    public int CategoryId { get; set; }

    public List<int> TagIds { get; set; } = new();

    public bool IsPublished { get; set; } = true;

    public bool IsTop { get; set; }
}

public class CategorySaveDto
{
    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    public int Sort { get; set; }
}

public class TagSaveDto
{
    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;
}

public class CommentSaveDto
{
    public int ArticleId { get; set; }

    [Required, StringLength(1000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;

    public int ParentId { get; set; }
}
