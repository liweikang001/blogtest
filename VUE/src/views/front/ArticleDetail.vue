<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { marked } from 'marked'
import { articleApi, commentApi } from '@/api'
import { useUserStore } from '@/stores/user'
import type { Article, Comment } from '@/types'

const route = useRoute()
const router = useRouter()
const userStore = useUserStore()

const article = ref<Article | null>(null)
const comments = ref<Comment[]>([])
const liked = ref(false)
const likeCount = ref(0)
const newComment = ref('')
const replyTo = ref<Comment | null>(null)
const submitting = ref(false)

const contentHtml = computed(() =>
  article.value?.content ? (marked.parse(article.value.content) as string) : ''
)

const topComments = computed(() => {
  const tops = comments.value.filter((c) => c.parentId === 0)
  return tops.map((t) => ({
    ...t,
    children: comments.value.filter((c) => c.parentId === t.id)
  }))
})

async function load() {
  const id = Number(route.params.id)
  article.value = await articleApi.detail(id)
  likeCount.value = article.value.likeCount
  comments.value = await commentApi.byArticle(id)
  if (userStore.isLoggedIn) {
    liked.value = await articleApi.liked(id)
  }
}

async function toggleLike() {
  if (!userStore.isLoggedIn) {
    router.push({ name: 'login', query: { redirect: route.fullPath } })
    return
  }
  const result = await articleApi.toggleLike(article.value!.id)
  liked.value = result.liked
  likeCount.value = result.likeCount
}

async function submitComment() {
  if (!userStore.isLoggedIn) {
    router.push({ name: 'login', query: { redirect: route.fullPath } })
    return
  }
  if (!newComment.value.trim()) {
    ElMessage.warning('请输入评论内容')
    return
  }
  submitting.value = true
  try {
    await commentApi.create({
      articleId: article.value!.id,
      content: newComment.value.trim(),
      parentId: replyTo.value?.id ?? 0
    })
    newComment.value = ''
    replyTo.value = null
    comments.value = await commentApi.byArticle(article.value!.id)
    ElMessage.success('评论成功')
  } finally {
    submitting.value = false
  }
}

async function removeComment(id: number) {
  await commentApi.remove(id)
  comments.value = await commentApi.byArticle(article.value!.id)
}

function canDelete(c: Comment) {
  return userStore.hasPerm('comment:delete') || userStore.profile?.id === c.userId
}

watch(() => route.params.id, load)
onMounted(load)
</script>

<template>
  <div v-if="article">
    <div class="card">
      <h1 class="detail-title">{{ article.title }}</h1>
      <div class="detail-meta">
        <span>{{ article.authorName }}</span>
        <el-tag size="small">{{ article.categoryName }}</el-tag>
        <el-tag v-for="t in article.tags" :key="t.id" size="small" type="info">{{ t.name }}</el-tag>
        <span>{{ new Date(article.createdAt).toLocaleString() }}</span>
        <span><el-icon><View /></el-icon> {{ article.viewCount }}</span>
      </div>
      <el-divider />
      <div class="markdown-body" v-html="contentHtml" />
      <el-divider />
      <div class="like-row">
        <el-button :type="liked ? 'primary' : 'default'" round @click="toggleLike">
          <el-icon><Star /></el-icon>&nbsp;{{ liked ? '已点赞' : '点赞' }} ({{ likeCount }})
        </el-button>
      </div>
    </div>

    <div class="card">
      <h3>评论 ({{ comments.length }})</h3>
      <div v-if="replyTo" class="reply-hint">
        回复 @{{ replyTo.userNickName }}
        <el-button link type="info" size="small" @click="replyTo = null">取消</el-button>
      </div>
      <el-input v-model="newComment" type="textarea" :rows="3" maxlength="1000" show-word-limit
        :placeholder="userStore.isLoggedIn ? '写下你的评论…' : '登录后参与评论'" />
      <div class="comment-submit">
        <el-button type="primary" :loading="submitting" @click="submitComment">
          {{ userStore.isLoggedIn ? '发表评论' : '登录后评论' }}
        </el-button>
      </div>

      <el-empty v-if="comments.length === 0" description="暂无评论，来抢沙发" :image-size="80" />
      <div v-for="c in topComments" :key="c.id" class="comment-item">
        <div class="comment-head">
          <el-avatar :size="32" :src="c.userAvatar">{{ c.userNickName?.charAt(0) }}</el-avatar>
          <div>
            <div class="comment-user">{{ c.userNickName }}</div>
            <div class="comment-time">{{ new Date(c.createdAt).toLocaleString() }}</div>
          </div>
          <div class="comment-actions">
            <el-button link type="primary" size="small" @click="replyTo = c">回复</el-button>
            <el-popconfirm v-if="canDelete(c)" title="确认删除该评论？" @confirm="removeComment(c.id)">
              <template #reference>
                <el-button link type="danger" size="small">删除</el-button>
              </template>
            </el-popconfirm>
          </div>
        </div>
        <div class="comment-content">{{ c.content }}</div>
        <div v-for="child in c.children" :key="child.id" class="comment-child">
          <div class="comment-head">
            <span class="comment-user">{{ child.userNickName }}</span>
            <span class="comment-time">{{ new Date(child.createdAt).toLocaleString() }}</span>
            <div class="comment-actions">
              <el-button link type="primary" size="small" @click="replyTo = c">回复</el-button>
              <el-popconfirm v-if="canDelete(child)" title="确认删除该评论？" @confirm="removeComment(child.id)">
                <template #reference>
                  <el-button link type="danger" size="small">删除</el-button>
                </template>
              </el-popconfirm>
            </div>
          </div>
          <div class="comment-content">{{ child.content }}</div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.detail-title {
  margin: 0 0 12px;
}
.detail-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
  color: #909399;
  font-size: 13px;
}
.detail-meta span {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}
.like-row {
  text-align: center;
}
.reply-hint {
  margin-bottom: 8px;
  color: #409eff;
}
.comment-submit {
  margin: 12px 0 20px;
  text-align: right;
}
.comment-item {
  padding: 14px 0;
  border-top: 1px solid #ebeef5;
}
.comment-head {
  display: flex;
  align-items: center;
  gap: 10px;
}
.comment-user {
  font-weight: 600;
  font-size: 14px;
}
.comment-time {
  color: #909399;
  font-size: 12px;
}
.comment-actions {
  margin-left: auto;
}
.comment-content {
  margin: 8px 0 0 42px;
  white-space: pre-wrap;
}
.comment-child {
  margin: 12px 0 0 42px;
  padding: 10px;
  background: #f8f9fb;
  border-radius: 6px;
}
.comment-child .comment-content {
  margin-left: 0;
}
</style>
