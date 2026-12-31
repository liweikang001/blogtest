<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import type { FormInstance, FormRules } from 'element-plus'
import { roleApi, userApi } from '@/api'
import { useUserStore } from '@/stores/user'
import type { Role, UserAdmin } from '@/types'

const userStore = useUserStore()
const items = ref<UserAdmin[]>([])
const total = ref(0)
const loading = ref(false)
const query = reactive({ page: 1, pageSize: 10, keyword: '' })

// 分配角色
const roles = ref<Role[]>([])
const roleDialogVisible = ref(false)
const assigning = ref(false)
const currentUser = ref<UserAdmin | null>(null)
const checkedRoleIds = ref<number[]>([])

// 新增 / 编辑用户
const editDialogVisible = ref(false)
const editingId = ref<number | null>(null)
const editFormRef = ref<FormInstance>()
const saving = ref(false)
const editForm = reactive({ userName: '', password: '', nickName: '', email: '' })
const editRules: FormRules = {
  userName: [
    { required: true, message: '请输入用户名', trigger: 'blur' },
    { min: 3, max: 50, message: '长度 3-50 个字符', trigger: 'blur' }
  ],
  password: [
    { required: true, message: '请输入初始密码', trigger: 'blur' },
    { min: 6, max: 100, message: '长度 6-100 个字符', trigger: 'blur' }
  ],
  nickName: [{ required: true, message: '请输入昵称', trigger: 'blur' }],
  email: [{ type: 'email', message: '邮箱格式不正确', trigger: 'blur' }]
}

// 重置密码
const pwdDialogVisible = ref(false)
const pwdFormRef = ref<FormInstance>()
const resetting = ref(false)
const pwdForm = reactive({ newPassword: '', confirm: '' })
const pwdRules: FormRules = {
  newPassword: [
    { required: true, message: '请输入新密码', trigger: 'blur' },
    { min: 6, max: 100, message: '长度 6-100 个字符', trigger: 'blur' }
  ],
  confirm: [
    { required: true, message: '请再次输入新密码', trigger: 'blur' },
    {
      validator: (_r, value, cb) => {
        if (value !== pwdForm.newPassword) cb(new Error('两次输入的密码不一致'))
        else cb()
      },
      trigger: 'blur'
    }
  ]
}

