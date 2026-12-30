<!-- 2026-12-21 10:45 added: 簽核設定 (BSSP001) - same layout as ZSYSRoleGroup/List.vue -->
<!-- Left : _P_FLOW_DOC (programs that need flow), Right : _P_FLOW_STAFF (levels of the selected program) -->
<!-- Data from BSSFlowSettingController.List: docList, selectedIdent, staffList, programOptions, roleOptions, -->
<!--   docLabels / staffLabels = MS_Description of the columns (used as the labels) -->
<!-- Rights: $page.props.rights (新增 / 修改 / 刪除 buttons are gray + lock when not allowed) -->
<script setup>
import { ref, computed } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';
import { confirmBox } from '../../confirm.js';

const props = defineProps({
    docList: Array,
    selectedIdent: String,     // '' = no program selected yet
    staffList: Array,          // levels of the selected program
    programOptions: Array,     // SYS_PROGRAM (menu programs) for the 類別 select
    roleOptions: Array,        // SYS_ROLES for the 角色 select
    docLabels: Array,          // [{ columnName, label }] of _P_FLOW_DOC
    staffLabels: Array         // [{ columnName, label }] of _P_FLOW_STAFF
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '簽核設定');
const rights = computed(() => page.props.rights);   // { canAdd, canEdit, canDelete ... }

const error = ref('');

// Modals and their forms
const docModal = ref(null);
const staffModal = ref(null);
const docForm = ref({});
const staffForm = ref({});
const isNew = ref(true);          // true = create, false = edit
const formError = ref('');
const busy = ref(false);

// ---------- labels from MS_Description ----------

// e.g. docLabel('IS_STOP') -> 停用 (the column name when there is no description)
function findLabel(list, columnName) {
    for (const item of list) {
        if (item.columnName === columnName && item.label) {
            return item.label;
        }
    }
    return columnName;
}

function docLabel(columnName) {
    return findLabel(props.docLabels, columnName);
}

function staffLabel(columnName) {
    return findLabel(props.staffLabels, columnName);
}

// ---------- Helper ----------

// POST to the server. The server goes back to this page (same ident) with new data.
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

// ==================== Left: _P_FLOW_DOC ====================

// Click a row -> show its levels on the right (/BSSFlowSetting/List?ident=MASP001)
function selectDoc(item) {
    error.value = '';
    router.get('/BSSFlowSetting/List', { ident: item.ident }, {
        preserveState: true,
        preserveScroll: true
    });
}

// Programs not set yet (for the 類別 select when adding)
const freeProgramOptions = computed(function () {
    return props.programOptions.filter(function (p) {
        return !props.docList.some(d => d.ident === p.formId);
    });
});

function openDocCreate() {
    if (!rights.value.canAdd) {
        return;
    }
    isNew.value = true;
    formError.value = '';
    docForm.value = { ident: '', formCaption: '', isStop: false, remark: '' };
    showModal(docModal.value);
}

function openDocEdit(item) {
    if (!rights.value.canEdit) {
        return;
    }
    isNew.value = false;
    formError.value = '';
    docForm.value = Object.assign({}, item);
    showModal(docModal.value);
}

// the program name of the chosen 類別
function programCaption(formId) {
    const found = props.programOptions.find(p => p.formId === formId);
    if (found) {
        return found.formCaption;
    }
    return '';
}

function saveDoc() {
    formError.value = '';
    let url = '/BSSFlowSetting/DocUpdate';
    if (isNew.value) {
        url = '/BSSFlowSetting/DocCreate';
    }
    postForm(url, docForm.value,
        function () { hideModal(docModal.value); },
        function (message) { formError.value = message; });
}

async function deleteDoc(item) {
    if (!rights.value.canDelete) {
        return;
    }
    const ok = await confirmBox('確定要刪除 ' + item.ident + ' ' + (item.formCaption || '') + ' 的簽核設定？\n'
        + '所有簽核層級也會一起刪除。\n(已送簽的單據不受影響)');
    if (!ok) {
        return;
    }
    error.value = '';
    postForm('/BSSFlowSetting/DocDelete?ident=' + encodeURIComponent(item.ident), {},
        function () { },
        function (message) { error.value = message; });
}

// ==================== Right: _P_FLOW_STAFF ====================

// the role chosen in the select -> show its description / user
function selectedRole() {
    const found = props.roleOptions.find(r => r.roleId === staffForm.value.roleId);
    if (found) {
        return found;
    }
    return { roleDesc: '', userName: '' };
}

function openStaffCreate() {
    if (!rights.value.canAdd) {
        return;
    }
    isNew.value = true;
    formError.value = '';

    // next 順序 = biggest + 1
    let nextItem = 1;
    for (const s of props.staffList) {
        if (s.item >= nextItem) {
            nextItem = s.item + 1;
        }
    }

    staffForm.value = {
        ident: props.selectedIdent, oldItem: 0, item: nextItem,
        roleId: '', conditionOverAmount: 0, isStop: false
    };
    showModal(staffModal.value);
}

function openStaffEdit(item) {
    if (!rights.value.canEdit) {
        return;
    }
    isNew.value = false;
    formError.value = '';
    staffForm.value = {
        ident: props.selectedIdent, oldItem: item.item, item: item.item,
        roleId: item.roleId, conditionOverAmount: item.conditionOverAmount, isStop: item.isStop
    };
    showModal(staffModal.value);
}

function saveStaff() {
    formError.value = '';
    let url = '/BSSFlowSetting/StaffUpdate';
    if (isNew.value) {
        url = '/BSSFlowSetting/StaffCreate';
    }
    postForm(url, staffForm.value,
        function () { hideModal(staffModal.value); },
        function (message) { formError.value = message; });
}

async function deleteStaff(item) {
    if (!rights.value.canDelete) {
        return;
    }
    const ok = await confirmBox('確定要刪除 ' + props.selectedIdent + ' 的' + staffLabel('ITEM') + ' ' + item.item + '？');
    if (!ok) {
        return;
    }
    error.value = '';
    postForm('/BSSFlowSetting/StaffDelete'
        + '?ident=' + encodeURIComponent(props.selectedIdent)
        + '&item=' + item.item, {},
        function () { },
        function (message) { error.value = message; });
}

// caption of the selected program (right panel title)
const selectedCaption = computed(() => programCaption(props.selectedIdent));
</script>

<template>
    <Head v-bind:title="title" />

    <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

    <!-- big screen: left / right, small screen: top / bottom -->
    <div class="row g-3">

        <!-- ==================== Left: _P_FLOW_DOC ==================== -->
        <div class="col-12 col-lg-5">
            <div class="card data-panel h-100">
                <div class="card-header data-panel-header">{{ title }}</div>
                <div class="card-body p-2">
                    <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                        <button type="button" class="btn btn-sm" v-on:click="openDocCreate"
                            v-bind:class="rights.canAdd ? 'btn-primary' : 'btn-noright'" v-bind:disabled="!rights.canAdd"
                            v-bind:title="rights.canAdd ? '' : '無新增權限'">
                            <i class="bi" v-bind:class="rights.canAdd ? 'bi-plus-lg' : 'bi-lock-fill'"></i> 新增
                        </button>
                    </div>

                    <div class="table-responsive">
                        <table class="table table-sm table-bordered table-hover align-middle mb-0 data-table">
                            <thead class="table-light">
                                <tr>
                                    <th class="col-actions"></th>
                                    <th class="text-nowrap">{{ docLabel('IDENT') }}</th>
                                    <th class="text-nowrap">程式名稱</th>
                                    <th class="text-nowrap text-center">層數</th>
                                    <th class="text-nowrap text-center">{{ docLabel('IS_STOP') }}</th>
                                    <th class="d-none d-xl-table-cell">{{ docLabel('REMARK') }}</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr v-if="props.docList.length === 0">
                                    <td colspan="6" class="text-muted">沒有資料。</td>
                                </tr>
                                <!-- click a row -> show its levels on the right; the selected row is blue -->
                                <tr v-for="item in props.docList" v-bind:key="item.ident"
                                    v-bind:class="{ 'table-info': item.ident === props.selectedIdent }"
                                    style="cursor: pointer;" v-on:click="selectDoc(item)">
                                    <!-- .stop: clicking the icon does not select the row -->
                                    <td class="col-actions">
                                        <button type="button" class="btn-icon"
                                            v-bind:class="rights.canEdit ? 'text-primary' : 'icon-noright'"
                                            v-bind:disabled="!rights.canEdit" v-bind:title="rights.canEdit ? '修改' : '無修改權限'"
                                            v-on:click.stop="openDocEdit(item)">
                                            <i class="bi" v-bind:class="rights.canEdit ? 'bi-pencil-fill' : 'bi-lock-fill'"></i>
                                        </button>
                                        <button type="button" class="btn-icon"
                                            v-bind:class="rights.canDelete ? 'text-primary' : 'icon-noright'"
                                            v-bind:disabled="!rights.canDelete"
                                            v-bind:title="rights.canDelete ? '刪除' : '無刪除權限'"
                                            v-on:click.stop="deleteDoc(item)">
                                            <i class="bi" v-bind:class="rights.canDelete ? 'bi-x-lg' : 'bi-lock-fill'"></i>
                                        </button>
                                    </td>
                                    <td>{{ item.ident }}</td>
                                    <td class="text-nowrap">{{ item.formCaption }}</td>
                                    <td class="text-center">{{ item.levelCount }}</td>
                                    <td class="text-center">
                                        <i v-if="item.isStop" class="bi bi-check-lg text-danger"></i>
                                    </td>
                                    <td class="d-none d-xl-table-cell">{{ item.remark }}</td>
                                </tr>
                            </tbody>
                        </table>
                    </div>
                </div>
            </div>
        </div>

        <!-- ==================== Right: _P_FLOW_STAFF ==================== -->
        <div class="col-12 col-lg-7">
            <div class="card data-panel h-100">
                <div class="card-header data-panel-header">
                    簽核層級<span v-if="props.selectedIdent !== ''">：{{ props.selectedIdent }} {{ selectedCaption }}</span>
                </div>
                <div class="card-body p-2">
                    <div v-if="props.selectedIdent === ''" class="alert alert-secondary mb-0">
                        請點選左邊的{{ docLabel('IDENT') }}。
                    </div>

                    <div v-else>
                        <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                            <button type="button" class="btn btn-sm" v-on:click="openStaffCreate"
                                v-bind:class="rights.canAdd ? 'btn-primary' : 'btn-noright'" v-bind:disabled="!rights.canAdd"
                                v-bind:title="rights.canAdd ? '' : '無新增權限'">
                                <i class="bi" v-bind:class="rights.canAdd ? 'bi-plus-lg' : 'bi-lock-fill'"></i> 新增層級
                            </button>
                            <span class="small text-muted ms-2">
                                總計 ≤ 第 1 層{{ staffLabel('CONDITION_OVER_AMOUNT') }}：只簽第 1 層；超過就再往下一層簽。
                            </span>
                        </div>

                        <div class="table-responsive">
                            <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                                <thead class="table-light">
                                    <tr>
                                        <th class="col-actions"></th>
                                        <th class="text-nowrap text-center">{{ staffLabel('ITEM') }}</th>
                                        <th class="text-nowrap">{{ staffLabel('ROLE_ID') }}</th>
                                        <th class="text-nowrap d-none d-md-table-cell">角色說明</th>
                                        <th class="text-nowrap d-none d-md-table-cell">使用者</th>
                                        <th class="text-nowrap text-end">{{ staffLabel('CONDITION_OVER_AMOUNT') }}</th>
                                        <th class="text-nowrap text-center">{{ staffLabel('IS_STOP') }}</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr v-if="props.staffList.length === 0">
                                        <td colspan="7" class="text-muted">尚未設定簽核層級。</td>
                                    </tr>
                                    <tr v-for="item in props.staffList" v-bind:key="item.item">
                                        <td class="col-actions">
                                            <button type="button" class="btn-icon"
                                                v-bind:class="rights.canEdit ? 'text-primary' : 'icon-noright'"
                                                v-bind:disabled="!rights.canEdit"
                                                v-bind:title="rights.canEdit ? '修改' : '無修改權限'"
                                                v-on:click="openStaffEdit(item)">
                                                <i class="bi" v-bind:class="rights.canEdit ? 'bi-pencil-fill' : 'bi-lock-fill'"></i>
                                            </button>
                                            <button type="button" class="btn-icon"
                                                v-bind:class="rights.canDelete ? 'text-primary' : 'icon-noright'"
                                                v-bind:disabled="!rights.canDelete"
                                                v-bind:title="rights.canDelete ? '刪除' : '無刪除權限'"
                                                v-on:click="deleteStaff(item)">
                                                <i class="bi" v-bind:class="rights.canDelete ? 'bi-x-lg' : 'bi-lock-fill'"></i>
                                            </button>
                                        </td>
                                        <td class="text-center">{{ item.item }}</td>
                                        <td>{{ item.roleId }}</td>
                                        <td class="d-none d-md-table-cell">{{ item.roleDesc }}</td>
                                        <td class="d-none d-md-table-cell">{{ item.userName }}</td>
                                        <td class="text-end">{{ item.conditionOverAmount.toLocaleString() }}</td>
                                        <td class="text-center">
                                            <i v-if="item.isStop" class="bi bi-check-lg text-danger"></i>
                                        </td>
                                    </tr>
                                </tbody>
                            </table>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <!-- ==================== Modal: _P_FLOW_DOC form ==================== -->
    <div class="modal fade" ref="docModal" tabindex="-1">
        <div class="modal-dialog modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveDoc" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">{{ isNew ? '簽核設定 - 新增' : '簽核設定 - 修改' }}</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <!-- 類別: select when adding (programs not set yet), read only when editing -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*{{ docLabel('IDENT') }}</label>
                                <div class="col-12 col-sm-8">
                                    <select v-if="isNew" class="form-select form-select-sm" v-model="docForm.ident" required>
                                        <option value="">（請選擇）</option>
                                        <option v-for="p in freeProgramOptions" v-bind:key="p.formId" v-bind:value="p.formId">
                                            {{ p.formId }} {{ p.formCaption }}
                                        </option>
                                    </select>
                                    <input v-else type="text" class="form-control form-control-sm"
                                        v-bind:value="docForm.ident" readonly />
                                </div>
                            </div>
                            <!-- 程式名稱 (from SYS_PROGRAM, can not be changed) -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">程式名稱</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm"
                                        v-bind:value="programCaption(docForm.ident)" readonly />
                                </div>
                            </div>
                            <!-- 停用 -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">{{ docLabel('IS_STOP') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="checkbox" class="form-check-input" v-model="docForm.isStop" />
                                </div>
                            </div>
                            <!-- 備註 -->
                            <div class="col-12 d-flex flex-wrap">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">{{ docLabel('REMARK') }}</label>
                                <div class="col-12 col-sm-8">
                                    <textarea class="form-control form-control-sm" rows="2" maxlength="500"
                                        v-model="docForm.remark"></textarea>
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

    <!-- ==================== Modal: _P_FLOW_STAFF form ==================== -->
    <div class="modal fade" ref="staffModal" tabindex="-1">
        <div class="modal-dialog modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveStaff" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">
                            {{ isNew ? '簽核層級 - 新增' : '簽核層級 - 修改' }}（{{ props.selectedIdent }}）
                        </h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <!-- 順序 -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*{{ staffLabel('ITEM') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="number" class="form-control form-control-sm" v-model.number="staffForm.item"
                                        min="1" required />
                                </div>
                            </div>
                            <!-- 角色 -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*{{ staffLabel('ROLE_ID') }}</label>
                                <div class="col-12 col-sm-8">
                                    <select class="form-select form-select-sm" v-model="staffForm.roleId" required>
                                        <option value="">（請選擇）</option>
                                        <option v-for="r in props.roleOptions" v-bind:key="r.roleId" v-bind:value="r.roleId">
                                            {{ r.roleId }} {{ r.roleDesc }}（{{ r.userName }}）
                                        </option>
                                    </select>
                                </div>
                            </div>
                            <!-- shown from the selected role, can not be changed -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">使用者</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm"
                                        v-bind:value="selectedRole().userName" readonly />
                                </div>
                            </div>
                            <!-- 金額級別 -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*{{ staffLabel('CONDITION_OVER_AMOUNT') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="number" class="form-control form-control-sm text-end"
                                        v-model.number="staffForm.conditionOverAmount" min="0" required />
                                </div>
                            </div>
                            <!-- 停用 -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">{{ staffLabel('IS_STOP') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="checkbox" class="form-check-input" v-model="staffForm.isStop" />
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
