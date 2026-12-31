<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import type { FormInstance, FormRules } from 'element-plus'
import { menuApi } from '@/api'
import { useUserStore } from '@/stores/user'
import type { MenuNode } from '@/types'

const userStore = useUserStore()
const tree = ref<MenuNode[]>([])
const loading = ref(false)

const dialogVisible = ref(false)
const editingId = ref<number | null>(null)
const formRef = ref<FormInstance>()
const saving = ref(false)

const form = reactive({
  parentId: 0,
  name: '',
  type: 1,
  path: '',
  permCode: '',
  icon: '',
  sort: 0
})

const rules: FormRules = {
  name: [{ required: true, message: '请输入名称', trigger: 'blur' }],
  path: [{
    validator: (_r, value, cb) => {
      if (form.type === 1 && !value) cb(new Error('页面类型必须填写路由路径'))
      else cb()
    },
    trigger: 'blur'
  }],
  permCode: [{
    validator: (_r, value, cb) => {
      if (form.type === 2 && !value) cb(new Error('按钮类型必须填写权限码'))
      else cb()
    },
    trigger: 'blur'
  }]
}

/** 父级候选：目录与页面（按钮不能挂子级），编辑时排除自身 */
const parentOptions = computed(() => {
  const flat: { id: number; label: string }[] = [{ id: 0, label: '顶级' }]
  const walk = (nodes: MenuNode[], depth: number) => {
    for (const n of nodes) {
      if (n.type === 2 || n.id === editingId.value) continue
      flat.push({ id: n.id, label: `${'　'.repeat(depth)}${n.name}` })
      walk(n.children || [], depth + 1)
    }
  }
  walk(tree.value, 0)
  return flat
})

const typeText = (t: number) => (t === 0 ? '目录' : t === 1 ? '页面' : '按钮')
const typeTag = (t: number) => (t === 0 ? 'info' : t === 1 ? 'success' : 'warning')

async function load() {
  loading.value = true
  try {
    tree.value = await menuApi.tree()
  } finally {
    loading.value = false
  }
}

function openCreate(parent?: MenuNode) {
  editingId.value = null
  form.parentId = parent?.id ?? 0
  form.name = ''
  form.type = parent ? (parent.type === 1 ? 2 : 1) : 1
  form.path = ''
  form.permCode = ''
  form.icon = ''
  form.sort = 0
  dialogVisible.value = true
}

function openEdit(row: MenuNode) {
  editingId.value = row.id
  form.parentId = row.parentId
  form.name = row.name
  form.type = row.type
  form.path = row.path || ''
  form.permCode = row.permCode || ''
  form.icon = row.icon || ''
  form.sort = row.sort
  dialogVisible.value = true
}

async function save() {
  await formRef.value?.validate()
  saving.value = true
  try {
    const payload = {
      parentId: form.parentId,
      name: form.name,
      type: form.type,
      path: form.path || undefined,
      permCode: form.permCode || undefined,
      icon: form.icon || undefined,
      sort: form.sort
    }
    if (editingId.value) await menuApi.update(editingId.value, payload)
    else await menuApi.create(payload)
    ElMessage.success('保存成功')
    dialogVisible.value = false
    load()
  } finally {
    saving.value = false
  }
}

async function remove(id: number) {
  await menuApi.remove(id)
  ElMessage.success('删除成功')
  load()
}

onMounted(load)
</script>

<template>
  <el-card shadow="never">
    <div class="toolbar">
      <el-button v-if="userStore.hasPerm('menu:add')" type="primary" @click="openCreate()">
        <el-icon><Plus /></el-icon>&nbsp;新建菜单
      </el-button>
      <span class="hint">菜单树包含目录、页面与按钮三种类型；按钮的权限码用于接口与前端按钮显隐控制</span>
    </div>

    <el-table :data="tree" v-loading="loading" row-key="id" default-expand-all
      :tree-props="{ children: 'children' }">
      <el-table-column prop="name" label="名称" min-width="200" />
      <el-table-column label="类型" width="90">
        <template #default="{ row }">
          <el-tag :type="typeTag(row.type)" size="small">{{ typeText(row.type) }}</el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="path" label="路由路径" min-width="160" show-overflow-tooltip />
      <el-table-column prop="permCode" label="权限码" min-width="150" show-overflow-tooltip />
      <el-table-column prop="icon" label="图标" width="130" show-overflow-tooltip />
      <el-table-column prop="sort" label="排序" width="70" />
      <el-table-column label="操作" width="200" fixed="right">
        <template #default="{ row }">
          <el-button v-if="userStore.hasPerm('menu:add') && row.type !== 2" link type="primary"
            size="small" @click="openCreate(row)">新增子级</el-button>
          <el-button v-if="userStore.hasPerm('menu:edit')" link type="primary" size="small"
            @click="openEdit(row)">编辑</el-button>
          <el-popconfirm v-if="userStore.hasPerm('menu:delete')" title="删除后相关角色授权同步移除，确认？"
            width="240" @confirm="remove(row.id)">
            <template #reference>
              <el-button link type="danger" size="small">删除</el-button>
            </template>
          </el-popconfirm>
        </template>
      </el-table-column>
    </el-table>

    <el-dialog v-model="dialogVisible" :title="editingId ? '编辑菜单/按钮' : '新建菜单/按钮'" width="500px">
      <el-form ref="formRef" :model="form" :rules="rules" label-width="80px">
        <el-form-item label="父级">
          <el-select v-model="form.parentId" style="width: 100%">
            <el-option v-for="p in parentOptions" :key="p.id" :label="p.label" :value="p.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="类型">
          <el-radio-group v-model="form.type">
            <el-radio-button :value="0">目录</el-radio-button>
            <el-radio-button :value="1">页面</el-radio-button>
            <el-radio-button :value="2">按钮</el-radio-button>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="名称" prop="name">
          <el-input v-model="form.name" maxlength="50" />
        </el-form-item>
        <el-form-item v-if="form.type === 1" label="路由路径" prop="path">
          <el-input v-model="form.path" placeholder="如 /admin/articles" />
        </el-form-item>
        <el-form-item v-if="form.type !== 0" label="权限码" prop="permCode">
          <el-input v-model="form.permCode" placeholder="如 article:add" />
        </el-form-item>
        <el-form-item v-if="form.type !== 2" label="图标">
          <el-input v-model="form.icon" placeholder="Element Plus 图标名，如 Document" />
        </el-form-item>
        <el-form-item label="排序">
          <el-input-number v-model="form.sort" :min="0" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="save">保存</el-button>
      </template>
    </el-dialog>
  </el-card>
</template>

<style scoped>
.toolbar {
  display: flex;
  align-items: center;
  gap: 14px;
  margin-bottom: 14px;
}
.hint {
  color: #909399;
  font-size: 12px;
}
</style>
