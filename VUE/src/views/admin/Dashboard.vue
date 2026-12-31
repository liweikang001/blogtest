<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { statsApi } from '@/api'
import type { DashboardStats } from '@/types'

const stats = ref<DashboardStats | null>(null)

onMounted(async () => {
  stats.value = await statsApi.dashboard()
})
</script>

<template>
  <div v-if="stats">
    <el-row :gutter="16">
      <el-col :span="6" v-for="item in [
        { label: '文章总数', value: stats.articleCount, icon: 'Document' },
        { label: '评论总数', value: stats.commentCount, icon: 'ChatDotRound' },
        { label: '注册用户', value: stats.userCount, icon: 'User' },
        { label: '总浏览量', value: stats.viewTotal, icon: 'View' }
      ]" :key="item.label">
        <el-card shadow="never">
          <el-statistic :title="item.label" :value="item.value" />
        </el-card>
      </el-col>
    </el-row>

    <el-row :gutter="16" class="dash-row">
      <el-col :span="12">
        <el-card shadow="never">
          <template #header>最近文章（草稿 {{ stats.draftCount }} 篇）</template>
          <el-table :data="stats.recentArticles" size="small">
            <el-table-column prop="title" label="标题" show-overflow-tooltip />
            <el-table-column label="状态" width="80">
              <template #default="{ row }">
                <el-tag :type="row.isPublished ? 'success' : 'info'" size="small">
                  {{ row.isPublished ? '已发布' : '草稿' }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="viewCount" label="浏览" width="70" />
            <el-table-column prop="likeCount" label="点赞" width="70" />
          </el-table>
        </el-card>
      </el-col>
      <el-col :span="12">
        <el-card shadow="never">
          <template #header>热门文章 TOP5（总点赞 {{ stats.likeTotal }}）</template>
          <el-table :data="stats.hotArticles" size="small">
            <el-table-column prop="title" label="标题" show-overflow-tooltip />
            <el-table-column prop="viewCount" label="浏览" width="80" />
            <el-table-column prop="likeCount" label="点赞" width="80" />
          </el-table>
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<style scoped>
.dash-row {
  margin-top: 16px;
}
</style>
