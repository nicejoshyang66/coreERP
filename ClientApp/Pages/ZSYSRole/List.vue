<!-- 2026-12-04 16:45 added: 角色資料維護 - tabs Users / Roles (from jsERP ZSYSRole/List.cshtml + zsysrole.js) -->
<!-- Data: props.userList, props.roleList from ZSYSRoleController.List -->
<script setup>
import { ref, computed } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';
import { confirmBox } from '../../confirm.js';   // 2026-12-14 14:00 added: yellow confirm box

const props = defineProps({
    userList: Array,
    roleList: Array
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '角色資料維護');

const error = ref('');
const activeTab = ref('users');  // 'users' or 'roles'

// Modals (the <div class="modal">) and their forms
const userModal = ref(null);
const userForm = ref({});
const roleModal = ref(null);
const roleForm = ref({});
const isNew = ref(true);        // true = create, false = edit
const formError = ref('');
const busy = ref(false);

// change password modal
const passwordModal = ref(null);
const passwordForm = ref({});
const passwordError = ref('');

// ---------- Helper ----------

// POST to the server. The server goes back to this page with new userList / roleList.
//   onOk(): called when there is no error
//   showError(message): called with errors.message
function postForm(url, data, onOk, showError) {
    if (busy.value) {
        return;
    }
    busy.value = true;

    router.post(url, data, {
        preserveScroll: true,
        onSuccess: function () {
            onOk();
        },
        onError: function (errors) {
            showError(errors.message);
        },
        onFinish: function () {
            busy.value = false;
        }
    });
}

function changeTab(tab) {
    activeTab.value = tab;
    error.value = '';
}

// ==================== Users ====================

// new user: password = userId, isActive = 1 (server side)
function openCreate() {
    isNew.value = true;
    formError.value = '';
    userForm.value = {
        userId: '', userName: '', email: '',
        description: '', tel: '', mobile: '', isActive: 1
    };
    showModal(userModal.value);
}

function openEdit(item) {
    isNew.value = false;
    formError.value = '';
    // Copy the row, so the table does not change before saving
    userForm.value = {
        userId: item.userId,
        userName: item.userName,
        email: item.email,
        description: item.description,
        tel: item.tel,
        mobile: item.mobile,
        isActive: item.isActive === 1 ? 1 : 0
    };
    showModal(userModal.value);
}

function saveUser() {
    formError.value = '';
    let url = '/ZSYSRole/UserUpdate';
    if (isNew.value) {
        url = '/ZSYSRole/UserCreate';
    }
    postForm(url, userForm.value,
        function () { hideModal(userModal.value); },
        function (message) { formError.value = message; });
}

// 2026-12-14 14:00 modified: async + confirmBox (yellow box) instead of confirm()
async function deleteUser(item) {
    const ok = await confirmBox('確定要刪除使用者 ' + item.userId + ' ' + (item.userName || '') + ' ？');
    if (!ok) {
        return;
    }
    error.value = '';
    postForm('/ZSYSRole/UserDelete?userId=' + encodeURIComponent(item.userId), {},
        function () { },
        function (message) { error.value = message; });
}

// lock button -> change password modal
function openPassword(item) {
    passwordError.value = '';
    passwordForm.value = {
        userId: item.userId,
        userName: item.userName,
        newPassword: '',
        confirmPassword: ''
    };
    showModal(passwordModal.value);
}

// save the new password (the server shows "密碼已變更。" with successMessage)
function savePassword() {
    if (passwordForm.value.newPassword !== passwordForm.value.confirmPassword) {
        passwordError.value = '兩次輸入的密碼不一樣。';
        return;
    }
    passwordError.value = '';
    postForm('/ZSYSRole/UserPassword', passwordForm.value,
        function () { hideModal(passwordModal.value); },
        function (message) { passwordError.value = message; });
}

// ==================== Roles ====================

function openRoleCreate() {
    isNew.value = true;
    formError.value = '';
    roleForm.value = { roleId: '', roleDesc: '', userId: '' };
    showModal(roleModal.value);
}

function openRoleEdit(item) {
    isNew.value = false;
    formError.value = '';
    // Copy the row, so the table does not change before saving
    roleForm.value = {
        roleId: item.roleId,
        roleDesc: item.roleDesc,
        userId: item.userId || ''
    };
    showModal(roleModal.value);
}

function saveRole() {
    formError.value = '';
    let url = '/ZSYSRole/RoleUpdate';
    if (isNew.value) {
        url = '/ZSYSRole/RoleCreate';
    }
    postForm(url, roleForm.value,
        function () { hideModal(roleModal.value); },
        function (message) { formError.value = message; });
}

// 2026-12-14 14:00 modified: async + confirmBox (yellow box) instead of confirm()
async function deleteRole(item) {
    const ok = await confirmBox('確定要刪除角色 ' + item.roleId + ' ？\n它也會從所屬群組中移除！');
    if (!ok) {
        return;
    }
    error.value = '';
    postForm('/ZSYSRole/RoleDelete?roleId=' + encodeURIComponent(item.roleId), {},
        function () { },
        function (message) { error.value = message; });
}
</script>

<template>
    <Head v-bind:title="title" />

    <!-- 2026-12-14 11:30 modified: new layout, same as BASComPay -->
    <!--   blue panel + small buttons + icon buttons in the first column + modal form with labels on the left -->
    <div class="card data-panel">
        <div class="card-header data-panel-header">{{ title }}</div>

        <div class="card-body p-2">
            <!-- tabs Users / Roles -->
            <ul class="nav nav-tabs mb-2">
                <li class="nav-item">
                    <a href="#" class="nav-link" v-bind:class="{ active: activeTab === 'users' }"
                        v-on:click.prevent="changeTab('users')">使用者</a>
                </li>
                <li class="nav-item">
                    <a href="#" class="nav-link" v-bind:class="{ active: activeTab === 'roles' }"
                        v-on:click.prevent="changeTab('roles')">角色</a>
                </li>
            </ul>

            <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

            <!-- ---------- Tab 1: Users ---------- -->
            <div v-if="activeTab === 'users'">
                <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                    <button type="button" class="btn btn-primary btn-sm" v-on:click="openCreate">
                        <i class="bi bi-plus-lg"></i> 新增
                    </button>
                </div>

                <div class="table-responsive">
                    <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                        <thead class="table-light">
                            <tr>
                                <!-- pencil = 修改, x = 刪除, key = 密碼變更 -->
                                <th class="col-actions"></th>
                                <th class="text-nowrap text-center">啟用</th>
                                <th>代號</th>
                                <!-- hide 名稱 / 電話 / 電子郵件 / 備註 when screen < 1400px -->
                                <th class="d-none d-xxl-table-cell">名稱</th>
                                <th class="d-none d-xxl-table-cell">電話</th>
                                <th>群組</th>
                                <th>手機</th>
                                <th class="d-none d-xxl-table-cell">電子郵件</th>
                                <th class="d-none d-xxl-table-cell">備註</th>
                            </tr>
                        </thead>
                        <tbody>
                            <tr v-if="props.userList.length === 0">
                                <td colspan="9" class="text-muted">沒有資料。</td>
                            </tr>
                            <tr v-for="item in props.userList" v-bind:key="item.userId">
                                <td class="col-actions">
                                    <button type="button" class="btn-icon text-primary" title="修改"
                                        v-on:click="openEdit(item)">
                                        <i class="bi bi-pencil-fill"></i>
                                    </button>
                                    <button type="button" class="btn-icon text-primary" title="刪除"
                                        v-on:click="deleteUser(item)">
                                        <i class="bi bi-x-lg"></i>
                                    </button>
                                    <!-- key opens the change password modal -->
                                    <button type="button" class="btn-icon text-warning" title="密碼變更"
                                        v-on:click="openPassword(item)">
                                        <i class="bi bi-key-fill"></i>
                                    </button>
                                </td>
                                <!-- IS_ACTIVE, only for showing (change it in 修改) -->
                                <td class="text-center">
                                    <input type="checkbox" class="form-check-input" v-bind:checked="item.isActive === 1"
                                        disabled />
                                </td>
                                <td>{{ item.userId }}</td>
                                <td class="d-none d-xxl-table-cell">{{ item.userName }}</td>
                                <td class="d-none d-xxl-table-cell text-nowrap">{{ item.tel }}</td>
                                <td>{{ item.groups }}</td>
                                <td class="text-nowrap">{{ item.mobile }}</td>
                                <td class="d-none d-xxl-table-cell">{{ item.email }}</td>
                                <td class="d-none d-xxl-table-cell">{{ item.description }}</td>
                            </tr>
                        </tbody>
                    </table>
                </div>
            </div>

            <!-- ---------- Tab 2: Roles ---------- -->
            <div v-if="activeTab === 'roles'">
                <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                    <button type="button" class="btn btn-primary btn-sm" v-on:click="openRoleCreate">
                        <i class="bi bi-plus-lg"></i> 新增
                    </button>
                </div>

                <div class="table-responsive">
                    <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                        <thead class="table-light">
                            <tr>
                                <th class="col-actions"></th>
                                <th>角色代號</th>
                                <th>角色說明</th>
                                <th>使用者代號</th>
                                <th>使用者名稱</th>
                            </tr>
                        </thead>
                        <tbody>
                            <tr v-if="props.roleList.length === 0">
                                <td colspan="5" class="text-muted">沒有資料。</td>
                            </tr>
                            <tr v-for="item in props.roleList" v-bind:key="item.roleId">
                                <td class="col-actions">
                                    <button type="button" class="btn-icon text-primary" title="修改"
                                        v-on:click="openRoleEdit(item)">
                                        <i class="bi bi-pencil-fill"></i>
                                    </button>
                                    <button type="button" class="btn-icon text-primary" title="刪除"
                                        v-on:click="deleteRole(item)">
                                        <i class="bi bi-x-lg"></i>
                                    </button>
                                </td>
                                <td>{{ item.roleId }}</td>
                                <td>{{ item.roleDesc }}</td>
                                <td>{{ item.userId }}</td>
                                <td>{{ item.userName }}</td>
                            </tr>
                        </tbody>
                    </table>
                </div>
            </div>
        </div>
    </div>

    <!-- ==================== Modal: user form ==================== -->
    <!-- 2026-12-14 11:30 modified: blue title, labels on the left, 確定 / 取消 -->
    <div class="modal fade" ref="userModal" tabindex="-1">
        <div class="modal-dialog modal-lg modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveUser" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">{{ isNew ? '使用者 - 新增' : '使用者 - 修改' }}</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <!-- 帳號 -->
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*帳號</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="userForm.userId"
                                        maxlength="20" v-bind:readonly="!isNew" required />
                                </div>
                                <div v-if="isNew" class="col-12 offset-sm-4 col-sm-8 form-text mt-0">預設密碼與帳號相同。</div>
                            </div>
                            <!-- 姓名 -->
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*姓名</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="userForm.userName"
                                        maxlength="30" required />
                                </div>
                            </div>
                            <!-- 電話 -->
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">電話</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="userForm.tel"
                                        maxlength="12" />
                                </div>
                            </div>
                            <!-- 手機 -->
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">手機</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="userForm.mobile"
                                        maxlength="12" />
                                </div>
                            </div>
                            <!-- Email -->
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">Email</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="userForm.email"
                                        maxlength="40" />
                                </div>
                            </div>
                            <!-- IS_ACTIVE (only when editing; a new user is always 1) -->
                            <div v-if="!isNew" class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">啟用</label>
                                <div class="col-12 col-sm-8">
                                    <input type="checkbox" class="form-check-input" v-model="userForm.isActive"
                                        v-bind:true-value="1" v-bind:false-value="0" />
                                </div>
                            </div>
                            <!-- 備註 (one full row) -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-md-2 col-form-label text-sm-end pe-sm-3">備註</label>
                                <div class="col-12 col-sm-8 col-md-10">
                                    <input type="text" class="form-control form-control-sm"
                                        v-model="userForm.description" maxlength="100" />
                                </div>
                            </div>
                        </div>
                        <div v-if="formError" class="alert alert-danger mt-3 mb-0 py-2">{{ formError }}</div>
                    </div>
                    <div class="modal-footer py-2">
                        <button type="submit" class="btn btn-primary btn-sm" v-bind:disabled="busy">確定</button>
                        <button type="button" class="btn btn-light border btn-sm" data-bs-dismiss="modal">取消</button>
                    </div>
                </form>
            </div>
        </div>
    </div>

    <!-- ==================== Modal: role form ==================== -->
    <!-- 2026-12-14 11:30 modified: blue title, labels on the left, 確定 / 取消 -->
    <div class="modal fade" ref="roleModal" tabindex="-1">
        <div class="modal-dialog modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveRole" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">{{ isNew ? '角色 - 新增' : '角色 - 修改' }}</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*角色代號</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="roleForm.roleId"
                                        maxlength="12" v-bind:readonly="!isNew" required />
                                </div>
                            </div>
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">角色說明</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="roleForm.roleDesc"
                                        maxlength="40" />
                                </div>
                            </div>
                            <!-- shows USERID + USERNAME, saves USERID -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*使用者</label>
                                <div class="col-12 col-sm-8">
                                    <select class="form-select form-select-sm" v-model="roleForm.userId" required>
                                        <option value="">（請選擇）</option>
                                        <option v-for="u in props.userList" v-bind:key="u.userId"
                                            v-bind:value="u.userId">
                                            {{ u.userId }} - {{ u.userName }}
                                        </option>
                                    </select>
                                </div>
                            </div>
                        </div>
                        <div v-if="formError" class="alert alert-danger mt-3 mb-0 py-2">{{ formError }}</div>
                    </div>
                    <div class="modal-footer py-2">
                        <button type="submit" class="btn btn-primary btn-sm" v-bind:disabled="busy">確定</button>
                        <button type="button" class="btn btn-light border btn-sm" data-bs-dismiss="modal">取消</button>
                    </div>
                </form>
            </div>
        </div>
    </div>

    <!-- ==================== Modal: change password ==================== -->
    <!-- 2026-12-14 11:30 modified: blue title, labels on the left, 確定 / 取消 -->
    <div class="modal fade" ref="passwordModal" tabindex="-1">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <form v-on:submit.prevent="savePassword">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title"><i class="bi bi-key-fill"></i> 密碼變更</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">帳號</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" readonly
                                        v-bind:value="passwordForm.userId + ' ' + (passwordForm.userName || '')" />
                                </div>
                            </div>
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*新的密碼</label>
                                <div class="col-12 col-sm-8">
                                    <input type="password" class="form-control form-control-sm"
                                        v-model="passwordForm.newPassword" maxlength="50" autocomplete="new-password"
                                        required />
                                </div>
                            </div>
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*確認密碼</label>
                                <div class="col-12 col-sm-8">
                                    <input type="password" class="form-control form-control-sm"
                                        v-model="passwordForm.confirmPassword" maxlength="50"
                                        autocomplete="new-password" required />
                                </div>
                            </div>
                        </div>
                        <div v-if="passwordError" class="alert alert-danger mt-3 mb-0 py-2">{{ passwordError }}</div>
                    </div>
                    <div class="modal-footer py-2">
                        <button type="submit" class="btn btn-primary btn-sm" v-bind:disabled="busy">確定</button>
                        <button type="button" class="btn btn-light border btn-sm" data-bs-dismiss="modal">取消</button>
                    </div>
                </form>
            </div>
        </div>
    </div>
</template>
