<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { tagApi } from '@/api'
import { useUserStore } from '@/stores/user'
import type { Tag } from '@/types'

const userStore = useUserStore()

const items = ref<Tag[]>([])
const loading = ref(false)
const newName = ref('')
const creating = ref(false)

async function load() {
  loading.value = true
  try {
    items.value = await tagApi.list()
  } finally {
    loading.value = false
  }
}

async function create() {
  const name = newName.value.trim()
  if (!name) {
    ElMessage.warning('请输入标签名')
    return
  }
  creating.value = true
  try {
    await tagApi.create(name)
    newName.value = ''
    ElMessage.success('创建成功')
    load()
  } finally {
    creating.value = false
  }
}

async function remove(id: number) {
  await tagApi.remove(id)
  ElMessage.success('删除成功')
  load()
}

onMounted(load)
</script>

<template>
  <el-card shadow="never" v-loading="loading">
    <div class="toolbar" v-if="userStore.hasPerm('tag:add')">
      <el-input v-model="newName" placeholder="新标签名称" style="width: 240px" maxlength="50"
        @keyup.enter="create" />
      <el-button type="primary" :loading="creating" @click="create">
        <el-icon><Plus /></el-icon>&nbsp;新建标签
      </el-button>
    </div>
    <el-empty v-if="items.length === 0" description="暂无标签" />
    <div class="tag-list">
      <el-tag v-for="t in items" :key="t.id" size="large" :closable="userStore.hasPerm('tag:delete')"
        class="tag-item" @close="remove(t.id)">
        {{ t.name }}（{{ t.articleCount }} 篇）
      </el-tag>
    </div>
  </el-card>
</template>

<style scoped>
.toolbar {
  display: flex;
  gap: 10px;
  margin-bottom: 16px;
}
.tag-item {
  margin: 0 10px 10px 0;
}
</style>
