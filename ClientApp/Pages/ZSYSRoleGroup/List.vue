<!-- 2026-12-04 16:50 added: 角色群組設定 - left: role groups, right: roles in the selected group -->
<!-- (from jsERP ZSYSRoleGroup/List.cshtml + zsysrolegroup.js) -->
<!-- Data: props.groupList, selectedGroupId, roleList, allRoleList from ZSYSRoleGroupController.List -->
<script setup>
import { ref, computed } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';
import { confirmBox } from '../../confirm.js';   // 2026-12-14 14:00 added: yellow confirm box

const props = defineProps({
    groupList: Array,
    selectedGroupId: String,   // '' = no group selected yet
    roleList: Array,           // roles in the selected group
    allRoleList: Array         // all roles + their groupId (for the ROLE_ID select)
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '角色群組設定');

const error = ref('');

// Modals (the <div class="modal">) and their forms
const groupModal = ref(null);
const roleModal = ref(null);
const groupForm = ref({});
const roleForm = ref({});
const isNew = ref(true);          // true = create, false = edit
const formError = ref('');
const busy = ref(false);

// ---------- Helper ----------

// POST to the server. The server goes back to this page (same groupId) with new data.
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

// ==================== Left: role groups ====================

// Click a row -> show its roles on the right (/ZSYSRoleGroup/List?groupId=ACC)
function selectGroup(item) {
    error.value = '';
    router.get('/ZSYSRoleGroup/List', { groupId: item.groupId }, {
        preserveState: true,
        preserveScroll: true
    });
}

function openGroupCreate() {
    isNew.value = true;
    formError.value = '';
    groupForm.value = { groupId: '', groupDesc: '' };
    showModal(groupModal.value);
}

function openGroupEdit(item) {
    isNew.value = false;
    formError.value = '';
    groupForm.value = { groupId: item.groupId, groupDesc: item.groupDesc };
    showModal(groupModal.value);
}

function saveGroup() {
    formError.value = '';
    let url = '/ZSYSRoleGroup/GroupUpdate';
    if (isNew.value) {
        url = '/ZSYSRoleGroup/GroupCreate';
    }
    postForm(url, groupForm.value,
        function () { hideModal(groupModal.value); },
        function (message) { formError.value = message; });
}

// (the deleted group was selected -> the server clears the right side)
// 2026-12-14 14:00 modified: async + confirmBox (yellow box) instead of confirm()
async function deleteGroup(item) {
    const ok = await confirmBox('確定要刪除群組 ' + item.groupId + ' ？\n群組內的角色設定和程式權限也會一起刪除！');
    if (!ok) {
        return;
    }
    error.value = '';
    postForm('/ZSYSRoleGroup/GroupDelete?groupId=' + encodeURIComponent(item.groupId), {},
        function () { },
        function (message) { error.value = message; });
}

// ==================== Right: roles in the selected group ====================

// Options of the ROLE_ID select: roles without a group, plus the role being edited
const freeRoleList = computed(function () {
    return props.allRoleList.filter(function (r) {
        return r.groupId === '' || r.roleId === roleForm.value.oldRoleId;
    });
});

// The role chosen in the select -> show its ROLE_DESC / USER_NAME
function selectedRole() {
    for (const r of props.allRoleList) {
        if (r.roleId === roleForm.value.roleId) {
            return r;
        }
    }
    return { roleDesc: '', userName: '' };
}

function openRoleCreate() {
    isNew.value = true;
    formError.value = '';
    roleForm.value = { groupId: props.selectedGroupId, oldRoleId: '', roleId: '' };
    showModal(roleModal.value);
}

function openRoleEdit(item) {
    isNew.value = false;
    formError.value = '';
    roleForm.value = { groupId: props.selectedGroupId, oldRoleId: item.roleId, roleId: item.roleId };
    showModal(roleModal.value);
}

function saveRole() {
    formError.value = '';
    let url = '/ZSYSRoleGroup/GroupRoleUpdate';
    if (isNew.value) {
        url = '/ZSYSRoleGroup/GroupRoleCreate';
    }
    postForm(url, roleForm.value,
        function () { hideModal(roleModal.value); },
        function (message) { formError.value = message; });
}

// Only removes the role from this group, the role itself is kept
// 2026-12-14 14:00 modified: async + confirmBox (yellow box) instead of confirm()
async function deleteRole(item) {
    const ok = await confirmBox('確定要把角色 ' + item.roleId + ' 從群組 ' + props.selectedGroupId + ' 移除？',
        '確認移除');
    if (!ok) {
        return;
    }
    error.value = '';
    postForm('/ZSYSRoleGroup/GroupRoleDelete'
        + '?groupId=' + encodeURIComponent(props.selectedGroupId)
        + '&roleId=' + encodeURIComponent(item.roleId), {},
        function () { },
        function (message) { error.value = message; });
}
</script>

<template>
    <Head v-bind:title="title" />

    <!-- 2026-12-14 11:30 modified: new layout, same as BASComPay (two blue panels: left groups, right roles) -->
    <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

    <!-- big screen: left / right, small screen: top / bottom -->
    <div class="row g-3">

        <!-- ==================== Left: role groups ==================== -->
        <div class="col-12 col-lg-5">
            <div class="card data-panel h-100">
                <div class="card-header data-panel-header">{{ title }}</div>
                <div class="card-body p-2">
                    <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                        <button type="button" class="btn btn-primary btn-sm" v-on:click="openGroupCreate">
                            <i class="bi bi-plus-lg"></i> 新增群組
                        </button>
                    </div>

                    <div class="table-responsive">
                        <table class="table table-sm table-bordered table-hover align-middle mb-0 data-table">
                            <thead class="table-light">
                                <tr>
                                    <th class="col-actions"></th>
                                    <th>群組代號</th>
                                    <th>群組說明</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr v-if="props.groupList.length === 0">
                                    <td colspan="3" class="text-muted">沒有資料。</td>
                                </tr>
                                <!-- click a row -> show its roles on the right; the selected row is blue -->
                                <tr v-for="item in props.groupList" v-bind:key="item.groupId"
                                    v-bind:class="{ 'table-info': item.groupId === props.selectedGroupId }"
                                    style="cursor: pointer;" v-on:click="selectGroup(item)">
                                    <!-- .stop: clicking the icon does not select the row -->
                                    <td class="col-actions">
                                        <button type="button" class="btn-icon text-primary" title="修改"
                                            v-on:click.stop="openGroupEdit(item)">
                                            <i class="bi bi-pencil-fill"></i>
                                        </button>
                                        <button type="button" class="btn-icon text-primary" title="刪除"
                                            v-on:click.stop="deleteGroup(item)">
                                            <i class="bi bi-x-lg"></i>
                                        </button>
                                    </td>
                                    <td>{{ item.groupId }}</td>
                                    <td>{{ item.groupDesc }}</td>
                                </tr>
                            </tbody>
                        </table>
                    </div>
                </div>
            </div>
        </div>

        <!-- ==================== Right: roles in the selected group ==================== -->
        <div class="col-12 col-lg-7">
            <div class="card data-panel h-100">
                <div class="card-header data-panel-header">
                    群組角色<span v-if="props.selectedGroupId !== ''">：{{ props.selectedGroupId }}</span>
                </div>
                <div class="card-body p-2">
                    <div v-if="props.selectedGroupId === ''" class="alert alert-secondary mb-0">
                        請點選左邊的群組。
                    </div>

                    <div v-else>
                        <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                            <button type="button" class="btn btn-primary btn-sm" v-on:click="openRoleCreate">
                                <i class="bi bi-plus-lg"></i> 新增角色
                            </button>
                        </div>

                        <div class="table-responsive">
                            <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                                <thead class="table-light">
                                    <tr>
                                        <th class="col-actions"></th>
                                        <th>角色代號</th>
                                        <th>角色說明</th>
                                        <th>使用者名稱</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr v-if="props.roleList.length === 0">
                                        <td colspan="4" class="text-muted">此群組沒有角色。</td>
                                    </tr>
                                    <tr v-for="item in props.roleList" v-bind:key="item.roleId">
                                        <td class="col-actions">
                                            <button type="button" class="btn-icon text-primary" title="修改"
                                                v-on:click="openRoleEdit(item)">
                                                <i class="bi bi-pencil-fill"></i>
                                            </button>
                                            <button type="button" class="btn-icon text-primary" title="從群組移除"
                                                v-on:click="deleteRole(item)">
                                                <i class="bi bi-x-lg"></i>
                                            </button>
                                        </td>
                                        <td>{{ item.roleId }}</td>
                                        <td>{{ item.roleDesc }}</td>
                                        <td>{{ item.userName }}</td>
                                    </tr>
                                </tbody>
                            </table>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <!-- ==================== Modal: role group form (2 fields) ==================== -->
    <!-- 2026-12-14 11:30 modified: blue title, labels on the left, 確定 / 取消 -->
    <div class="modal fade" ref="groupModal" tabindex="-1">
        <div class="modal-dialog modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveGroup" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">{{ isNew ? '群組 - 新增' : '群組 - 修改' }}</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*群組代號</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="groupForm.groupId"
                                        maxlength="12" v-bind:readonly="!isNew" required />
                                </div>
                            </div>
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">群組說明</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm"
                                        v-model="groupForm.groupDesc" maxlength="40" />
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

    <!-- ==================== Modal: role in group form ==================== -->
    <!-- 2026-12-14 11:30 modified: blue title, labels on the left, 確定 / 取消 -->
    <div class="modal fade" ref="roleModal" tabindex="-1">
        <div class="modal-dialog modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveRole" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">
                            {{ isNew ? '群組角色 - 新增' : '群組角色 - 修改' }}（{{ props.selectedGroupId }}）
                        </h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <!-- only roles that have no group yet -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*角色代號</label>
                                <div class="col-12 col-sm-8">
                                    <select class="form-select form-select-sm" v-model="roleForm.roleId" required>
                                        <option value="">（請選擇）</option>
                                        <option v-for="r in freeRoleList" v-bind:key="r.roleId" v-bind:value="r.roleId">
                                            {{ r.roleId }}
                                        </option>
                                    </select>
                                </div>
                                <div v-if="freeRoleList.length === 0" class="col-12 offset-sm-4 col-sm-8 form-text mt-0">
                                    沒有未設定群組的角色。
                                </div>
                            </div>
                            <!-- shown from the selected role, can not be changed -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">角色說明</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm"
                                        v-bind:value="selectedRole().roleDesc" readonly />
                                </div>
                            </div>
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">使用者名稱</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm"
                                        v-bind:value="selectedRole().userName" readonly />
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
</template>
