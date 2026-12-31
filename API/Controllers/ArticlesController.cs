using BlogApi.Common;
using BlogApi.Dtos;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/articles")]
public class ArticlesController : ControllerBase
{
    private readonly ISqlSugarClient _db;
    private readonly PermissionService _permissions;

    public ArticlesController(ISqlSugarClient db, PermissionService permissions)
    {
        _db = db;
        _permissions = permissions;
    }

    /// <summary>前台文章分页列表（仅已发布）</summary>
    [HttpGet]
    public ApiResult List(int page = 1, int pageSize = 10, int? categoryId = null, int? tagId = null, string? keyword = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var total = 0;
        var query = _db.Queryable<Article>()
            .Where(a => a.IsPublished)
            .WhereIF(categoryId.HasValue, a => a.CategoryId == categoryId!.Value)
            .WhereIF(tagId.HasValue, a => SqlFunc.Subqueryable<ArticleTag>()
                .Where(t => t.ArticleId == a.Id && t.TagId == tagId!.Value).Any())
            .WhereIF(!string.IsNullOrWhiteSpace(keyword),
                a => a.Title.Contains(keyword!) || (a.Summary != null && a.Summary.Contains(keyword!)));

        var items = query.OrderBy(a => a.IsTop, OrderByType.Desc)
            .OrderBy(a => a.CreatedAt, OrderByType.Desc)
            .Select(a => new Article
            {
                Id = a.Id, Title = a.Title, Summary = a.Summary, CoverImage = a.CoverImage,
                CategoryId = a.CategoryId, AuthorId = a.AuthorId, ViewCount = a.ViewCount,
                LikeCount = a.LikeCount, IsTop = a.IsTop, CreatedAt = a.CreatedAt,
                CategoryName = SqlFunc.Subqueryable<Category>().Where(c => c.Id == a.CategoryId).Select(c => c.Name),
                AuthorName = SqlFunc.Subqueryable<User>().Where(u => u.Id == a.AuthorId).Select(u => u.NickName)
            })
            .ToPageList(page, pageSize, ref total);

        FillTags(items);
        return ApiResult.Ok(new PagedResult<Article> { Total = total, Items = items });
    }

    /// <summary>文章详情（浏览量 +1）</summary>
    [HttpGet("{id:int}")]
    public ApiResult Detail(int id)
    {
        var article = _db.Queryable<Article>().InSingle(id);
        var canSeeDraft = User.Identity?.IsAuthenticated == true &&
            _permissions.Has(User.GetUserId(), "article:list");
        if (article == null || (!article.IsPublished && !canSeeDraft))
            return ApiResult.Fail("文章不存在", 404);

        _db.Updateable<Article>().SetColumns(a => a.ViewCount == a.ViewCount + 1)
            .Where(a => a.Id == id).ExecuteCommand();
        article.ViewCount++;

        article.CategoryName = _db.Queryable<Category>().Where(c => c.Id == article.CategoryId).Select(c => c.Name).First();
        article.AuthorName = _db.Queryable<User>().Where(u => u.Id == article.AuthorId).Select(u => u.NickName).First();
        FillTags(new List<Article> { article });
        return ApiResult.Ok(article);
    }

    /// <summary>点赞 / 取消点赞（登录用户）</summary>
    [HttpPost("{id:int}/like")]
    [Authorize]
    public ApiResult ToggleLike(int id)
    {
        if (!_db.Queryable<Article>().Any(a => a.Id == id))
            return ApiResult.Fail("文章不存在", 404);

        var userId = User.GetUserId();
        var existing = _db.Queryable<ArticleLike>().First(l => l.ArticleId == id && l.UserId == userId);
        bool liked;
        if (existing == null)
        {
            _db.Insertable(new ArticleLike { ArticleId = id, UserId = userId }).ExecuteCommand();
            _db.Updateable<Article>().SetColumns(a => a.LikeCount == a.LikeCount + 1).Where(a => a.Id == id).ExecuteCommand();
            liked = true;
        }
        else
        {
            _db.Deleteable<ArticleLike>().In(existing.Id).ExecuteCommand();
            _db.Updateable<Article>().SetColumns(a => a.LikeCount == a.LikeCount - 1).Where(a => a.Id == id && a.LikeCount > 0).ExecuteCommand();
            liked = false;
        }
        var likeCount = _db.Queryable<Article>().Where(a => a.Id == id).Select(a => a.LikeCount).First();
        return ApiResult.Ok(new { liked, likeCount });
    }

    /// <summary>当前用户是否已点赞</summary>
    [HttpGet("{id:int}/liked")]
    [Authorize]
    public ApiResult Liked(int id)
        => ApiResult.Ok(_db.Queryable<ArticleLike>().Any(l => l.ArticleId == id && l.UserId == User.GetUserId()));

