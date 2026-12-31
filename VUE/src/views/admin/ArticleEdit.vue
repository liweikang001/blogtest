<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import type { FormInstance, FormRules } from 'element-plus'
import { marked } from 'marked'
import { articleApi, categoryApi, tagApi } from '@/api'
import type { Category, Tag } from '@/types'

const route = useRoute()
const router = useRouter()

const articleId = computed(() => (route.params.id ? Number(route.params.id) : null))
const formRef = ref<FormInstance>()
const saving = ref(false)
const categories = ref<Category[]>([])
const tags = ref<Tag[]>([])
const showPreview = ref(false)

const form = reactive({
  title: '',
  summary: '',
  content: '',
  coverImage: '',
  categoryId: undefined as number | undefined,
  tagIds: [] as number[],
  isPublished: true,
  isTop: false
})

const rules: FormRules = {
  title: [{ required: true, message: '请输入标题', trigger: 'blur' }],
  content: [{ required: true, message: '请输入正文', trigger: 'blur' }],
  categoryId: [{ required: true, message: '请选择分类', trigger: 'change' }]
}

const previewHtml = computed(() => (form.content ? (marked.parse(form.content) as string) : ''))

async function save() {
  await formRef.value?.validate()
  saving.value = true
  try {
    const payload = {
      title: form.title,
      summary: form.summary || undefined,
      content: form.content,
      coverImage: form.coverImage || undefined,
      categoryId: form.categoryId!,
      tagIds: form.tagIds,
      isPublished: form.isPublished,
      isTop: form.isTop
    }
    if (articleId.value) {
      await articleApi.update(articleId.value, payload)
      ElMessage.success('保存成功')
    } else {
      await articleApi.create(payload)
      ElMessage.success('创建成功')
    }
    router.push('/admin/articles')
  } finally {
    saving.value = false
  }
}

onMounted(async () => {
  categories.value = await categoryApi.list()
  tags.value = await tagApi.list()
  if (articleId.value) {
    const { article, tagIds } = await articleApi.getForEdit(articleId.value)
    form.title = article.title
    form.summary = article.summary || ''
    form.content = article.content || ''
    form.coverImage = article.coverImage || ''
    form.categoryId = article.categoryId
    form.tagIds = tagIds
    form.isPublished = article.isPublished
    form.isTop = article.isTop
  }
})
</script>

<template>
  <el-card shadow="never">
    <template #header>{{ articleId ? '编辑文章' : '写文章' }}（正文支持 Markdown）</template>
    <el-form ref="formRef" :model="form" :rules="rules" label-width="80px">
      <el-form-item label="标题" prop="title">
        <el-input v-model="form.title" maxlength="200" show-word-limit />
      </el-form-item>
      <el-form-item label="分类" prop="categoryId">
        <el-select v-model="form.categoryId" placeholder="选择分类" style="width: 240px">
          <el-option v-for="c in categories" :key="c.id" :label="c.name" :value="c.id" />
        </el-select>
      </el-form-item>
      <el-form-item label="标签">
        <el-select v-model="form.tagIds" multiple placeholder="选择标签（可多选）" style="width: 100%">
          <el-option v-for="t in tags" :key="t.id" :label="t.name" :value="t.id" />
        </el-select>
      </el-form-item>
      <el-form-item label="摘要">
        <el-input v-model="form.summary" type="textarea" :rows="2" maxlength="500" show-word-limit />
      </el-form-item>
      <el-form-item label="封面图">
        <el-input v-model="form.coverImage" placeholder="图片 URL，选填" />
      </el-form-item>
      <el-form-item label="正文" prop="content">
        <div class="editor-toolbar">
          <el-switch v-model="showPreview" active-text="预览" />
        </div>
        <el-input v-if="!showPreview" v-model="form.content" type="textarea" :rows="16"
          placeholder="使用 Markdown 编写正文…" />
        <div v-else class="markdown-body preview card" v-html="previewHtml" />
      </el-form-item>
      <el-form-item label="发布">
        <el-switch v-model="form.isPublished" active-text="发布" inactive-text="存草稿" />
        <el-switch v-model="form.isTop" active-text="置顶" style="margin-left: 24px" />
      </el-form-item>
      <el-form-item>
        <el-button type="primary" :loading="saving" @click="save">保存</el-button>
        <el-button @click="router.back()">返回</el-button>
      </el-form-item>
    </el-form>
  </el-card>
</template>

<style scoped>
.editor-toolbar {
  margin-bottom: 8px;
}
.preview {
  width: 100%;
  min-height: 300px;
}
</style>
