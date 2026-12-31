import { createRouter, createWebHistory } from 'vue-router'
import { useUserStore } from '@/stores/user'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: '/',
      component: () => import('@/layouts/FrontLayout.vue'),
      children: [
        { path: '', name: 'home', component: () => import('@/views/front/Home.vue') },
        { path: 'article/:id', name: 'article', component: () => import('@/views/front/ArticleDetail.vue') },
        { path: 'archive', name: 'archive', component: () => import('@/views/front/Archive.vue') },
        { path: 'login', name: 'login', component: () => import('@/views/front/Login.vue') },
        { path: 'register', name: 'register', component: () => import('@/views/front/Register.vue') }
      ]
    },
    {
      path: '/admin',
      component: () => import('@/layouts/AdminLayout.vue'),
      children: [
        { path: '', name: 'dashboard', component: () => import('@/views/admin/Dashboard.vue'), meta: { perm: 'dashboard:view' } },
        { path: 'articles', name: 'admin-articles', component: () => import('@/views/admin/ArticleList.vue'), meta: { perm: 'article:list' } },
        { path: 'articles/new', name: 'article-new', component: () => import('@/views/admin/ArticleEdit.vue'), meta: { perm: 'article:add', activeMenu: '/admin/articles/new' } },
        { path: 'articles/:id/edit', name: 'article-edit', component: () => import('@/views/admin/ArticleEdit.vue'), meta: { perm: 'article:edit', activeMenu: '/admin/articles' } },
        { path: 'categories', name: 'admin-categories', component: () => import('@/views/admin/Categories.vue'), meta: { perm: 'category:list' } },
        { path: 'tags', name: 'admin-tags', component: () => import('@/views/admin/Tags.vue'), meta: { perm: 'tag:list' } },
        { path: 'comments', name: 'admin-comments', component: () => import('@/views/admin/Comments.vue'), meta: { perm: 'comment:list' } },
        { path: 'users', name: 'admin-users', component: () => import('@/views/admin/Users.vue'), meta: { perm: 'user:list' } },
        { path: 'roles', name: 'admin-roles', component: () => import('@/views/admin/Roles.vue'), meta: { perm: 'role:list' } },
        { path: 'menus', name: 'admin-menus', component: () => import('@/views/admin/Menus.vue'), meta: { perm: 'menu:list' } }
      ]
    },
    { path: '/:pathMatch(.*)*', redirect: '/' }
  ]
})

router.beforeEach(async (to) => {
  if (!to.path.startsWith('/admin')) return true

  const store = useUserStore()
  if (!store.isLoggedIn) return { name: 'login', query: { redirect: to.fullPath } }
  if (!store.profile) await store.fetchProfile()
  await store.fetchPermissions()

  if (!store.canAccessAdmin) return { name: 'home' }

  const perm = to.meta.perm as string | undefined
  if (perm && !store.hasPerm(perm)) {
    const fallback = store.firstAdminPath()
    if (fallback && fallback !== to.path) return fallback
    return { name: 'home' }
  }
  return true
})

export default router
