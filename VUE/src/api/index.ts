import { get, post, put, del } from './http'
import type {
  Article, ArchiveGroup, Category, Comment, DashboardStats, MenuNode,
  Paged, Role, SiteStats, Tag, UserAdmin, UserProfile
} from '@/types'

// ---------- 认证 ----------
export interface AuthResult {
  token: string
  user: UserProfile
}

export const authApi = {
  login: (userName: string, password: string) => post<AuthResult>('/auth/login', { userName, password }),
  register: (data: { userName: string; password: string; nickName?: string; email?: string }) =>
    post<AuthResult>('/auth/register', data),
  me: () => get<UserProfile>('/auth/me'),
  menus: () => get<{ menus: MenuNode[]; permissions: string[]; isSuperAdmin: boolean }>('/auth/menus'),
  changePassword: (oldPassword: string, newPassword: string) =>
    post<void>('/auth/change-password', { oldPassword, newPassword })
}

// ---------- 权限管理 ----------
export interface MenuSave {
  parentId: number
  name: string
  type: number
  path?: string
  permCode?: string
  icon?: string
  sort: number
}

export const roleApi = {
  list: () => get<Role[]>('/roles'),
  create: (data: { name: string; code: string; description?: string }) => post<number>('/roles', data),
  update: (id: number, data: { name: string; code: string; description?: string }) =>
    put<void>(`/roles/${id}`, data),
  remove: (id: number) => del<void>(`/roles/${id}`),
  getMenus: (id: number) => get<number[]>(`/roles/${id}/menus`),
  assignMenus: (id: number, menuIds: number[]) => put<void>(`/roles/${id}/menus`, { menuIds })
}

export const userApi = {
  list: (params: { page?: number; pageSize?: number; keyword?: string }) =>
    get<Paged<UserAdmin>>('/users', params),
  create: (data: { userName: string; password: string; nickName?: string; email?: string }) =>
    post<number>('/users', data),
  update: (id: number, data: { nickName: string; email?: string }) => put<void>(`/users/${id}`, data),
  remove: (id: number) => del<void>(`/users/${id}`),
  resetPassword: (id: number, newPassword: string) => put<void>(`/users/${id}/password`, { newPassword }),
  getRoles: (id: number) => get<number[]>(`/users/${id}/roles`),
  assignRoles: (id: number, roleIds: number[]) => put<void>(`/users/${id}/roles`, { roleIds })
}

export const menuApi = {
  tree: () => get<MenuNode[]>('/menus'),
  create: (data: MenuSave) => post<number>('/menus', data),
  update: (id: number, data: MenuSave) => put<void>(`/menus/${id}`, data),
  remove: (id: number) => del<void>(`/menus/${id}`)
}

// ---------- 文章 ----------
export interface ArticleQuery {
  page?: number
  pageSize?: number
  categoryId?: number
  tagId?: number
  keyword?: string
}

export interface ArticleSave {
  title: string
  summary?: string
  content: string
  coverImage?: string
  categoryId: number
  tagIds: number[]
  isPublished: boolean
  isTop: boolean
}

export const articleApi = {
  list: (params: ArticleQuery) => get<Paged<Article>>('/articles', params as Record<string, unknown>),
  detail: (id: number) => get<Article>(`/articles/${id}`),
  toggleLike: (id: number) => post<{ liked: boolean; likeCount: number }>(`/articles/${id}/like`),
  liked: (id: number) => get<boolean>(`/articles/${id}/liked`),
  adminList: (params: { page?: number; pageSize?: number; keyword?: string }) =>
    get<Paged<Article>>('/articles/admin', params),
  getForEdit: (id: number) => get<{ article: Article; tagIds: number[] }>(`/articles/admin/${id}`),
  create: (data: ArticleSave) => post<number>('/articles', data),
  update: (id: number, data: ArticleSave) => put<void>(`/articles/${id}`, data),
  remove: (id: number) => del<void>(`/articles/${id}`)
}

// ---------- 分类 ----------
export const categoryApi = {
  list: () => get<Category[]>('/categories'),
  create: (data: { name: string; description?: string; sort: number }) => post<number>('/categories', data),
  update: (id: number, data: { name: string; description?: string; sort: number }) =>
    put<void>(`/categories/${id}`, data),
  remove: (id: number) => del<void>(`/categories/${id}`)
}

// ---------- 标签 ----------
export const tagApi = {
  list: () => get<Tag[]>('/tags'),
  create: (name: string) => post<number>('/tags', { name }),
  remove: (id: number) => del<void>(`/tags/${id}`)
}

// ---------- 评论 ----------
export const commentApi = {
  byArticle: (articleId: number) => get<Comment[]>(`/comments/article/${articleId}`),
  create: (data: { articleId: number; content: string; parentId?: number }) =>
    post<Comment>('/comments', { parentId: 0, ...data }),
  adminList: (params: { page?: number; pageSize?: number }) => get<Paged<Comment>>('/comments/admin', params),
  remove: (id: number) => del<void>(`/comments/${id}`)
}

// ---------- 统计 ----------
export const statsApi = {
  site: () => get<SiteStats>('/stats'),
  archive: () => get<ArchiveGroup[]>('/stats/archive'),
  dashboard: () => get<DashboardStats>('/stats/dashboard')
}