async function load() {
  loading.value = true
  try {
    const result = await userApi.list({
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

function openCreate() {
  editingId.value = null
  editForm.userName = ''
  editForm.password = ''
  editForm.nickName = ''
  editForm.email = ''
  editDialogVisible.value = true
}

function openEdit(row: UserAdmin) {
  editingId.value = row.id
  editForm.userName = row.userName
  editForm.password = ''
  editForm.nickName = row.nickName
  editForm.email = row.email || ''
  editDialogVisible.value = true
}

async function saveUser() {
  await editFormRef.value?.validate()
  saving.value = true
  try {
    if (editingId.value) {
      await userApi.update(editingId.value, {
        nickName: editForm.nickName,
        email: editForm.email || undefined
      })
      ElMessage.success('用户资料已更新')
    } else {
      await userApi.create({
        userName: editForm.userName,
        password: editForm.password,
        nickName: editForm.nickName || undefined,
        email: editForm.email || undefined
      })
      ElMessage.success('用户创建成功')
    }
    editDialogVisible.value = false
    load()
  } finally {
    saving.value = false
  }
}

async function remove(id: number) {
  await userApi.remove(id)
  ElMessage.success('删除成功')
  load()
}

function openResetPwd(row: UserAdmin) {
  currentUser.value = row
  pwdForm.newPassword = ''
  pwdForm.confirm = ''
  pwdDialogVisible.value = true
}

async function saveResetPwd() {
  await pwdFormRef.value?.validate()
  if (!currentUser.value) return
  resetting.value = true
  try {
    await userApi.resetPassword(currentUser.value.id, pwdForm.newPassword)
    ElMessage.success(`已重置「${currentUser.value.nickName}」的密码`)
    pwdDialogVisible.value = false
  } finally {
    resetting.value = false
  }
}

async function openAssign(row: UserAdmin) {
  currentUser.value = row
  if (roles.value.length === 0) roles.value = await roleApi.list()
  checkedRoleIds.value = await userApi.getRoles(row.id)
  roleDialogVisible.value = true
}

async function saveAssign() {
  if (!currentUser.value) return
  assigning.value = true
  try {
    await userApi.assignRoles(currentUser.value.id, checkedRoleIds.value)
    ElMessage.success('角色分配成功')
    roleDialogVisible.value = false
    load()
  } finally {
    assigning.value = false
  }
}

onMounted(load)
</script>

<template>
  <el-card shadow="never">
    <div class="toolbar">
      <el-input v-model="query.keyword" placeholder="按用户名/昵称搜索" clearable style="width: 240px"
        @keyup.enter="query.page = 1; load()" @clear="load" />
      <el-button @click="query.page = 1; load()">搜索</el-button>
      <div class="spacer" />
      <el-button v-if="userStore.hasPerm('user:add')" type="primary" @click="openCreate">
        <el-icon><Plus /></el-icon>&nbsp;新增用户
      </el-button>
    </div>

    <el-table :data="items" v-loading="loading" stripe>
      <el-table-column prop="id" label="ID" width="70" />
      <el-table-column prop="userName" label="用户名" width="130" />
      <el-table-column prop="nickName" label="昵称" width="130" />
      <el-table-column prop="email" label="邮箱" min-width="150" show-overflow-tooltip />
      <el-table-column label="身份" width="110">
        <template #default="{ row }">
          <el-tag v-if="row.role === 1" type="danger" size="small">系统管理员</el-tag>
          <el-tag v-else type="info" size="small">普通用户</el-tag>
        </template>
      </el-table-column>
      <el-table-column label="已分配角色" min-width="150">
        <template #default="{ row }">
          <el-tag v-for="r in row.roles" :key="r.id" size="small" class="role-tag">{{ r.name }}</el-tag>
          <span v-if="row.roles.length === 0" class="muted">未分配</span>
        </template>
      </el-table-column>
      <el-table-column label="注册时间" width="170">
        <template #default="{ row }">{{ new Date(row.createdAt).toLocaleString() }}</template>
      </el-table-column>
      <el-table-column label="操作" width="270" fixed="right">
        <template #default="{ row }">
          <template v-if="row.role !== 1">
            <el-button v-if="userStore.hasPerm('user:edit')" link type="primary" size="small"
              @click="openEdit(row)">编辑</el-button>
            <el-button v-if="userStore.hasPerm('user:assign-role')" link type="primary" size="small"
              @click="openAssign(row)">分配角色</el-button>
            <el-button v-if="userStore.hasPerm('user:reset-password')" link type="warning" size="small"
              @click="openResetPwd(row)">重置密码</el-button>
            <el-popconfirm v-if="userStore.hasPerm('user:delete')"
              title="删除后该用户的评论、点赞与角色关联将一并移除，确认？" width="280" @confirm="remove(row.id)">
              <template #reference>
                <el-button link type="danger" size="small">删除</el-button>
              </template>
            </el-popconfirm>
          </template>
          <span v-else class="muted">系统账号，禁止删除</span>
        </template>
      </el-table-column>
    </el-table>

    <el-pagination class="pager" background layout="prev, pager, next, total" :total="total"
      :page-size="query.pageSize" :current-page="query.page"
      @current-change="(p: number) => { query.page = p; load() }" />

    <!-- 新增 / 编辑用户 -->
    <el-dialog v-model="editDialogVisible" :title="editingId ? '编辑用户' : '新增用户'" width="440px">
      <el-form ref="editFormRef" :model="editForm" :rules="editRules" label-width="80px">
        <el-form-item label="用户名" prop="userName">
          <el-input v-model="editForm.userName" :disabled="!!editingId" maxlength="50" />
        </el-form-item>
        <el-form-item v-if="!editingId" label="初始密码" prop="password">
          <el-input v-model="editForm.password" type="password" show-password maxlength="100" />
        </el-form-item>
        <el-form-item label="昵称" prop="nickName">
          <el-input v-model="editForm.nickName" maxlength="50" />
        </el-form-item>
        <el-form-item label="邮箱" prop="email">
          <el-input v-model="editForm.email" maxlength="100" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="editDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="saveUser">保存</el-button>
      </template>
    </el-dialog>

    <!-- 重置密码 -->
    <el-dialog v-model="pwdDialogVisible" :title="`重置「${currentUser?.nickName}」的密码`" width="420px">
      <el-form ref="pwdFormRef" :model="pwdForm" :rules="pwdRules" label-width="80px">
        <el-form-item label="新密码" prop="newPassword">
          <el-input v-model="pwdForm.newPassword" type="password" show-password maxlength="100" />
        </el-form-item>
        <el-form-item label="确认密码" prop="confirm">
          <el-input v-model="pwdForm.confirm" type="password" show-password maxlength="100" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="pwdDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="resetting" @click="saveResetPwd">确认重置</el-button>
      </template>
    </el-dialog>

    <!-- 分配角色 -->
    <el-dialog v-model="roleDialogVisible" :title="`为「${currentUser?.nickName}」分配角色`" width="440px">
      <el-checkbox-group v-model="checkedRoleIds">
        <div v-for="r in roles" :key="r.id" class="role-option">
          <el-checkbox :value="r.id">
            {{ r.name }}
            <span class="muted">（{{ r.code }}）</span>
          </el-checkbox>
        </div>
      </el-checkbox-group>
      <el-empty v-if="roles.length === 0" description="暂无角色，请先到角色管理创建" :image-size="60" />
      <template #footer>
        <el-button @click="roleDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="assigning" @click="saveAssign">保存</el-button>
      </template>
    </el-dialog>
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
.role-tag {
  margin-right: 6px;
}
.role-option {
  padding: 6px 0;
}
.muted {
  color: #909399;
  font-size: 12px;
}
</style>
