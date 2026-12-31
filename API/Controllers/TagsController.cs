using BlogApi.Common;
using BlogApi.Dtos;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/tags")]
public class TagsController : ControllerBase
{
    private readonly ISqlSugarClient _db;

    public TagsController(ISqlSugarClient db) => _db = db;

    /// <summary>标签列表（含文章数）</summary>
    [HttpGet]
    public ApiResult List()
    {
        var items = _db.Queryable<Tag>()
            .Select(t => new
            {
                t.Id, t.Name,
                ArticleCount = SqlFunc.Subqueryable<ArticleTag>()
                    .Where(at => at.TagId == t.Id).Count()
            }).ToList();
        return ApiResult.Ok(items);
    }

    /// <summary>新建标签</summary>
    [HttpPost]
    [Authorize]
    [Permission("tag:add")]
    public ApiResult Create(TagSaveDto dto)
    {
        if (_db.Queryable<Tag>().Any(t => t.Name == dto.Name))
            return ApiResult.Fail("标签已存在");
        return ApiResult.Ok(_db.Insertable(new Tag { Name = dto.Name }).ExecuteReturnIdentity());
    }

    /// <summary>删除标签</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    [Permission("tag:delete")]
    public ApiResult Delete(int id)
    {
        _db.Deleteable<Tag>().In(id).ExecuteCommand();
        _db.Deleteable<ArticleTag>().Where(t => t.TagId == id).ExecuteCommand();
        return ApiResult.Ok();
    }
}
