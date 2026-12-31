<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { commentApi } from '@/api'
import { useUserStore } from '@/stores/user'
import type { Comment } from '@/types'

const userStore = useUserStore()

const items = ref<Comment[]>([])
const total = ref(0)
const loading = ref(false)
const query = reactive({ page: 1, pageSize: 10 })

async function load() {
  loading.value = true
  try {
    const result = await commentApi.adminList(query)
    items.value = result.items
    total.value = result.total
  } finally {
    loading.value = false
  }
}

async function remove(id: number) {
  await commentApi.remove(id)
  ElMessage.success('删除成功')
  load()
}

onMounted(load)
</script>

<template>
  <el-card shadow="never">
    <el-table :data="items" v-loading="loading" stripe>
      <el-table-column prop="id" label="ID" width="70" />
      <el-table-column prop="userNickName" label="用户" width="130" />
      <el-table-column prop="content" label="内容" min-width="240" show-overflow-tooltip />
      <el-table-column prop="articleTitle" label="所属文章" min-width="160" show-overflow-tooltip />
      <el-table-column label="类型" width="80">
        <template #default="{ row }">
          <el-tag size="small" :type="row.parentId ? 'warning' : 'success'">
            {{ row.parentId ? '回复' : '评论' }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column label="时间" width="170">
        <template #default="{ row }">{{ new Date(row.createdAt).toLocaleString() }}</template>
      </el-table-column>
      <el-table-column label="操作" width="90" fixed="right">
        <template #default="{ row }">
          <el-popconfirm v-if="userStore.hasPerm('comment:delete')" title="删除该评论及其回复？" @confirm="remove(row.id)">
            <template #reference>
              <el-button link type="danger" size="small">删除</el-button>
            </template>
          </el-popconfirm>
        </template>
      </el-table-column>
    </el-table>
    <el-pagination class="pager" background layout="prev, pager, next, total" :total="total"
      :page-size="query.pageSize" :current-page="query.page"
      @current-change="(p: number) => { query.page = p; load() }" />
  </el-card>
</template>

<style scoped>
.pager {
  margin-top: 14px;
  justify-content: flex-end;
}
</style>
