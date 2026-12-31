using BlogApi.Common;
using BlogApi.Dtos;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly ISqlSugarClient _db;

    public CategoriesController(ISqlSugarClient db) => _db = db;

    /// <summary>分类列表（含已发布文章数）</summary>
    [HttpGet]
    public ApiResult List()
    {
        var items = _db.Queryable<Category>()
            .OrderBy(c => c.Sort)
            .Select(c => new
            {
                c.Id, c.Name, c.Description, c.Sort, c.CreatedAt,
                ArticleCount = SqlFunc.Subqueryable<Article>()
                    .Where(a => a.CategoryId == c.Id && a.IsPublished).Count()
            }).ToList();
        return ApiResult.Ok(items);
    }

    /// <summary>新建分类</summary>
    [HttpPost]
    [Authorize]
    [Permission("category:add")]
    public ApiResult Create(CategorySaveDto dto)
    {
        if (_db.Queryable<Category>().Any(c => c.Name == dto.Name))
            return ApiResult.Fail("分类名已存在");
        var id = _db.Insertable(new Category { Name = dto.Name, Description = dto.Description, Sort = dto.Sort })
            .ExecuteReturnIdentity();
        return ApiResult.Ok(id);
    }

    /// <summary>修改分类</summary>
    [HttpPut("{id:int}")]
    [Authorize]
    [Permission("category:edit")]
    public ApiResult Update(int id, CategorySaveDto dto)
    {
        var cat = _db.Queryable<Category>().InSingle(id);
        if (cat == null) return ApiResult.Fail("分类不存在", 404);
        if (_db.Queryable<Category>().Any(c => c.Name == dto.Name && c.Id != id))
            return ApiResult.Fail("分类名已存在");
        cat.Name = dto.Name;
        cat.Description = dto.Description;
        cat.Sort = dto.Sort;
        _db.Updateable(cat).ExecuteCommand();
        return ApiResult.Ok();
    }

    /// <summary>删除分类（分类下有文章时禁止删除）</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    [Permission("category:delete")]
    public ApiResult Delete(int id)
    {
        if (_db.Queryable<Article>().Any(a => a.CategoryId == id))
            return ApiResult.Fail("该分类下存在文章，无法删除");
        _db.Deleteable<Category>().In(id).ExecuteCommand();
        return ApiResult.Ok();
    }
}
