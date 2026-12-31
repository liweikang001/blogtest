<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { statsApi } from '@/api'
import type { ArchiveGroup } from '@/types'

const groups = ref<ArchiveGroup[]>([])
const loading = ref(false)

onMounted(async () => {
  loading.value = true
  try {
    groups.value = await statsApi.archive()
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <div class="card" v-loading="loading">
    <h2>文章归档</h2>
    <el-empty v-if="!loading && groups.length === 0" description="暂无文章" />
    <el-timeline v-else>
      <el-timeline-item v-for="g in groups" :key="g.month" :timestamp="`${g.month}（${g.count} 篇）`"
        placement="top" type="primary">
        <div v-for="a in g.articles" :key="a.id" class="archive-item">
          <router-link :to="`/article/${a.id}`" class="article-title-link">{{ a.title }}</router-link>
          <span class="archive-date">{{ new Date(a.createdAt).toLocaleDateString() }}</span>
        </div>
      </el-timeline-item>
    </el-timeline>
  </div>
</template>

<style scoped>
.archive-item {
  display: flex;
  justify-content: space-between;
  padding: 6px 0;
}
.archive-date {
  color: #909399;
  font-size: 13px;
}
</style>
