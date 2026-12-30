<!-- 2026-12-22 15:00 added: 共用選單設定 (BSSP002) - same layout as BSSFlowSetting/List.vue -->
<!-- Left : _C_CODE_HEAD (code types), Right : _C_CODE_ITEM (codes of the selected type) -->
<!-- Data from BASCodeController.List: headList, selectedTypeId, itemList, -->
<!--   headLabels / itemLabels = MS_Description of the columns (used as the labels) -->
<!-- Rights: $page.props.rights (新增 / 修改 / 刪除 buttons are gray + lock when not allowed) -->
<script setup>
import { ref, computed } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';
import { confirmBox } from '../../confirm.js';

const props = defineProps({
    headList: Array,
    selectedTypeId: String,   // '' = no type selected yet
    itemList: Array,          // codes of the selected type
    headLabels: Array,        // [{ columnName, label }] of _C_CODE_HEAD
    itemLabels: Array         // [{ columnName, label }] of _C_CODE_ITEM
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '共用選單設定');
const rights = computed(() => page.props.rights);   // { canAdd, canEdit, canDelete ... }

const error = ref('');

// Modals and their forms
const headModal = ref(null);
const itemModal = ref(null);
const headForm = ref({});
const itemForm = ref({});
const isNew = ref(true);          // true = create, false = edit
const formError = ref('');
const busy = ref(false);

// ---------- labels from MS_Description ----------

// e.g. headLabel('TYPE_ID') -> 類別代號 (the column name when there is no description)
function findLabel(list, columnName) {
    for (const item of list) {
        if (item.columnName === columnName && item.label) {
            return item.label;
        }
    }
    return columnName;
}

function headLabel(columnName) {
    return findLabel(props.headLabels, columnName);
}

function itemLabel(columnName) {
    return findLabel(props.itemLabels, columnName);
}

// ---------- Helper ----------

// POST to the server. The server goes back to this page (same typeId) with new data.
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

// ==================== Left: _C_CODE_HEAD ====================

// Click a row -> show its codes on the right (/BASCode/List?typeId=UNIT)
function selectHead(item) {
    error.value = '';
    router.get('/BASCode/List', { typeId: item.typeId }, {
        preserveState: true,
        preserveScroll: true
    });
}

function openHeadCreate() {
    if (!rights.value.canAdd) {
        return;
    }
    isNew.value = true;
    formError.value = '';
    headForm.value = { typeId: '', typeName: '', remark: '' };
    showModal(headModal.value);
}

function openHeadEdit(item) {
    if (!rights.value.canEdit) {
        return;
    }
    isNew.value = false;
    formError.value = '';
    headForm.value = Object.assign({}, item);   // copy, so the table does not change before saving
    showModal(headModal.value);
}

function saveHead() {
    formError.value = '';
    let url = '/BASCode/HeadUpdate';
    if (isNew.value) {
        url = '/BASCode/HeadCreate';
    }
    postForm(url, headForm.value,
        function () { hideModal(headModal.value); },
        function (message) { formError.value = message; });
}

async function deleteHead(item) {
    if (!rights.value.canDelete) {
        return;
    }
    const ok = await confirmBox('確定要刪除 ' + item.typeId + ' ' + (item.typeName || '') + ' ？\n'
        + '它的 ' + item.itemCount + ' 筆代碼也會一起刪除。');
    if (!ok) {
        return;
    }
    error.value = '';
    postForm('/BASCode/HeadDelete?typeId=' + encodeURIComponent(item.typeId), {},
        function () { },
        function (message) { error.value = message; });
}

// name of the selected type (right panel title)
const selectedTypeName = computed(function () {
    const found = props.headList.find(h => h.typeId === props.selectedTypeId);
    if (found) {
        return found.typeName;
    }
    return '';
});

// ==================== Right: _C_CODE_ITEM ====================

function openItemCreate() {
    if (!rights.value.canAdd) {
        return;
    }
    isNew.value = true;
    formError.value = '';

    // next 排序 = biggest + 1
    let nextSort = 1;
    for (const c of props.itemList) {
        if (c.sortNo !== null && c.sortNo >= nextSort) {
            nextSort = c.sortNo + 1;
        }
    }

    itemForm.value = {
        typeId: props.selectedTypeId, codeId: '', codeName: '',
        sortNo: nextSort, numValue: null, remark: ''
    };
    showModal(itemModal.value);
}

function openItemEdit(item) {
    if (!rights.value.canEdit) {
        return;
    }
    isNew.value = false;
    formError.value = '';
    itemForm.value = Object.assign({}, item);
    showModal(itemModal.value);
}

function saveItem() {
    formError.value = '';

    // empty number box -> '' in Vue, send null instead
    if (itemForm.value.sortNo === '') {
        itemForm.value.sortNo = null;
    }
    if (itemForm.value.numValue === '') {
        itemForm.value.numValue = null;
    }

    let url = '/BASCode/ItemUpdate';
    if (isNew.value) {
        url = '/BASCode/ItemCreate';
    }
    postForm(url, itemForm.value,
        function () { hideModal(itemModal.value); },
        function (message) { formError.value = message; });
}

async function deleteItem(item) {
    if (!rights.value.canDelete) {
        return;
    }
    const ok = await confirmBox('確定要刪除 ' + props.selectedTypeId + ' 的代碼 '
        + item.codeId + ' ' + (item.codeName || '') + ' ？');
    if (!ok) {
        return;
    }
    error.value = '';
    postForm('/BASCode/ItemDelete'
        + '?typeId=' + encodeURIComponent(props.selectedTypeId)
        + '&codeId=' + encodeURIComponent(item.codeId), {},
        function () { },
        function (message) { error.value = message; });
}
</script>

<template>
    <Head v-bind:title="title" />

    <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

    <!-- big screen: left / right, small screen: top / bottom -->
    <div class="row g-3">

        <!-- ==================== Left: _C_CODE_HEAD ==================== -->
        <div class="col-12 col-lg-5">
            <div class="card data-panel h-100">
                <div class="card-header data-panel-header">{{ title }}</div>
                <div class="card-body p-2">
                    <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                        <button type="button" class="btn btn-sm" v-on:click="openHeadCreate"
                            v-bind:class="rights.canAdd ? 'btn-primary' : 'btn-noright'" v-bind:disabled="!rights.canAdd"
                            v-bind:title="rights.canAdd ? '' : '無新增權限'">
                            <i class="bi" v-bind:class="rights.canAdd ? 'bi-plus-lg' : 'bi-lock-fill'"></i> 新增類別
                        </button>
                    </div>

                    <div class="table-responsive">
                        <table class="table table-sm table-bordered table-hover align-middle mb-0 data-table">
                            <thead class="table-light">
                                <tr>
                                    <th class="col-actions"></th>
                                    <th class="text-nowrap">{{ headLabel('TYPE_ID') }}</th>
                                    <th class="text-nowrap">{{ headLabel('TYPE_NAME') }}</th>
                                    <th class="text-nowrap text-center">筆數</th>
                                    <th class="d-none d-xl-table-cell">{{ headLabel('REMARK') }}</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr v-if="props.headList.length === 0">
                                    <td colspan="5" class="text-muted">沒有資料。</td>
                                </tr>
                                <!-- click a row -> show its codes on the right; the selected row is blue -->
                                <tr v-for="item in props.headList" v-bind:key="item.typeId"
                                    v-bind:class="{ 'table-info': item.typeId === props.selectedTypeId }"
                                    style="cursor: pointer;" v-on:click="selectHead(item)">
                                    <!-- .stop: clicking the icon does not select the row -->
                                    <td class="col-actions">
                                        <button type="button" class="btn-icon"
                                            v-bind:class="rights.canEdit ? 'text-primary' : 'icon-noright'"
                                            v-bind:disabled="!rights.canEdit" v-bind:title="rights.canEdit ? '修改' : '無修改權限'"
                                            v-on:click.stop="openHeadEdit(item)">
                                            <i class="bi" v-bind:class="rights.canEdit ? 'bi-pencil-fill' : 'bi-lock-fill'"></i>
                                        </button>
                                        <button type="button" class="btn-icon"
                                            v-bind:class="rights.canDelete ? 'text-primary' : 'icon-noright'"
                                            v-bind:disabled="!rights.canDelete"
                                            v-bind:title="rights.canDelete ? '刪除' : '無刪除權限'"
                                            v-on:click.stop="deleteHead(item)">
                                            <i class="bi" v-bind:class="rights.canDelete ? 'bi-x-lg' : 'bi-lock-fill'"></i>
                                        </button>
                                    </td>
                                    <td class="text-nowrap">{{ item.typeId }}</td>
                                    <td class="text-nowrap">{{ item.typeName }}</td>
                                    <td class="text-center">{{ item.itemCount }}</td>
                                    <td class="d-none d-xl-table-cell">{{ item.remark }}</td>
                                </tr>
                            </tbody>
                        </table>
                    </div>
                </div>
            </div>
        </div>

        <!-- ==================== Right: _C_CODE_ITEM ==================== -->
        <div class="col-12 col-lg-7">
            <div class="card data-panel h-100">
                <div class="card-header data-panel-header">
                    代碼內容<span v-if="props.selectedTypeId !== ''">：{{ props.selectedTypeId }} {{ selectedTypeName }}</span>
                </div>
                <div class="card-body p-2">
                    <div v-if="props.selectedTypeId === ''" class="alert alert-secondary mb-0">
                        請點選左邊的{{ headLabel('TYPE_ID') }}。
                    </div>

                    <div v-else>
                        <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                            <button type="button" class="btn btn-sm" v-on:click="openItemCreate"
                                v-bind:class="rights.canAdd ? 'btn-primary' : 'btn-noright'" v-bind:disabled="!rights.canAdd"
                                v-bind:title="rights.canAdd ? '' : '無新增權限'">
                                <i class="bi" v-bind:class="rights.canAdd ? 'bi-plus-lg' : 'bi-lock-fill'"></i> 新增代碼
                            </button>
                        </div>

                        <div class="table-responsive">
                            <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                                <thead class="table-light">
                                    <tr>
                                        <th class="col-actions"></th>
                                        <th class="text-nowrap">{{ itemLabel('CODE_ID') }}</th>
                                        <th class="text-nowrap">{{ itemLabel('CODE_NAME') }}</th>
                                        <th class="text-nowrap text-center">{{ itemLabel('SORT_NO') }}</th>
                                        <th class="text-nowrap text-end">{{ itemLabel('NUM_VALUE') }}</th>
                                        <th class="d-none d-md-table-cell">{{ itemLabel('REMARK') }}</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <tr v-if="props.itemList.length === 0">
                                        <td colspan="6" class="text-muted">尚未設定代碼。</td>
                                    </tr>
                                    <tr v-for="item in props.itemList" v-bind:key="item.codeId">
                                        <td class="col-actions">
                                            <button type="button" class="btn-icon"
                                                v-bind:class="rights.canEdit ? 'text-primary' : 'icon-noright'"
                                                v-bind:disabled="!rights.canEdit"
                                                v-bind:title="rights.canEdit ? '修改' : '無修改權限'"
                                                v-on:click="openItemEdit(item)">
                                                <i class="bi" v-bind:class="rights.canEdit ? 'bi-pencil-fill' : 'bi-lock-fill'"></i>
                                            </button>
                                            <button type="button" class="btn-icon"
                                                v-bind:class="rights.canDelete ? 'text-primary' : 'icon-noright'"
                                                v-bind:disabled="!rights.canDelete"
                                                v-bind:title="rights.canDelete ? '刪除' : '無刪除權限'"
                                                v-on:click="deleteItem(item)">
                                                <i class="bi" v-bind:class="rights.canDelete ? 'bi-x-lg' : 'bi-lock-fill'"></i>
                                            </button>
                                        </td>
                                        <td class="text-nowrap">{{ item.codeId }}</td>
                                        <td>{{ item.codeName }}</td>
                                        <td class="text-center">{{ item.sortNo }}</td>
                                        <td class="text-end">{{ item.numValue }}</td>
                                        <td class="d-none d-md-table-cell">{{ item.remark }}</td>
                                    </tr>
                                </tbody>
                            </table>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <!-- ==================== Modal: _C_CODE_HEAD form ==================== -->
    <div class="modal fade" ref="headModal" tabindex="-1">
        <div class="modal-dialog modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveHead" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">{{ isNew ? '代碼類別 - 新增' : '代碼類別 - 修改' }}</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <!-- 類別代號 (gray, cannot change when editing) -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*{{ headLabel('TYPE_ID') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm text-uppercase"
                                        v-model="headForm.typeId" maxlength="20" v-bind:readonly="!isNew"
                                        placeholder="英文 / 數字, 例: UNIT" required />
                                </div>
                            </div>
                            <!-- 類別名稱 -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*{{ headLabel('TYPE_NAME') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="headForm.typeName"
                                        maxlength="50" required />
                                </div>
                            </div>
                            <!-- 備註 -->
                            <div class="col-12 d-flex flex-wrap">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">{{ headLabel('REMARK') }}</label>
                                <div class="col-12 col-sm-8">
                                    <textarea class="form-control form-control-sm" rows="2" maxlength="200"
                                        v-model="headForm.remark"></textarea>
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

    <!-- ==================== Modal: _C_CODE_ITEM form ==================== -->
    <div class="modal fade" ref="itemModal" tabindex="-1">
        <div class="modal-dialog modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveItem" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">
                            {{ isNew ? '代碼 - 新增' : '代碼 - 修改' }}（{{ props.selectedTypeId }} {{ selectedTypeName }}）
                        </h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <!-- 代碼 (gray, cannot change when editing) -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*{{ itemLabel('CODE_ID') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm text-uppercase"
                                        v-model="itemForm.codeId" maxlength="10" v-bind:readonly="!isNew"
                                        placeholder="英文 / 數字, 例: KG" required />
                                </div>
                            </div>
                            <!-- 代碼名稱 -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*{{ itemLabel('CODE_NAME') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="itemForm.codeName"
                                        maxlength="50" required />
                                </div>
                            </div>
                            <!-- 排序 -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">{{ itemLabel('SORT_NO') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="number" class="form-control form-control-sm" v-model.number="itemForm.sortNo"
                                        min="0" max="9999" />
                                </div>
                            </div>
                            <!-- 數值 (e.g. tax rate 0.05) -->
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">{{ itemLabel('NUM_VALUE') }}</label>
                                <div class="col-12 col-sm-8">
                                    <input type="number" class="form-control form-control-sm text-end"
                                        v-model.number="itemForm.numValue" step="any" placeholder="可空白, 例: 稅率 0.05" />
                                </div>
                            </div>
                            <!-- 備註 -->
                            <div class="col-12 d-flex flex-wrap">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">{{ itemLabel('REMARK') }}</label>
                                <div class="col-12 col-sm-8">
                                    <textarea class="form-control form-control-sm" rows="2" maxlength="200"
                                        v-model="itemForm.remark"></textarea>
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
<!-- the page styles are in css/app.css (shared by all list pages) -->
