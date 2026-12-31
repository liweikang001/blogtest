<script setup lang="ts">
import { nextTick, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import type { FormInstance, FormRules, ElTree } from 'element-plus'
import { menuApi, roleApi } from '@/api'
import { useUserStore } from '@/stores/user'
import type { MenuNode, Role } from '@/types'

const userStore = useUserStore()
const items = ref<Role[]>([])
const loading = ref(false)

// 角色编辑
const dialogVisible = ref(false)
const editingId = ref<number | null>(null)
const formRef = ref<FormInstance>()
const saving = ref(false)
const form = reactive({ name: '', code: '', description: '' })
const rules: FormRules = {
  name: [{ required: true, message: '请输入角色名称', trigger: 'blur' }],
  code: [
    { required: true, message: '请输入角色编码', trigger: 'blur' },
    { pattern: /^[a-zA-Z][a-zA-Z0-9_]*$/, message: '字母开头，仅字母/数字/下划线', trigger: 'blur' }
  ]
}

// 菜单授权
const menuDialogVisible = ref(false)
const assigning = ref(false)
const currentRole = ref<Role | null>(null)
const menuTree = ref<MenuNode[]>([])
const treeRef = ref<InstanceType<typeof ElTree>>()
const checkedMenuIds = ref<number[]>([])

async function load() {
  loading.value = true
  try {
    items.value = await roleApi.list()
  } finally {
    loading.value = false
  }
}

function openCreate() {
  editingId.value = null
  form.name = ''
  form.code = ''
  form.description = ''
  dialogVisible.value = true
}

function openEdit(row: Role) {
  editingId.value = row.id
  form.name = row.name
  form.code = row.code
  form.description = row.description || ''
  dialogVisible.value = true
}

async function save() {
  await formRef.value?.validate()
  saving.value = true
  try {
    const payload = { name: form.name, code: form.code, description: form.description || undefined }
    if (editingId.value) await roleApi.update(editingId.value, payload)
    else await roleApi.create(payload)
    ElMessage.success('保存成功')
    dialogVisible.value = false
    load()
  } finally {
    saving.value = false
  }
}

async function remove(id: number) {
  await roleApi.remove(id)
  ElMessage.success('删除成功')
  load()
}

async function openAssignMenus(row: Role) {
  currentRole.value = row
  if (menuTree.value.length === 0) menuTree.value = await menuApi.tree()
  checkedMenuIds.value = await roleApi.getMenus(row.id)
  menuDialogVisible.value = true
  await nextTick()
  // 仅设置叶子节点，父级由半选状态自动推导，避免整棵子树被误选
  const parentIds = new Set<number>()
  const collectParents = (nodes: MenuNode[]) => {
    for (const n of nodes) {
      if (n.children?.length) {
        parentIds.add(n.id)
        collectParents(n.children)
      }
    }
  }
  collectParents(menuTree.value)
  treeRef.value?.setCheckedKeys(checkedMenuIds.value.filter((id) => !parentIds.has(id)))
}

async function saveAssignMenus() {
  if (!currentRole.value || !treeRef.value) return
  assigning.value = true
  try {
    const checked = treeRef.value.getCheckedKeys() as number[]
    const halfChecked = treeRef.value.getHalfCheckedKeys() as number[]
    await roleApi.assignMenus(currentRole.value.id, [...checked, ...halfChecked])
    ElMessage.success('菜单授权成功')
    menuDialogVisible.value = false
  } finally {
    assigning.value = false
  }
}

onMounted(load)
</script>

<template>
  <el-card shadow="never">
    <div class="toolbar">
      <el-button v-if="userStore.hasPerm('role:add')" type="primary" @click="openCreate">
        <el-icon><Plus /></el-icon>&nbsp;新建角色
      </el-button>
    </div>

    <el-table :data="items" v-loading="loading" stripe>
      <el-table-column prop="id" label="ID" width="70" />
      <el-table-column prop="name" label="角色名称" width="150" />
      <el-table-column prop="code" label="编码" width="140" />
      <el-table-column prop="description" label="描述" min-width="200" show-overflow-tooltip />
      <el-table-column prop="userCount" label="用户数" width="90" />
      <el-table-column label="操作" width="230" fixed="right">
        <template #default="{ row }">
          <template v-if="row.code !== 'super_admin'">
            <el-button v-if="userStore.hasPerm('role:assign-menu')" link type="primary" size="small"
              @click="openAssignMenus(row)">分配菜单</el-button>
            <el-button v-if="userStore.hasPerm('role:edit')" link type="primary" size="small"
              @click="openEdit(row)">编辑</el-button>
            <el-popconfirm v-if="userStore.hasPerm('role:delete')" title="删除角色将解除其用户关联与授权，确认？"
              width="260" @confirm="remove(row.id)">
              <template #reference>
                <el-button link type="danger" size="small">删除</el-button>
              </template>
            </el-popconfirm>
          </template>
          <el-tag v-else type="danger" size="small">内置角色，全部权限</el-tag>
        </template>
      </el-table-column>
    </el-table>

    <el-dialog v-model="dialogVisible" :title="editingId ? '编辑角色' : '新建角色'" width="440px">
      <el-form ref="formRef" :model="form" :rules="rules" label-width="70px">
        <el-form-item label="名称" prop="name">
          <el-input v-model="form.name" maxlength="50" />
        </el-form-item>
        <el-form-item label="编码" prop="code">
          <el-input v-model="form.code" maxlength="50" placeholder="如 editor" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="form.description" type="textarea" :rows="2" maxlength="200" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="save">保存</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="menuDialogVisible" :title="`为「${currentRole?.name}」分配菜单与按钮权限`" width="480px">
      <el-tree ref="treeRef" :data="menuTree" show-checkbox node-key="id" default-expand-all
        :props="{ label: 'name', children: 'children' }">
        <template #default="{ data }">
          <span>
            {{ data.name }}
            <el-tag v-if="data.type === 2" size="small" type="warning" class="tree-tag">按钮</el-tag>
            <el-tag v-else-if="data.type === 0" size="small" type="info" class="tree-tag">目录</el-tag>
          </span>
        </template>
      </el-tree>
      <template #footer>
        <el-button @click="menuDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="assigning" @click="saveAssignMenus">保存授权</el-button>
      </template>
    </el-dialog>
  </el-card>
</template>

<style scoped>
.toolbar {
  margin-bottom: 14px;
}
.tree-tag {
  margin-left: 6px;
}
</style>
