export interface UserProfile {
  id: number
  userName: string
  nickName: string
  email?: string
  avatar?: string
  role: number
  createdAt: string
}

export interface MenuNode {
  id: number
  parentId: number
  name: string
  /** 0=目录 1=页面 2=按钮 */
  type: number
  path?: string
  permCode?: string
  icon?: string
  sort: number
  children: MenuNode[]
}

export interface Role {
  id: number
  name: string
  code: string
  description?: string
  createdAt: string
  userCount?: number
}

export interface UserAdmin {
  id: number
  userName: string
  nickName: string
  email?: string
  role: number
  createdAt: string
  roles: { id: number; name: string; code: string }[]
}

export interface Tag {
  id: number
  name: string
  articleCount?: number
}

export interface Category {
  id: number
  name: string
  description?: string
  sort: number
  articleCount?: number
}

export interface Article {
  id: number
  title: string
  summary?: string
  content?: string
  coverImage?: string
  categoryId: number
  authorId: number
  viewCount: number
  likeCount: number
  isPublished: boolean
  isTop: boolean
  createdAt: string
  updatedAt: string
  tags: Tag[]
  categoryName?: string
  authorName?: string
}

export interface Comment {
  id: number
  articleId: number
  userId: number
  content: string
  parentId: number
  createdAt: string
  userNickName?: string
  userAvatar?: string
  articleTitle?: string
  children?: Comment[]
}

export interface Paged<T> {
  total: number
  items: T[]
}

export interface SiteStats {
  articleCount: number
  categoryCount: number
  tagCount: number
  commentCount: number
  userCount: number
  viewTotal: number
  likeTotal: number
}

export interface ArchiveGroup {
  month: string
  count: number
  articles: { id: number; title: string; createdAt: string }[]
}

export interface DashboardStats {
  articleCount: number
  draftCount: number
  commentCount: number
  userCount: number
  viewTotal: number
  likeTotal: number
  recentArticles: Pick<Article, 'id' | 'title' | 'viewCount' | 'likeCount' | 'isPublished' | 'createdAt'>[]
  hotArticles: Pick<Article, 'id' | 'title' | 'viewCount' | 'likeCount'>[]
}
