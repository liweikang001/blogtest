using SqlSugar;

namespace BlogApi.Models;

/// <summary>用户</summary>
[SugarTable("Blog_User")]
public class User
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    [SugarColumn(Length = 50)]
    public string UserName { get; set; } = string.Empty;

    [SugarColumn(Length = 200)]
    public string PasswordHash { get; set; } = string.Empty;

    [SugarColumn(Length = 50)]
    public string Salt { get; set; } = string.Empty;

    [SugarColumn(Length = 50)]
    public string NickName { get; set; } = string.Empty;

    [SugarColumn(Length = 100, IsNullable = true)]
    public string? Email { get; set; }

    [SugarColumn(Length = 500, IsNullable = true)]
    public string? Avatar { get; set; }

    /// <summary>0=普通用户 1=管理员</summary>
    public int Role { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>分类</summary>
[SugarTable("Blog_Category")]
public class Category
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    [SugarColumn(Length = 50)]
    public string Name { get; set; } = string.Empty;

    [SugarColumn(Length = 200, IsNullable = true)]
    public string? Description { get; set; }

    public int Sort { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>标签</summary>
[SugarTable("Blog_Tag")]
public class Tag
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    [SugarColumn(Length = 50)]
    public string Name { get; set; } = string.Empty;
}

/// <summary>文章</summary>
[SugarTable("Blog_Article")]
public class Article
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    [SugarColumn(Length = 200)]
    public string Title { get; set; } = string.Empty;

    [SugarColumn(Length = 500, IsNullable = true)]
    public string? Summary { get; set; }

    [SugarColumn(ColumnDataType = "nvarchar(max)")]
    public string Content { get; set; } = string.Empty;

    [SugarColumn(Length = 500, IsNullable = true)]
    public string? CoverImage { get; set; }

    public int CategoryId { get; set; }

    public int AuthorId { get; set; }

    public int ViewCount { get; set; }

    public int LikeCount { get; set; }

    public bool IsPublished { get; set; } = true;

    public bool IsTop { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    [SugarColumn(IsIgnore = true)]
    public List<Tag> Tags { get; set; } = new();

    [SugarColumn(IsIgnore = true)]
    public string? CategoryName { get; set; }

    [SugarColumn(IsIgnore = true)]
    public string? AuthorName { get; set; }
}

/// <summary>文章-标签关联</summary>
[SugarTable("Blog_ArticleTag")]
public class ArticleTag
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    public int ArticleId { get; set; }

    public int TagId { get; set; }
}

/// <summary>评论</summary>
[SugarTable("Blog_Comment")]
public class Comment
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    public int ArticleId { get; set; }

    public int UserId { get; set; }

    [SugarColumn(Length = 1000)]
    public string Content { get; set; } = string.Empty;

    /// <summary>父评论 Id，0 表示顶级评论</summary>
    public int ParentId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [SugarColumn(IsIgnore = true)]
    public string? UserNickName { get; set; }

    [SugarColumn(IsIgnore = true)]
    public string? UserAvatar { get; set; }

    [SugarColumn(IsIgnore = true)]
    public string? ArticleTitle { get; set; }
}

/// <summary>点赞记录</summary>
[SugarTable("Blog_ArticleLike")]
public class ArticleLike
{
    [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }

    public int ArticleId { get; set; }

    public int UserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
