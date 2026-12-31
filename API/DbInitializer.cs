using BlogApi.Common;
using BlogApi.Models;
using SqlSugar;

namespace BlogApi;

public static class DbInitializer
{
    public static void Init(ISqlSugarClient db, ILogger logger)
    {
        db.DbMaintenance.CreateDatabase();
        db.CodeFirst.InitTables(typeof(User), typeof(Category), typeof(Tag), typeof(Article),
            typeof(ArticleTag), typeof(Comment), typeof(ArticleLike),
            typeof(Role), typeof(Menu), typeof(RoleMenu), typeof(UserRole));

        if (!db.Queryable<User>().Any(u => u.Role == 1))
        {
            var salt = PasswordHelper.CreateSalt();
            db.Insertable(new User
            {
                UserName = "admin",
                NickName = "管理员",
                Salt = salt,
                PasswordHash = PasswordHelper.Hash("admin123", salt),
                Role = 1
            }).ExecuteCommand();
            logger.LogInformation("已创建默认管理员账号 admin / admin123，请登录后尽快修改密码");
        }

        if (!db.Queryable<Category>().Any())
        {
            db.Insertable(new List<Category>
            {
                new() { Name = "技术分享", Description = "编程与技术文章", Sort = 1 },
                new() { Name = "生活随笔", Description = "记录生活点滴", Sort = 2 }
            }).ExecuteCommand();
        }

        if (!db.Queryable<Article>().Any())
        {
            var catId = db.Queryable<Category>().OrderBy(c => c.Sort).First().Id;
            var adminId = db.Queryable<User>().Where(u => u.Role == 1).First().Id;
            var articleId = db.Insertable(new Article
            {
                Title = "欢迎来到我的博客",
                Summary = "这是系统自动创建的第一篇文章，可在后台编辑或删除。",
                Content = "# 欢迎来到我的博客\n\n这是系统自动创建的第一篇文章。\n\n- 前台支持文章浏览、分类、标签、评论、点赞与归档\n- 后台支持文章、分类、标签、评论管理与站点统计\n\n登录后台（admin / admin123）开始创作吧！",
                CategoryId = catId,
                AuthorId = adminId,
                IsPublished = true
            }).ExecuteReturnIdentity();
            var tagId = db.Insertable(new Tag { Name = "随笔" }).ExecuteReturnIdentity();
            db.Insertable(new ArticleTag { ArticleId = articleId, TagId = tagId }).ExecuteCommand();
        }

        SeedRbac(db, logger);
    }

