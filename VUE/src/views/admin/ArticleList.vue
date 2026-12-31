<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { articleApi } from '@/api'
import { useUserStore } from '@/stores/user'
import type { Article } from '@/types'

const router = useRouter()
const userStore = useUserStore()
const loading = ref(false)
const items = ref<Article[]>([])
const total = ref(0)
const query = reactive({ page: 1, pageSize: 10, keyword: '' })

async function load() {
  loading.value = true
  try {
    const result = await articleApi.adminList({
      page: query.page,
      pageSize: query.pageSize,
      keyword: query.keyword || undefined
    })
    items.value = result.items
    total.value = result.total
  } finally {
    loading.value = false
  }
}

async function remove(id: number) {
  await articleApi.remove(id)
  ElMessage.success('删除成功')
  load()
}

onMounted(load)
</script>

<template>
  <el-card shadow="never">
    <div class="toolbar">
      <el-input v-model="query.keyword" placeholder="按标题搜索" clearable style="width: 240px"
        @keyup.enter="query.page = 1; load()" @clear="load" />
      <el-button @click="query.page = 1; load()">搜索</el-button>
      <div class="spacer" />
      <el-button v-if="userStore.hasPerm('article:add')" type="primary"
        @click="router.push('/admin/articles/new')">
        <el-icon><Plus /></el-icon>&nbsp;写文章
      </el-button>
    </div>

    <el-table :data="items" v-loading="loading" stripe>
      <el-table-column prop="id" label="ID" width="70" />
      <el-table-column prop="title" label="标题" min-width="200" show-overflow-tooltip />
      <el-table-column prop="categoryName" label="分类" width="120" />
      <el-table-column label="状态" width="90">
        <template #default="{ row }">
          <el-tag :type="row.isPublished ? 'success' : 'info'" size="small">
            {{ row.isPublished ? '已发布' : '草稿' }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column label="置顶" width="70">
        <template #default="{ row }">
          <el-tag v-if="row.isTop" type="danger" size="small">置顶</el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="viewCount" label="浏览" width="80" />
      <el-table-column prop="likeCount" label="点赞" width="80" />
      <el-table-column label="创建时间" width="170">
        <template #default="{ row }">{{ new Date(row.createdAt).toLocaleString() }}</template>
      </el-table-column>
      <el-table-column label="操作" width="160" fixed="right">
        <template #default="{ row }">
          <el-button v-if="userStore.hasPerm('article:edit')" link type="primary" size="small"
            @click="router.push(`/admin/articles/${row.id}/edit`)">编辑</el-button>
          <el-button link type="info" size="small"
            @click="router.push(`/article/${row.id}`)">查看</el-button>
          <el-popconfirm v-if="userStore.hasPerm('article:delete')"
            title="删除文章将同时删除其评论与点赞，确认？" width="260" @confirm="remove(row.id)">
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
.toolbar {
  display: flex;
  gap: 10px;
  margin-bottom: 14px;
}
.spacer {
  flex-grow: 1;
}
.pager {
  margin-top: 14px;
  justify-content: flex-end;
}
</style>
