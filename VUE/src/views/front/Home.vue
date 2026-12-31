<script setup lang="ts">
import { onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { articleApi, categoryApi, statsApi, tagApi } from '@/api'
import type { Article, Category, SiteStats, Tag } from '@/types'

const route = useRoute()
const router = useRouter()

const loading = ref(false)
const articles = ref<Article[]>([])
const total = ref(0)
const categories = ref<Category[]>([])
const tags = ref<Tag[]>([])
const stats = ref<SiteStats | null>(null)

const query = reactive({
  page: 1,
  pageSize: 10,
  categoryId: undefined as number | undefined,
  tagId: undefined as number | undefined,
  keyword: ''
})

async function loadArticles() {
  loading.value = true
  try {
    const result = await articleApi.list({
      page: query.page,
      pageSize: query.pageSize,
      categoryId: query.categoryId,
      tagId: query.tagId,
      keyword: query.keyword || undefined
    })
    articles.value = result.items
    total.value = result.total
  } finally {
    loading.value = false
  }
}

function applyRouteQuery() {
  query.categoryId = route.query.categoryId ? Number(route.query.categoryId) : undefined
  query.tagId = route.query.tagId ? Number(route.query.tagId) : undefined
  query.page = 1
  loadArticles()
}

function filterBy(routeKey: 'categoryId' | 'tagId', id?: number) {
  const q: Record<string, string> = {}
  if (id) q[routeKey] = String(id)
  router.push({ name: 'home', query: q })
}

function search() {
  query.page = 1
  loadArticles()
}

watch(() => route.query, applyRouteQuery)

onMounted(async () => {
  applyRouteQuery()
  categories.value = await categoryApi.list()
  tags.value = await tagApi.list()
  stats.value = await statsApi.site()
})
</script>

<template>
  <el-row :gutter="16">
    <el-col :xs="24" :sm="24" :md="17">
      <div class="card">
        <el-input v-model="query.keyword" placeholder="搜索文章标题或摘要" clearable @keyup.enter="search"
          @clear="search">
          <template #append>
            <el-button @click="search"><el-icon><Search /></el-icon></el-button>
          </template>
        </el-input>
      </div>

      <div v-loading="loading">
        <el-empty v-if="!loading && articles.length === 0" description="暂无文章" />
        <div v-for="a in articles" :key="a.id" class="card article-card">
          <div class="article-head">
            <el-tag v-if="a.isTop" type="danger" size="small">置顶</el-tag>
            <router-link :to="`/article/${a.id}`" class="article-title-link">
              <h2>{{ a.title }}</h2>
            </router-link>
          </div>
          <p class="article-summary">{{ a.summary }}</p>
          <div class="article-meta">
            <span><el-icon><User /></el-icon> {{ a.authorName }}</span>
            <span><el-icon><Folder /></el-icon> {{ a.categoryName }}</span>
            <span><el-icon><View /></el-icon> {{ a.viewCount }}</span>
            <span><el-icon><Star /></el-icon> {{ a.likeCount }}</span>
            <span>{{ new Date(a.createdAt).toLocaleDateString() }}</span>
          </div>
          <div class="article-tags">
            <el-tag v-for="t in a.tags" :key="t.id" size="small" type="info" class="tag-item"
              @click="filterBy('tagId', t.id)">
              {{ t.name }}
            </el-tag>
          </div>
        </div>
      </div>

      <el-pagination v-if="total > query.pageSize" background layout="prev, pager, next, total"
        :total="total" :page-size="query.pageSize" :current-page="query.page"
        @current-change="(p: number) => { query.page = p; loadArticles() }" />
    </el-col>

    <el-col :xs="24" :sm="24" :md="7">
      <div v-if="stats" class="card">
        <h3 class="side-title">站点信息</h3>
        <el-descriptions :column="2" size="small">
          <el-descriptions-item label="文章">{{ stats.articleCount }}</el-descriptions-item>
          <el-descriptions-item label="分类">{{ stats.categoryCount }}</el-descriptions-item>
          <el-descriptions-item label="标签">{{ stats.tagCount }}</el-descriptions-item>
          <el-descriptions-item label="评论">{{ stats.commentCount }}</el-descriptions-item>
          <el-descriptions-item label="浏览">{{ stats.viewTotal }}</el-descriptions-item>
          <el-descriptions-item label="点赞">{{ stats.likeTotal }}</el-descriptions-item>
        </el-descriptions>
      </div>

      <div class="card">
        <h3 class="side-title">分类</h3>
        <div class="side-list">
          <div class="side-item" :class="{ active: !query.categoryId }" @click="filterBy('categoryId')">
            <span>全部</span>
          </div>
          <div v-for="c in categories" :key="c.id" class="side-item"
            :class="{ active: query.categoryId === c.id }" @click="filterBy('categoryId', c.id)">
            <span>{{ c.name }}</span>
            <el-badge :value="c.articleCount" type="info" />
          </div>
        </div>
      </div>

      <div class="card">
        <h3 class="side-title">标签</h3>
        <el-tag v-for="t in tags" :key="t.id" class="tag-item" :type="query.tagId === t.id ? 'primary' : 'info'"
          @click="filterBy('tagId', query.tagId === t.id ? undefined : t.id)">
          {{ t.name }} ({{ t.articleCount }})
        </el-tag>
        <el-empty v-if="tags.length === 0" description="暂无标签" :image-size="60" />
      </div>
    </el-col>
  </el-row>
</template>

<style scoped>
.article-head {
  display: flex;
  align-items: center;
  gap: 8px;
}
.article-head h2 {
  margin: 0;
  font-size: 20px;
}
.article-summary {
  color: #606266;
  margin: 10px 0;
}
.article-meta {
  display: flex;
  flex-wrap: wrap;
  gap: 16px;
  color: #909399;
  font-size: 13px;
}
.article-meta span {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}
.article-tags {
  margin-top: 10px;
}
.tag-item {
  margin: 0 8px 8px 0;
  cursor: pointer;
}
.side-title {
  margin: 0 0 12px;
  font-size: 15px;
}
.side-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 8px 10px;
  border-radius: 6px;
  cursor: pointer;
}
.side-item:hover {
  background: #f5f7fa;
}
.side-item.active {
  color: #409eff;
  background: #ecf5ff;
}
</style>