    private static void SeedRbac(ISqlSugarClient db, ILogger logger)
    {
        if (!db.Queryable<Menu>().Any())
        {
            int AddMenu(int parentId, string name, int type, string? path, string? perm, string? icon, int sort)
                => db.Insertable(new Menu
                {
                    ParentId = parentId, Name = name, Type = type,
                    Path = path, PermCode = perm, Icon = icon, Sort = sort
                }).ExecuteReturnIdentity();

            AddMenu(0, "仪表盘", 1, "/admin", "dashboard:view", "DataBoard", 1);

            var articleDir = AddMenu(0, "文章管理", 0, null, null, "Document", 2);
            var articleList = AddMenu(articleDir, "文章列表", 1, "/admin/articles", "article:list", "Tickets", 1);
            AddMenu(articleList, "新建文章", 2, null, "article:add", null, 1);
            AddMenu(articleList, "编辑文章", 2, null, "article:edit", null, 2);
            AddMenu(articleList, "删除文章", 2, null, "article:delete", null, 3);
            AddMenu(articleDir, "写文章", 1, "/admin/articles/new", "article:add", "EditPen", 2);

            var category = AddMenu(0, "分类管理", 1, "/admin/categories", "category:list", "Folder", 3);
            AddMenu(category, "新建分类", 2, null, "category:add", null, 1);
            AddMenu(category, "编辑分类", 2, null, "category:edit", null, 2);
            AddMenu(category, "删除分类", 2, null, "category:delete", null, 3);

            var tag = AddMenu(0, "标签管理", 1, "/admin/tags", "tag:list", "CollectionTag", 4);
            AddMenu(tag, "新建标签", 2, null, "tag:add", null, 1);
            AddMenu(tag, "删除标签", 2, null, "tag:delete", null, 2);

            var comment = AddMenu(0, "评论管理", 1, "/admin/comments", "comment:list", "ChatDotRound", 5);
            AddMenu(comment, "删除评论", 2, null, "comment:delete", null, 1);

            var rbacDir = AddMenu(0, "权限管理", 0, null, null, "Lock", 6);
            var user = AddMenu(rbacDir, "用户管理", 1, "/admin/users", "user:list", "User", 1);
            AddMenu(user, "分配角色", 2, null, "user:assign-role", null, 1);
            var role = AddMenu(rbacDir, "角色管理", 1, "/admin/roles", "role:list", "Avatar", 2);
            AddMenu(role, "新建角色", 2, null, "role:add", null, 1);
            AddMenu(role, "编辑角色", 2, null, "role:edit", null, 2);
            AddMenu(role, "删除角色", 2, null, "role:delete", null, 3);
            AddMenu(role, "分配菜单", 2, null, "role:assign-menu", null, 4);
            var menu = AddMenu(rbacDir, "菜单管理", 1, "/admin/menus", "menu:list", "Menu", 3);
            AddMenu(menu, "新建菜单", 2, null, "menu:add", null, 1);
            AddMenu(menu, "编辑菜单", 2, null, "menu:edit", null, 2);
            AddMenu(menu, "删除菜单", 2, null, "menu:delete", null, 3);

            logger.LogInformation("已初始化后台菜单与按钮权限");
        }

        if (!db.Queryable<Role>().Any(r => r.Code == "super_admin"))
        {
            var roleId = db.Insertable(new Role
            {
                Name = "系统管理员",
                Code = "super_admin",
                Description = "内置角色，拥有全部菜单与按钮权限"
            }).ExecuteReturnIdentity();

            var allMenuIds = db.Queryable<Menu>().Select(m => m.Id).ToList();
            db.Insertable(allMenuIds.Select(mid => new RoleMenu { RoleId = roleId, MenuId = mid }).ToList()).ExecuteCommand();

            var adminId = db.Queryable<User>().Where(u => u.Role == 1).Select(u => u.Id).First();
            if (adminId > 0 && !db.Queryable<UserRole>().Any(ur => ur.UserId == adminId && ur.RoleId == roleId))
                db.Insertable(new UserRole { UserId = adminId, RoleId = roleId }).ExecuteCommand();

            logger.LogInformation("已创建系统管理员角色并关联 admin 账号");
        }

        // 增量补齐用户管理的增删改/重置密码按钮（兼容已初始化的数据库）
        var userMenu = db.Queryable<Menu>().First(m => m.PermCode == "user:list");
        if (userMenu != null)
        {
            var wanted = new (string Name, string Code, int Sort)[]
            {
                ("新增用户", "user:add", 2),
                ("编辑用户", "user:edit", 3),
                ("删除用户", "user:delete", 4),
                ("重置密码", "user:reset-password", 5)
            };
            var existing = db.Queryable<Menu>().Where(m => m.ParentId == userMenu.Id).Select(m => m.PermCode).ToList();
            var missing = wanted.Where(w => !existing.Contains(w.Code)).ToList();
            if (missing.Count > 0)
            {
                var newIds = new List<int>();
                foreach (var w in missing)
                    newIds.Add(db.Insertable(new Menu
                    {
                        ParentId = userMenu.Id, Name = w.Name, Type = 2, PermCode = w.Code, Sort = w.Sort
                    }).ExecuteReturnIdentity());

                var superRoleId = db.Queryable<Role>().Where(r => r.Code == "super_admin").Select(r => r.Id).First();
                if (superRoleId > 0)
                    db.Insertable(newIds.Select(mid => new RoleMenu { RoleId = superRoleId, MenuId = mid }).ToList()).ExecuteCommand();
                logger.LogInformation("已补齐用户管理按钮权限：{Codes}", string.Join(", ", missing.Select(m => m.Code)));
            }
        }
    }
}
