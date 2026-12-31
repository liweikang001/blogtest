using BlogApi.Common;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/stats")]
public class StatsController : ControllerBase
{
    private readonly ISqlSugarClient _db;

    public StatsController(ISqlSugarClient db) => _db = db;

    /// <summary>站点统计（公开）</summary>
    [HttpGet]
    public ApiResult Site()
    {
        var articles = _db.Queryable<Article>().Where(a => a.IsPublished);
        return ApiResult.Ok(new
        {
            ArticleCount = articles.Count(),
            CategoryCount = _db.Queryable<Category>().Count(),
            TagCount = _db.Queryable<Tag>().Count(),
            CommentCount = _db.Queryable<Comment>().Count(),
            UserCount = _db.Queryable<User>().Count(),
            ViewTotal = articles.Sum(a => a.ViewCount),
            LikeTotal = articles.Sum(a => a.LikeCount)
        });
    }

    /// <summary>文章归档（按年月，公开）</summary>
    [HttpGet("archive")]
    public ApiResult Archive()
    {
        var list = _db.Queryable<Article>()
            .Where(a => a.IsPublished)
            .OrderBy(a => a.CreatedAt, OrderByType.Desc)
            .Select(a => new { a.Id, a.Title, a.CreatedAt })
            .ToList();

        var groups = list.GroupBy(a => a.CreatedAt.ToString("yyyy-MM"))
            .Select(g => new { month = g.Key, count = g.Count(), articles = g.ToList() })
            .ToList();
        return ApiResult.Ok(groups);
    }

    /// <summary>后台仪表盘统计</summary>
    [HttpGet("dashboard")]
    [Authorize]
    [Permission("dashboard:view")]
    public ApiResult Dashboard()
    {
        var recent = _db.Queryable<Article>()
            .OrderBy(a => a.CreatedAt, OrderByType.Desc)
            .Take(5)
            .Select(a => new { a.Id, a.Title, a.ViewCount, a.LikeCount, a.IsPublished, a.CreatedAt })
            .ToList();
        var hot = _db.Queryable<Article>()
            .Where(a => a.IsPublished)
            .OrderBy(a => a.ViewCount, OrderByType.Desc)
            .Take(5)
            .Select(a => new { a.Id, a.Title, a.ViewCount, a.LikeCount })
            .ToList();
        return ApiResult.Ok(new
        {
            articleCount = _db.Queryable<Article>().Count(),
            draftCount = _db.Queryable<Article>().Where(a => !a.IsPublished).Count(),
            commentCount = _db.Queryable<Comment>().Count(),
            userCount = _db.Queryable<User>().Count(),
            viewTotal = _db.Queryable<Article>().Sum(a => a.ViewCount),
            likeTotal = _db.Queryable<Article>().Sum(a => a.LikeCount),
            recentArticles = recent,
            hotArticles = hot
        });
    }
}
