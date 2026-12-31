<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useUserStore } from '@/stores/user'
import ChangePasswordDialog from '@/components/ChangePasswordDialog.vue'

const router = useRouter()
const userStore = useUserStore()
const pwdDialogVisible = ref(false)

onMounted(async () => {
  if (userStore.isLoggedIn) {
    if (!userStore.profile) await userStore.fetchProfile()
    await userStore.fetchPermissions()
  }
})

function handleLogout() {
  userStore.logout()
  router.push({ name: 'home' })
}
</script>

<template>
  <div>
    <el-menu mode="horizontal" :ellipsis="false" router class="front-nav">
      <el-menu-item index="/" class="brand">我的博客</el-menu-item>
      <el-menu-item index="/">首页</el-menu-item>
      <el-menu-item index="/archive">归档</el-menu-item>
      <div class="flex-grow" />
      <template v-if="userStore.isLoggedIn">
        <el-menu-item v-if="userStore.canAccessAdmin" index="/admin">后台管理</el-menu-item>
        <el-sub-menu index="user">
          <template #title>{{ userStore.profile?.nickName || '用户' }}</template>
          <el-menu-item @click="pwdDialogVisible = true">修改密码</el-menu-item>
          <el-menu-item @click="handleLogout">退出登录</el-menu-item>
        </el-sub-menu>
      </template>
      <template v-else>
        <el-menu-item index="/login">登录</el-menu-item>
        <el-menu-item index="/register">注册</el-menu-item>
      </template>
    </el-menu>
    <div class="page-container">
      <router-view />
    </div>
    <el-footer class="front-footer">Powered by Vue3 + ASP.NET Core</el-footer>
    <ChangePasswordDialog v-model="pwdDialogVisible" />
  </div>
</template>

<style scoped>
.front-nav {
  padding: 0 24px;
  position: sticky;
  top: 0;
  z-index: 100;
}
.brand {
  font-size: 18px;
  font-weight: 700;
}
.flex-grow {
  flex-grow: 1;
}
.front-footer {
  text-align: center;
  color: #909399;
  font-size: 13px;
  padding: 24px 0;
}
</style>
