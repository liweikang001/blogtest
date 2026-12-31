using BlogApi.Common;
using BlogApi.Dtos;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/comments")]
public class CommentsController : ControllerBase
{
    private readonly ISqlSugarClient _db;
    private readonly PermissionService _permissions;

    public CommentsController(ISqlSugarClient db, PermissionService permissions)
    {
        _db = db;
        _permissions = permissions;
    }

    /// <summary>某篇文章的评论列表</summary>
    [HttpGet("article/{articleId:int}")]
    public ApiResult ByArticle(int articleId)
    {
        var items = _db.Queryable<Comment>()
            .Where(c => c.ArticleId == articleId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new Comment
            {
                Id = c.Id, ArticleId = c.ArticleId, UserId = c.UserId, Content = c.Content,
                ParentId = c.ParentId, CreatedAt = c.CreatedAt,
                UserNickName = SqlFunc.Subqueryable<User>().Where(u => u.Id == c.UserId).Select(u => u.NickName),
                UserAvatar = SqlFunc.Subqueryable<User>().Where(u => u.Id == c.UserId).Select(u => u.Avatar)
            }).ToList();
        return ApiResult.Ok(items);
    }

    /// <summary>发表评论（登录用户）</summary>
    [HttpPost]
    [Authorize]
    public ApiResult Create(CommentSaveDto dto)
    {
        if (!_db.Queryable<Article>().Any(a => a.Id == dto.ArticleId && a.IsPublished))
            return ApiResult.Fail("文章不存在");
        if (dto.ParentId > 0 && !_db.Queryable<Comment>()
                .Any(c => c.Id == dto.ParentId && c.ArticleId == dto.ArticleId))
            return ApiResult.Fail("父评论不存在");

        var comment = new Comment
        {
            ArticleId = dto.ArticleId,
            UserId = User.GetUserId(),
            Content = dto.Content,
            ParentId = dto.ParentId
        };
        comment.Id = _db.Insertable(comment).ExecuteReturnIdentity();
        return ApiResult.Ok(comment);
    }

    /// <summary>后台评论分页列表</summary>
    [HttpGet("admin")]
    [Authorize]
    [Permission("comment:list")]
    public ApiResult AdminList(int page = 1, int pageSize = 10)
    {
        var total = 0;
        var items = _db.Queryable<Comment>()
            .OrderBy(c => c.CreatedAt, OrderByType.Desc)
            .Select(c => new Comment
            {
                Id = c.Id, ArticleId = c.ArticleId, UserId = c.UserId, Content = c.Content,
                ParentId = c.ParentId, CreatedAt = c.CreatedAt,
                UserNickName = SqlFunc.Subqueryable<User>().Where(u => u.Id == c.UserId).Select(u => u.NickName),
                ArticleTitle = SqlFunc.Subqueryable<Article>().Where(a => a.Id == c.ArticleId).Select(a => a.Title)
            }).ToPageList(page, pageSize, ref total);
        return ApiResult.Ok(new PagedResult<Comment> { Total = total, Items = items });
    }

    /// <summary>删除评论（拥有 comment:delete 权限或评论作者本人）</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    public ApiResult Delete(int id)
    {
        var comment = _db.Queryable<Comment>().InSingle(id);
        if (comment == null) return ApiResult.Fail("评论不存在", 404);
        if (comment.UserId != User.GetUserId() && !_permissions.Has(User.GetUserId(), "comment:delete"))
            return ApiResult.Fail("无权删除该评论", 403);

        _db.Deleteable<Comment>().Where(c => c.Id == id || c.ParentId == id).ExecuteCommand();
        return ApiResult.Ok();
    }
}
