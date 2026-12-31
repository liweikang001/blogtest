<script setup lang="ts">
import { computed, ref } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useUserStore } from '@/stores/user'
import ChangePasswordDialog from '@/components/ChangePasswordDialog.vue'

const router = useRouter()
const route = useRoute()
const userStore = useUserStore()
const pwdDialogVisible = ref(false)

const activeMenu = computed(() => (route.meta.activeMenu as string) || route.path)

function handleLogout() {
  userStore.logout()
  router.push({ name: 'home' })
}
</script>

<template>
  <el-container class="admin-wrap">
    <el-aside width="210px" class="admin-aside">
      <div class="admin-brand">博客管理后台</div>
      <el-menu :default-active="activeMenu" router background-color="#001529" text-color="#a6adb4"
        active-text-color="#fff" class="admin-menu">
        <template v-for="node in userStore.adminMenus" :key="node.id">
          <!-- 目录 -->
          <el-sub-menu v-if="node.type === 0" :index="`dir-${node.id}`">
            <template #title>
              <el-icon v-if="node.icon"><component :is="node.icon" /></el-icon>
              <span>{{ node.name }}</span>
            </template>
            <el-menu-item v-for="child in node.children" :key="child.id" :index="child.path || ''">
              <el-icon v-if="child.icon"><component :is="child.icon" /></el-icon>
              <span>{{ child.name }}</span>
            </el-menu-item>
          </el-sub-menu>
          <!-- 页面 -->
          <el-menu-item v-else-if="node.type === 1" :index="node.path || ''">
            <el-icon v-if="node.icon"><component :is="node.icon" /></el-icon>
            <span>{{ node.name }}</span>
          </el-menu-item>
        </template>
      </el-menu>
    </el-aside>
    <el-container>
      <el-header class="admin-header">
        <el-link type="primary" @click="router.push('/')">返回前台</el-link>
        <div class="admin-header-right">
          <el-tag v-if="userStore.isAdmin" type="danger" size="small">系统管理员</el-tag>
          <span>{{ userStore.profile?.nickName }}</span>
          <el-button size="small" @click="pwdDialogVisible = true">修改密码</el-button>
          <el-button size="small" @click="handleLogout">退出</el-button>
        </div>
      </el-header>
      <el-main class="admin-main">
        <router-view />
      </el-main>
    </el-container>
    <ChangePasswordDialog v-model="pwdDialogVisible" />
  </el-container>
</template>

<style scoped>
.admin-wrap {
  min-height: 100vh;
}
.admin-aside {
  background: #001529;
}
.admin-brand {
  color: #fff;
  font-size: 16px;
  font-weight: 700;
  text-align: center;
  padding: 18px 0;
}
.admin-menu {
  border-right: none;
}
.admin-header {
  background: #fff;
  display: flex;
  align-items: center;
  justify-content: space-between;
  border-bottom: 1px solid #ebeef5;
}
.admin-header-right {
  display: flex;
  align-items: center;
  gap: 12px;
}
.admin-main {
  background: #f5f7fa;
}
</style>
