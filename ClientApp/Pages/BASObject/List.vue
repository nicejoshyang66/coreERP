<!-- 2026-12-15 14:30 added: 物件基本資料 (BASP003, table _O_OBJECT) -->
<!-- Same layout as BASComPay/List.vue -->
<!-- Data: props.keyword, rows from BASObjectController.List -->
<!-- Labels = column descriptions (MS_Description) of _O_OBJECT -->
<!-- Rights: $page.props.rights (新增 / 修改 / 刪除 buttons are gray + lock when not allowed) -->
<!-- 2026-12-24 11:20 modified: 物件分類 filter (_P_OBJCLS) + 所屬分類 checkboxes (_O_OBJCLS, one object can be in many classes) -->
<script setup>
import { ref, computed, watch, onMounted } from 'vue';   // 2026-12-24 14:00 modified: onMounted
import { Head, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';
import { confirmBox } from '../../confirm.js';

const props = defineProps({
    keyword: String,
    classId: String,      // 2026-12-24 11:20 added: class used by the filter ('' = all)
    rows: Array,
    unitOptions: Array,   // 2026-12-22 15:40 added: [{ codeId, codeName }] of UNIT (共用選單設定)
    classOptions: Array   // 2026-12-24 11:20 added: [{ classId, className, isStop }] of _P_OBJCLS
});

// 2026-12-24 11:20 added: class id -> 'M6 買賣.成品' (just the id when it is not in the list)
function classText(id) {
    const found = props.classOptions.find(c => c.classId === id);
    if (found) {
        return found.classId + ' ' + found.className;
    }
    return id;
}

// 2026-12-22 15:40 added: unit code -> 'PC 個' (just the code when it is not in the list)
function unitText(unit) {
    if (!unit) {
        return '';
    }
    const found = props.unitOptions.find(u => u.codeId === unit);
    if (found) {
        return found.codeId + ' ' + found.codeName;
    }
    return unit;
}

const page = usePage();
const title = computed(() => page.props.pageTitle || '物件基本資料');
const rights = computed(() => page.props.rights);   // { canAdd, canEdit, canDelete ... }

const keyword = ref(props.keyword);
const classId = ref(props.classId);   // 2026-12-24 11:20 added: the filter dropdown
const error = ref('');

// the 查詢 modal
const searchModal = ref(null);

// Modal and its form
const formModal = ref(null);
const form = ref({});
const isNew = ref(true);
const isView = ref(false);
const formError = ref('');
const busy = ref(false);

// modal title, e.g. 物件資料表 - 新增
const formTitle = computed(() => {
    let mode = '修改';
    if (isView.value) {
        mode = '檢視';
    } else if (isNew.value) {
        mode = '新增';
    }
    return '物件資料表 - ' + mode;
});

// ---------- paging (front-end) ----------
const pageNo = ref(1);   // current page number
const pageSize = ref(10);
const pageSizeOptions = [5, 10, 20, 50];

// total rows
const totalCount = computed(() => props.rows.length);

// total pages
const totalPages = computed(() => Math.ceil(totalCount.value / pageSize.value));

// first row number of this page (1-based)
const startItem = computed(() => {
    if (totalCount.value === 0) {
        return 0;
    }
    return (pageNo.value - 1) * pageSize.value + 1;
});

// last row number of this page
const endItem = computed(() => {
    let end = pageNo.value * pageSize.value;
    if (end > totalCount.value) {
        end = totalCount.value;
    }
    return end;
});

// rows shown on this page
const pagedRows = computed(() => {
    const start = (pageNo.value - 1) * pageSize.value;
    return props.rows.slice(start, start + pageSize.value);
});

// page numbers: current page and 2 pages before / after
const pageNumbers = computed(() => {
    let startPage = pageNo.value - 2;
    let endPage = pageNo.value + 2;
    if (startPage < 1) {
        startPage = 1;
    }
    if (endPage > totalPages.value) {
        endPage = totalPages.value;
    }
    const list = [];
    for (let i = startPage; i <= endPage; i++) {
        list.push(i);
    }
    return list;
});

// After a delete the last page may be gone -> go to the last page that still exists
watch(() => props.rows, function () {
    if (pageNo.value > totalPages.value) {
        pageNo.value = Math.max(1, totalPages.value);
    }
});

// go to page n
function goPage(n) {
    if (n < 1 || n > totalPages.value) {
        return;
    }
    pageNo.value = n;
}

function changePageSize() {
    pageNo.value = 1;
}

// ---------- query ----------

// open the 查詢 modal
function openSearch() {
    keyword.value = props.keyword;   // show the keyword used now
    showModal(searchModal.value);
}

// /BASObject/List?keyword=xxx&classId=xx (the server sends the new rows)
// 2026-12-24 11:20 modified: also send the class filter
function searchRows() {
    error.value = '';
    pageNo.value = 1;
    hideModal(searchModal.value);
    router.get('/BASObject/List', { keyword: keyword.value, classId: classId.value }, {
        preserveState: true,
        preserveScroll: true
    });
}

// 2026-12-24 11:20 added: the class dropdown changed -> query again (keep the keyword used now)
function changeClass() {
    keyword.value = props.keyword;
    searchRows();
}

// remove the keyword and show all rows again
function clearSearch() {
    keyword.value = '';
    searchRows();
}

// ---------- create / edit / view ----------

function openCreate() {
    if (!rights.value.canAdd) {
        return;
    }
    isNew.value = true;
    isView.value = false;
    formError.value = '';
    form.value = {
        objectId: '', objectName: '', unit: '', describe: '',
        isStore: false, isCost: false, isStop: false, remark: '',
        classIds: []   // 2026-12-24 11:20 added: 所屬分類
    };
    // 2026-12-24 11:20 added: a class is chosen in the filter -> tick it already
    if (props.classId) {
        form.value.classIds.push(props.classId);
    }
    showModal(formModal.value);
}

function openEdit(item) {
    // no 修改 right
    if (!rights.value.canEdit) {
        return;
    }
    isNew.value = false;
    isView.value = false;
    formError.value = '';
    form.value = Object.assign({}, item);   // copy, so the table does not change before saving
    form.value.unit = item.unit || '';      // 2026-12-22 15:40 added: null -> '' so the dropdown shows （請選擇）
    form.value.classIds = item.classIds.slice();   // 2026-12-24 11:20 added: copy the array too
    showModal(formModal.value);
}

function openView(item) {
    isNew.value = false;
    isView.value = true;
    formError.value = '';
    form.value = Object.assign({}, item);
    form.value.unit = item.unit || '';      // 2026-12-22 15:40 added
    form.value.classIds = item.classIds.slice();   // 2026-12-24 11:20 added
    showModal(formModal.value);
}

function saveRow() {
    // in view mode the 確定 button only closes the modal
    if (isView.value) {
        hideModal(formModal.value);
        return;
    }
    if (busy.value) {
        return;
    }
    busy.value = true;
    formError.value = '';

    let url = '/BASObject/Update';
    if (isNew.value) {
        url = '/BASObject/Create';
    }

    router.post(url, form.value, {
        preserveScroll: true,
        onSuccess: function () {
            hideModal(formModal.value);
        },
        onError: function (errors) {
            formError.value = errors.message;
        },
        onFinish: function () {
            busy.value = false;
        }
    });
}

// ---------- 所屬分類 picker (2026-12-24 14:00 added) ----------

const classModal = ref(null);
const pickIds = ref([]);   // ticked class ids in the picker (copied back to the form only on 確定)

function openClassPicker() {
    pickIds.value = form.value.classIds.slice();   // copy, so 取消 does not change the form
    showModal(classModal.value);
}

// click on a row: ticked -> untick, not ticked -> tick
function togglePick(id) {
    const index = pickIds.value.indexOf(id);
    if (index >= 0) {
        pickIds.value.splice(index, 1);
    } else {
        pickIds.value.push(id);
    }
}

function confirmClassPicker() {
    // keep the same order as the class list (C1, G1, M1 ...)
    const list = [];
    for (const c of props.classOptions) {
        if (pickIds.value.includes(c.classId)) {
            list.push(c.classId);
        }
    }
    form.value.classIds = list;
    hideModal(classModal.value);
}

// Bootstrap removes 'modal-open' from <body> when the picker closes,
// but the form modal is still open -> add it back (so the page behind does not scroll)
onMounted(function () {
    classModal.value.addEventListener('hidden.bs.modal', function () {
        if (formModal.value.classList.contains('show')) {
            document.body.classList.add('modal-open');
        }
    });
});

// ---------- delete ----------

async function deleteRow(item) {
    // no 刪除 right
    if (!rights.value.canDelete) {
        return;
    }
    const text = '確定要刪除 ' + item.objectId + ' ' + (item.objectName || '') + ' ？';
    const ok = await confirmBox(text);
    if (!ok) {
        return;
    }

    error.value = '';
    router.post('/BASObject/Delete?objectId=' + encodeURIComponent(item.objectId), {}, {
        preserveScroll: true,
        onError: function (errors) {
            error.value = errors.message;
        }
    });
}
</script>

<template>

    <Head v-bind:title="title" />

    <!-- blue panel (title bar + buttons + table + paging) -->
    <div class="card data-panel">
        <div class="card-header data-panel-header">{{ title }}</div>

        <div class="card-body p-2">
            <!-- buttons + rows per page -->
            <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                <!-- no 新增 right -> gray + lock + disabled -->
                <button type="button" class="btn btn-sm" v-on:click="openCreate"
                    v-bind:class="rights.canAdd ? 'btn-primary' : 'btn-noright'" v-bind:disabled="!rights.canAdd"
                    v-bind:title="rights.canAdd ? '' : '無新增權限'">
                    <i class="bi" v-bind:class="rights.canAdd ? 'bi-plus-lg' : 'bi-lock-fill'"></i> 新增
                </button>
                <button type="button" class="btn btn-primary btn-sm" v-on:click="openSearch">
                    <i class="bi bi-search"></i> 查詢
                </button>

                <!-- 2026-12-24 11:20 added: 物件分類 filter, change -> query at once -->
                <select class="form-select form-select-sm ms-1" style="width:auto;" v-model="classId"
                    v-on:change="changeClass">
                    <option value="">全部分類</option>
                    <option v-for="c in props.classOptions" v-bind:key="c.classId" v-bind:value="c.classId">
                        {{ c.classId }} {{ c.className }}{{ c.isStop ? ' (停用)' : '' }}
                    </option>
                </select>

                <!-- the keyword used now, click x to show all rows -->
                <span v-if="props.keyword" class="badge text-bg-light border ms-1">
                    查詢條件：{{ props.keyword }}
                    <a href="#" class="text-danger ms-1" title="清除查詢條件" v-on:click.prevent="clearSearch">
                        <i class="bi bi-x-lg"></i>
                    </a>
                </span>

                <!-- rows per page (pushed to the right) -->
                <div class="ms-auto d-flex align-items-center">
                    <label class="me-2 text-nowrap small">每頁筆數</label>
                    <select class="form-select form-select-sm" style="width:80px;" v-model.number="pageSize"
                        v-on:change="changePageSize">
                        <option v-for="size in pageSizeOptions" v-bind:key="size" v-bind:value="size">{{ size }}</option>
                    </select>
                </div>
            </div>

            <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

            <!-- Object table. Less important columns are hidden on small screens -->
            <div class="table-responsive">
                <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                    <thead class="table-light">
                        <tr>
                            <!-- icon buttons are in the first column -->
                            <th class="col-actions"></th>
                            <th class="text-nowrap">物件編號</th>
                            <th class="text-nowrap">物件名稱</th>
                            <th class="text-nowrap">單位</th>
                            <th class="d-none d-lg-table-cell">物件規格</th>
                            <th class="text-nowrap text-center d-none d-md-table-cell">是否庫存</th>
                            <th class="text-nowrap text-center d-none d-md-table-cell">是否成本</th>
                            <th class="text-nowrap text-center">是否停用</th>
                            <!-- 2026-12-24 15:00 modified: 所屬分類 moved here (before 備註), hidden on small screens -->
                            <th class="text-nowrap d-none d-lg-table-cell">所屬分類</th>
                            <th class="d-none d-xl-table-cell">備註</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-if="props.rows.length === 0">
                            <td colspan="10" class="text-muted">沒有資料。</td> <!-- 2026-12-24 11:20 modified: 9 -> 10 -->
                        </tr>
                        <!-- show only rows of this page -->
                        <tr v-for="item in pagedRows" v-bind:key="item.objectId">
                            <!-- eye = 檢視, pencil = 修改, x = 刪除 -->
                            <!-- no 修改 / 刪除 right -> gray lock icon + disabled -->
                            <td class="col-actions">
                                <button type="button" class="btn-icon text-primary" title="檢視"
                                    v-on:click="openView(item)">
                                    <i class="bi bi-eye-fill"></i>
                                </button>
                                <button type="button" class="btn-icon"
                                    v-bind:class="rights.canEdit ? 'text-primary' : 'icon-noright'"
                                    v-bind:disabled="!rights.canEdit" v-bind:title="rights.canEdit ? '修改' : '無修改權限'"
                                    v-on:click="openEdit(item)">
                                    <i class="bi" v-bind:class="rights.canEdit ? 'bi-pencil-fill' : 'bi-lock-fill'"></i>
                                </button>
                                <button type="button" class="btn-icon"
                                    v-bind:class="rights.canDelete ? 'text-primary' : 'icon-noright'"
                                    v-bind:disabled="!rights.canDelete"
                                    v-bind:title="rights.canDelete ? '刪除' : '無刪除權限'" v-on:click="deleteRow(item)">
                                    <i class="bi" v-bind:class="rights.canDelete ? 'bi-x-lg' : 'bi-lock-fill'"></i>
                                </button>
                            </td>
                            <td class="text-nowrap">{{ item.objectId }}</td>
                            <td>{{ item.objectName }}</td>
                            <td class="text-nowrap">{{ unitText(item.unit) }}</td> <!-- 2026-12-22 15:40 modified: code + name -->

                            <td class="d-none d-lg-table-cell">{{ item.describe }}</td>
                            <!-- bit columns: read-only checkbox -->
                            <td class="text-center d-none d-md-table-cell">
                                <input type="checkbox" class="form-check-input" v-bind:checked="item.isStore" disabled />
                            </td>
                            <td class="text-center d-none d-md-table-cell">
                                <input type="checkbox" class="form-check-input" v-bind:checked="item.isCost" disabled />
                            </td>
                            <td class="text-center">
                                <input type="checkbox" class="form-check-input" v-bind:checked="item.isStop" disabled />
                            </td>
                            <!-- 2026-12-24 15:00 modified: moved before 備註, show only the class id (mouse over = full name) -->
                            <td class="d-none d-lg-table-cell">
                                <span v-for="c in item.classIds" v-bind:key="c" v-bind:title="classText(c)"
                                    class="badge text-bg-light border fw-normal me-1">{{ c }}</span>
                            </td>
                            <td class="d-none d-xl-table-cell">{{ item.remark }}</td>
                        </tr>
                    </tbody>
                </table>
            </div>

            <!-- row info + Bootstrap pagination -->
            <div v-if="totalCount > 0" class="d-flex flex-wrap justify-content-between align-items-center gap-2 mt-2">
                <div class="small">共 {{ totalCount }} 筆，目前顯示第 {{ startItem }} - {{ endItem }} 筆</div>

                <nav>
                    <ul class="pagination pagination-sm flex-wrap mb-0">
                        <li class="page-item" v-bind:class="{ disabled: pageNo === 1 }">
                            <a class="page-link" href="#" v-on:click.prevent="goPage(1)">第一頁</a>
                        </li>
                        <li class="page-item" v-bind:class="{ disabled: pageNo === 1 }">
                            <a class="page-link" href="#" v-on:click.prevent="goPage(pageNo - 1)">上一頁</a>
                        </li>
                        <li class="page-item" v-for="n in pageNumbers" v-bind:key="n"
                            v-bind:class="{ active: n === pageNo }">
                            <a class="page-link" href="#" v-on:click.prevent="goPage(n)">{{ n }}</a>
                        </li>
                        <li class="page-item" v-bind:class="{ disabled: pageNo === totalPages }">
                            <a class="page-link" href="#" v-on:click.prevent="goPage(pageNo + 1)">下一頁</a>
                        </li>
                        <li class="page-item" v-bind:class="{ disabled: pageNo === totalPages }">
                            <a class="page-link" href="#" v-on:click.prevent="goPage(totalPages)">最末頁</a>
                        </li>
                    </ul>
                </nav>
            </div>
        </div>
    </div>

    <!-- ==================== Modal: 查詢 ==================== -->
    <div class="modal fade" ref="searchModal" tabindex="-1">
        <div class="modal-dialog">
            <div class="modal-content">
                <form v-on:submit.prevent="searchRows">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">物件資料表查詢</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 align-items-center">
                            <label class="col-12 col-sm-3 col-form-label text-sm-end fw-bold">關鍵字</label>
                            <div class="col-12 col-sm-9">
                                <input type="text" class="form-control form-control-sm" v-model="keyword"
                                    placeholder="物件編號 / 物件名稱 / 物件規格" />
                            </div>
                        </div>
                    </div>
                    <div class="modal-footer py-2">
                        <button type="submit" class="btn btn-primary btn-sm">查詢</button>
                        <button type="button" class="btn btn-light border btn-sm" data-bs-dismiss="modal">取消</button>
                    </div>
                </form>
            </div>
        </div>
    </div>

    <!-- ==================== Modal: object form ==================== -->
    <!-- two columns, label on the left (on top on phones), required label = red * -->
    <div class="modal fade" ref="formModal" tabindex="-1">
        <div class="modal-dialog modal-lg modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveRow" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">{{ formTitle }}</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <!-- fieldset disabled = all fields read only (gray) in view mode -->
                        <fieldset v-bind:disabled="isView">
                            <div class="row g-2 data-form">
                                <!-- 物件編號 (gray, cannot change when editing) -->
                                <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                    <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*物件編號</label>
                                    <div class="col-12 col-sm-8">
                                        <input type="text" class="form-control form-control-sm" v-model="form.objectId"
                                            maxlength="20" v-bind:readonly="!isNew" required />
                                        <!-- 2026-12-24 10:00 modified: maxlength 10 -> 20 (same as DB) -->
                                    </div>
                                </div>
                                <!-- 單位 -->
                                <!-- 2026-12-22 15:40 modified: text box -> dropdown of UNIT (共用選單設定) -->
                                <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                    <!-- 2026-12-22 16:10 modified: required (red *) -->
                                    <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*單位</label>
                                    <div class="col-12 col-sm-8">
                                        <select class="form-select form-select-sm" v-model="form.unit" required>
                                            <option value="">（請選擇）</option>
                                            <option v-for="u in props.unitOptions" v-bind:key="u.codeId" v-bind:value="u.codeId">
                                                {{ u.codeId }} {{ u.codeName }}
                                            </option>
                                        </select>
                                    </div>
                                </div>
                                <!-- 物件名稱 -->
                                <div class="col-12 d-flex flex-wrap align-items-center">
                                    <label class="col-12 col-sm-4 col-md-2 col-form-label text-sm-end pe-sm-3 text-danger">*物件名稱</label>
                                    <div class="col-12 col-sm-8 col-md-10">
                                        <input type="text" class="form-control form-control-sm" v-model="form.objectName"
                                            maxlength="60" required />
                                    </div>
                                </div>
                                <!-- 2026-12-24 11:20 added: 所屬分類 -->
                                <!-- 2026-12-24 14:00 modified: checkboxes -> badges + 選擇 button (opens the class window) -->
                                <div class="col-12 d-flex flex-wrap align-items-center">
                                    <label class="col-12 col-sm-4 col-md-2 col-form-label text-sm-end pe-sm-3 text-danger">*所屬分類</label>
                                    <div class="col-12 col-sm-8 col-md-10 d-flex flex-wrap align-items-center gap-1">
                                        <button type="button" class="btn btn-primary btn-sm" v-on:click="openClassPicker">
                                            <i class="bi bi-list-check"></i> 選擇
                                        </button>
                                        <span v-for="c in form.classIds" v-bind:key="c"
                                            class="badge text-bg-light border fw-normal">{{ classText(c) }}</span>
                                        <span v-if="!form.classIds || form.classIds.length === 0"
                                            class="text-muted small">（尚未選擇）</span>
                                    </div>
                                </div>
                                <!-- 物件規格 -->
                                <div class="col-12 d-flex flex-wrap align-items-center">
                                    <label class="col-12 col-sm-4 col-md-2 col-form-label text-sm-end pe-sm-3">物件規格</label>
                                    <div class="col-12 col-sm-8 col-md-10">
                                        <input type="text" class="form-control form-control-sm" v-model="form.describe"
                                            maxlength="100" />
                                    </div>
                                </div>
                                <!-- 是否庫存 / 是否成本 / 是否停用 -->
                                <div class="col-12 d-flex flex-wrap align-items-center">
                                    <label class="col-12 col-sm-4 col-md-2 col-form-label text-sm-end pe-sm-3">設定</label>
                                    <div class="col-12 col-sm-8 col-md-10">
                                        <div class="form-check form-check-inline">
                                            <input type="checkbox" class="form-check-input" id="chkIsStore"
                                                v-model="form.isStore" />
                                            <label class="form-check-label" for="chkIsStore">是否庫存</label>
                                        </div>
                                        <div class="form-check form-check-inline">
                                            <input type="checkbox" class="form-check-input" id="chkIsCost"
                                                v-model="form.isCost" />
                                            <label class="form-check-label" for="chkIsCost">是否成本</label>
                                        </div>
                                        <div class="form-check form-check-inline">
                                            <input type="checkbox" class="form-check-input" id="chkIsStop"
                                                v-model="form.isStop" />
                                            <label class="form-check-label" for="chkIsStop">是否停用</label>
                                        </div>
                                    </div>
                                </div>
                                <!-- 備註 -->
                                <div class="col-12 d-flex flex-wrap">
                                    <label class="col-12 col-sm-4 col-md-2 col-form-label text-sm-end pe-sm-3">備註</label>
                                    <div class="col-12 col-sm-8 col-md-10">
                                        <textarea class="form-control form-control-sm" rows="2" maxlength="100"
                                            v-model="form.remark"></textarea>
                                    </div>
                                </div>
                            </div>
                        </fieldset>
                        <div v-if="formError" class="alert alert-danger mt-3 mb-0 py-2">{{ formError }}</div>
                    </div>
                    <!-- 確定 / 取消 on the right, view mode shows only 確定 -->
                    <div class="modal-footer py-2">
                        <button type="submit" class="btn btn-primary btn-sm" v-bind:disabled="busy">確定</button>
                        <button type="button" class="btn btn-light border btn-sm" data-bs-dismiss="modal"
                            v-if="!isView">取消</button>
                    </div>
                </form>
            </div>
        </div>
    </div>

    <!-- ==================== Modal: 所屬分類 picker ==================== -->
    <!-- 2026-12-24 14:00 added: opened over the object form, tick classes then 確定 -->
    <!-- modal-stack = shown above the form modal (css/app.css) -->
    <div class="modal fade modal-stack" ref="classModal" tabindex="-1">
        <div class="modal-dialog modal-dialog-scrollable">
            <div class="modal-content">
                <div class="modal-header data-panel-header">
                    <h5 class="modal-title">物件分類 - 選擇</h5>
                    <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                </div>
                <div class="modal-body p-2">
                    <table class="table table-sm table-bordered table-hover align-middle mb-0 data-table">
                        <thead class="table-light">
                            <tr>
                                <th class="text-center" style="width:50px;">選取</th>
                                <th class="text-nowrap">分類代號</th>
                                <th class="text-nowrap">分類名稱</th>
                            </tr>
                        </thead>
                        <tbody>
                            <tr v-if="props.classOptions.length === 0">
                                <td colspan="3" class="text-muted">沒有分類資料。</td>
                            </tr>
                            <!-- click anywhere on the row = tick / untick -->
                            <tr v-for="c in props.classOptions" v-bind:key="c.classId" style="cursor:pointer;"
                                v-bind:class="{ 'table-primary': pickIds.includes(c.classId) }"
                                v-on:click="togglePick(c.classId)">
                                <td class="text-center">
                                    <!-- .stop: the row click already does the tick -->
                                    <input type="checkbox" class="form-check-input" v-bind:value="c.classId"
                                        v-model="pickIds" v-on:click.stop />
                                </td>
                                <td class="text-nowrap">{{ c.classId }}</td>
                                <td>
                                    {{ c.className }}
                                    <span v-if="c.isStop" class="text-muted small">(停用)</span>
                                </td>
                            </tr>
                        </tbody>
                    </table>
                </div>
                <div class="modal-footer py-2">
                    <span class="small me-auto">已選 {{ pickIds.length }} 個</span>
                    <button type="button" class="btn btn-primary btn-sm" v-on:click="confirmClassPicker">確定</button>
                    <button type="button" class="btn btn-light border btn-sm" data-bs-dismiss="modal">取消</button>
                </div>
            </div>
        </div>
    </div>
</template>
<!-- the page styles are in css/app.css (shared by all list pages) -->
