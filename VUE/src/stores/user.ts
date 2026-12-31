import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { authApi } from '@/api'
import type { MenuNode, UserProfile } from '@/types'

/** 过滤掉按钮节点，仅保留目录与页面用于侧边栏渲染 */
function toMenuTree(nodes: MenuNode[]): MenuNode[] {
  return nodes
    .filter((n) => n.type !== 2)
    .map((n) => ({ ...n, children: toMenuTree(n.children || []) }))
}

export const useUserStore = defineStore('user', () => {
  const token = ref<string>(localStorage.getItem('blog_token') || '')
  const profile = ref<UserProfile | null>(null)
  const permissions = ref<string[]>([])
  const adminMenus = ref<MenuNode[]>([])
  const isSuperAdmin = ref(false)
  const permsLoaded = ref(false)

  const isLoggedIn = computed(() => !!token.value)
  const isAdmin = computed(() => profile.value?.role === 1 || isSuperAdmin.value)
  const canAccessAdmin = computed(() => isAdmin.value || adminMenus.value.length > 0)

  /** 按钮级权限判断：超管恒为 true */
  function hasPerm(code: string): boolean {
    return isAdmin.value || permissions.value.includes(code)
  }

  function setAuth(newToken: string, user: UserProfile) {
    token.value = newToken
    profile.value = user
    localStorage.setItem('blog_token', newToken)
    permsLoaded.value = false
  }

  async function login(userName: string, password: string) {
    const result = await authApi.login(userName, password)
    setAuth(result.token, result.user)
    await fetchPermissions()
    return result.user
  }

  async function register(data: { userName: string; password: string; nickName?: string; email?: string }) {
    const result = await authApi.register(data)
    setAuth(result.token, result.user)
    await fetchPermissions()
    return result.user
  }

  async function fetchProfile() {
    if (!token.value) return null
    try {
      profile.value = await authApi.me()
    } catch {
      logout()
    }
    return profile.value
  }

  async function fetchPermissions(force = false) {
    if (!token.value || (permsLoaded.value && !force)) return
    try {
      const result = await authApi.menus()
      permissions.value = result.permissions
      adminMenus.value = toMenuTree(result.menus)
      isSuperAdmin.value = result.isSuperAdmin
      permsLoaded.value = true
    } catch {
      permissions.value = []
      adminMenus.value = []
      isSuperAdmin.value = false
    }
  }

  /** 当前用户第一个可访问的后台页面路径 */
  function firstAdminPath(): string | null {
    for (const node of adminMenus.value) {
      if (node.type === 1 && node.path) return node.path
      for (const child of node.children) {
        if (child.type === 1 && child.path) return child.path
      }
    }
    return null
  }

  function logout() {
    token.value = ''
    profile.value = null
    permissions.value = []
    adminMenus.value = []
    isSuperAdmin.value = false
    permsLoaded.value = false
    localStorage.removeItem('blog_token')
  }

  return {
    token, profile, permissions, adminMenus, isSuperAdmin, permsLoaded,
    isLoggedIn, isAdmin, canAccessAdmin,
    hasPerm, login, register, fetchProfile, fetchPermissions, firstAdminPath, logout
  }
})
