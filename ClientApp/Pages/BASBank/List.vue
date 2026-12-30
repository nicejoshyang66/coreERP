<!-- 2026-12-18 11:00 added: 銀行基本設定 (BSSP004, table _P_BANK) -->
<!-- Same layout as BASCustomer/List.vue -->
<!-- Data: props.keyword, rows from BASBankController.List -->
<!-- Rights: $page.props.rights (新增 / 修改 / 刪除 buttons are gray + lock when not allowed) -->
<script setup>
import { ref, computed, watch } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';
import { confirmBox } from '../../confirm.js';

const props = defineProps({
    keyword: String,
    rows: Array
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '銀行基本設定');
const rights = computed(() => page.props.rights);   // { canAdd, canEdit, canDelete ... }

const keyword = ref(props.keyword);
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

// modal title, e.g. 銀行資料表 - 新增
const formTitle = computed(() => {
    let mode = '修改';
    if (isView.value) {
        mode = '檢視';
    } else if (isNew.value) {
        mode = '新增';
    }
    return '銀行資料表 - ' + mode;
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

// /BASBank/List?keyword=xxx (the server sends the new rows)
function searchRows() {
    error.value = '';
    pageNo.value = 1;
    hideModal(searchModal.value);
    router.get('/BASBank/List', { keyword: keyword.value }, {
        preserveState: true,
        preserveScroll: true
    });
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
    form.value = { bankId: '', bankName: '', isStop: false, remark: '' };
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
    showModal(formModal.value);
}

function openView(item) {
    isNew.value = false;
    isView.value = true;
    formError.value = '';
    form.value = Object.assign({}, item);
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

    let url = '/BASBank/Update';
    if (isNew.value) {
        url = '/BASBank/Create';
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

// ---------- delete ----------

async function deleteRow(item) {
    // no 刪除 right
    if (!rights.value.canDelete) {
        return;
    }
    const text = '確定要刪除 ' + item.bankId + ' ' + (item.bankName || '') + ' ？';
    const ok = await confirmBox(text);
    if (!ok) {
        return;
    }

    error.value = '';
    router.post('/BASBank/Delete?bankId=' + encodeURIComponent(item.bankId), {}, {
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

            <!-- Bank table. 備註 is hidden on small screens -->
            <div class="table-responsive">
                <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                    <thead class="table-light">
                        <tr>
                            <!-- icon buttons are in the first column -->
                            <th class="col-actions"></th>
                            <th class="text-nowrap">銀行代碼</th>
                            <th class="text-nowrap">銀行名稱</th>
                            <th class="text-nowrap text-center">停用</th>
                            <th class="d-none d-md-table-cell">備註</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-if="props.rows.length === 0">
                            <td colspan="5" class="text-muted">沒有資料。</td>
                        </tr>
                        <!-- show only rows of this page -->
                        <tr v-for="item in pagedRows" v-bind:key="item.bankId">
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
                            <td class="text-nowrap">{{ item.bankId }}</td>
                            <td>{{ item.bankName }}</td>
                            <!-- bit column: read-only checkbox -->
                            <td class="text-center">
                                <input type="checkbox" class="form-check-input" v-bind:checked="item.isStop" disabled />
                            </td>
                            <td class="d-none d-md-table-cell">{{ item.remark }}</td>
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
                        <h5 class="modal-title">銀行資料表查詢</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 align-items-center">
                            <label class="col-12 col-sm-3 col-form-label text-sm-end fw-bold">關鍵字</label>
                            <div class="col-12 col-sm-9">
                                <input type="text" class="form-control form-control-sm" v-model="keyword"
                                    placeholder="銀行代碼 / 銀行名稱" />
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

    <!-- ==================== Modal: bank form ==================== -->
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
                                <!-- 銀行代碼 (gray, cannot change when editing) -->
                                <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                    <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*銀行代碼</label>
                                    <div class="col-12 col-sm-8">
                                        <input type="text" class="form-control form-control-sm" v-model="form.bankId"
                                            maxlength="3" v-bind:readonly="!isNew" required />
                                    </div>
                                </div>
                                <!-- 停用 -->
                                <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                    <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">停用</label>
                                    <div class="col-12 col-sm-8">
                                        <div class="form-check">
                                            <input type="checkbox" class="form-check-input" id="chkIsStop"
                                                v-model="form.isStop" />
                                            <label class="form-check-label" for="chkIsStop">是否停用</label>
                                        </div>
                                    </div>
                                </div>
                                <!-- 銀行名稱 -->
                                <div class="col-12 d-flex flex-wrap align-items-center">
                                    <label class="col-12 col-sm-4 col-md-2 col-form-label text-sm-end pe-sm-3 text-danger">*銀行名稱</label>
                                    <div class="col-12 col-sm-8 col-md-10">
                                        <input type="text" class="form-control form-control-sm" v-model="form.bankName"
                                            maxlength="25" required />
                                    </div>
                                </div>
                                <!-- 備註 -->
                                <div class="col-12 d-flex flex-wrap">
                                    <label class="col-12 col-sm-4 col-md-2 col-form-label text-sm-end pe-sm-3">備註</label>
                                    <div class="col-12 col-sm-8 col-md-10">
                                        <textarea class="form-control form-control-sm" rows="2"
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
</template>
<!-- the page styles are in css/app.css (shared by all list pages) -->