    /// <summary>后台文章分页列表（含草稿）</summary>
    [HttpGet("admin")]
    [Authorize]
    [Permission("article:list")]
    public ApiResult AdminList(int page = 1, int pageSize = 10, string? keyword = null)
    {
        var total = 0;
        var items = _db.Queryable<Article>()
            .WhereIF(!string.IsNullOrWhiteSpace(keyword), a => a.Title.Contains(keyword!))
            .OrderBy(a => a.CreatedAt, OrderByType.Desc)
            .Select(a => new Article
            {
                Id = a.Id, Title = a.Title, Summary = a.Summary, CategoryId = a.CategoryId,
                ViewCount = a.ViewCount, LikeCount = a.LikeCount, IsPublished = a.IsPublished,
                IsTop = a.IsTop, CreatedAt = a.CreatedAt, UpdatedAt = a.UpdatedAt,
                CategoryName = SqlFunc.Subqueryable<Category>().Where(c => c.Id == a.CategoryId).Select(c => c.Name)
            })
            .ToPageList(page, pageSize, ref total);
        return ApiResult.Ok(new PagedResult<Article> { Total = total, Items = items });
    }

    /// <summary>后台获取文章编辑数据</summary>
    [HttpGet("admin/{id:int}")]
    [Authorize]
    [Permission("article:edit")]
    public ApiResult GetForEdit(int id)
    {
        var article = _db.Queryable<Article>().InSingle(id);
        if (article == null) return ApiResult.Fail("文章不存在", 404);
        var tagIds = _db.Queryable<ArticleTag>().Where(t => t.ArticleId == id).Select(t => t.TagId).ToList();
        return ApiResult.Ok(new { article, tagIds });
    }

    /// <summary>新建文章</summary>
    [HttpPost]
    [Authorize]
    [Permission("article:add")]
    public ApiResult Create(ArticleSaveDto dto)
    {
        if (!_db.Queryable<Category>().Any(c => c.Id == dto.CategoryId))
            return ApiResult.Fail("分类不存在");

        var article = new Article
        {
            Title = dto.Title, Summary = dto.Summary, Content = dto.Content,
            CoverImage = dto.CoverImage, CategoryId = dto.CategoryId,
            AuthorId = User.GetUserId(), IsPublished = dto.IsPublished, IsTop = dto.IsTop
        };
        article.Id = _db.Insertable(article).ExecuteReturnIdentity();
        SaveTags(article.Id, dto.TagIds);
        return ApiResult.Ok(article.Id);
    }

    /// <summary>修改文章</summary>
    [HttpPut("{id:int}")]
    [Authorize]
    [Permission("article:edit")]
    public ApiResult Update(int id, ArticleSaveDto dto)
    {
        var article = _db.Queryable<Article>().InSingle(id);
        if (article == null) return ApiResult.Fail("文章不存在", 404);

        article.Title = dto.Title;
        article.Summary = dto.Summary;
        article.Content = dto.Content;
        article.CoverImage = dto.CoverImage;
        article.CategoryId = dto.CategoryId;
        article.IsPublished = dto.IsPublished;
        article.IsTop = dto.IsTop;
        article.UpdatedAt = DateTime.Now;
        _db.Updateable(article).ExecuteCommand();
        SaveTags(id, dto.TagIds);
        return ApiResult.Ok();
    }

    /// <summary>删除文章</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    [Permission("article:delete")]
    public ApiResult Delete(int id)
    {
        _db.Deleteable<Article>().In(id).ExecuteCommand();
        _db.Deleteable<ArticleTag>().Where(t => t.ArticleId == id).ExecuteCommand();
        _db.Deleteable<Comment>().Where(c => c.ArticleId == id).ExecuteCommand();
        _db.Deleteable<ArticleLike>().Where(l => l.ArticleId == id).ExecuteCommand();
        return ApiResult.Ok();
    }

    private void SaveTags(int articleId, List<int> tagIds)
    {
        _db.Deleteable<ArticleTag>().Where(t => t.ArticleId == articleId).ExecuteCommand();
        var valid = _db.Queryable<Tag>().Where(t => tagIds.Contains(t.Id)).Select(t => t.Id).ToList();
        if (valid.Count > 0)
            _db.Insertable(valid.Select(tid => new ArticleTag { ArticleId = articleId, TagId = tid }).ToList()).ExecuteCommand();
    }

    private void FillTags(List<Article> items)
    {
        if (items.Count == 0) return;
        var ids = items.Select(a => a.Id).ToList();
        var links = _db.Queryable<ArticleTag>().Where(t => ids.Contains(t.ArticleId)).ToList();
        var tagIds = links.Select(l => l.TagId).Distinct().ToList();
        var tags = _db.Queryable<Tag>().Where(t => tagIds.Contains(t.Id)).ToList().ToDictionary(t => t.Id);
        foreach (var a in items)
            a.Tags = links.Where(l => l.ArticleId == a.Id && tags.ContainsKey(l.TagId))
                .Select(l => tags[l.TagId]).ToList();
    }
}
