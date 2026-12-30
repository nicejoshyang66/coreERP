<!-- 2026-12-22 17:00 added: 出貨申請 list (MASP002, B_SALE_HEAD) - same as MASPurchase/List.vue -->
<!-- Data: props.keyword, rows from MASSaleController.List (V_B_SALE_HEAD) -->
<!--   row.className = 出貨 / 退貨, row.signAmount = 總計 with sign (退貨 = negative, red) -->
<!-- Rights: $page.props.rights (新增 / 修改 / 刪除 buttons are gray + lock when not allowed) -->
<!-- Icons: eye = 檢視, pencil = 修改, x = 刪除, paper plane = 送簽 -->
<!--   a sent document (isFlow) can not be changed / deleted / sent again -->
<script setup>
import { ref, computed, watch } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';
import { confirmBox } from '../../confirm.js';
import FlowBadge from '../../Components/FlowBadge.vue';

const props = defineProps({
    keyword: String,
    rows: Array
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '出貨申請');
const rights = computed(() => page.props.rights);   // { canAdd, canEdit, canDelete ... }

const keyword = ref(props.keyword);
const error = ref('');
const searchModal = ref(null);

// ---------- paging (front-end) ----------
const pageNo = ref(1);
const pageSize = ref(10);
const pageSizeOptions = [5, 10, 20, 50];

const totalCount = computed(() => props.rows.length);
const totalPages = computed(() => Math.ceil(totalCount.value / pageSize.value));

const startItem = computed(() => {
    if (totalCount.value === 0) {
        return 0;
    }
    return (pageNo.value - 1) * pageSize.value + 1;
});

const endItem = computed(() => {
    let end = pageNo.value * pageSize.value;
    if (end > totalCount.value) {
        end = totalCount.value;
    }
    return end;
});

const pagedRows = computed(() => {
    const start = (pageNo.value - 1) * pageSize.value;
    return props.rows.slice(start, start + pageSize.value);
});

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

watch(() => props.rows, function () {
    if (pageNo.value > totalPages.value) {
        pageNo.value = Math.max(1, totalPages.value);
    }
});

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

function openSearch() {
    keyword.value = props.keyword;
    showModal(searchModal.value);
}

function searchRows() {
    error.value = '';
    pageNo.value = 1;
    hideModal(searchModal.value);
    router.get('/MASSale/List', { keyword: keyword.value }, {
        preserveState: true,
        preserveScroll: true
    });
}

function clearSearch() {
    keyword.value = '';
    searchRows();
}

// ---------- open the document page ----------

function openCreate() {
    if (!rights.value.canAdd) {
        return;
    }
    router.get('/MASSale/Edit');
}

function openView(item) {
    router.get('/MASSale/Edit', { dno: item.dno, view: 1 });
}

function openEdit(item) {
    if (!canChange(item)) {
        return;
    }
    router.get('/MASSale/Edit', { dno: item.dno });
}

// 修改 / 刪除 / 送簽 only before the document is sent
function canChange(item) {
    return !item.isFlow;
}

// ---------- delete ----------

async function deleteRow(item) {
    if (!rights.value.canDelete || !canChange(item)) {
        return;
    }
    const ok = await confirmBox('確定要刪除' + item.className + '單 ' + item.dno + ' ？\n(單身明細會一起刪除)');
    if (!ok) {
        return;
    }

    error.value = '';
    router.post('/MASSale/Delete?dno=' + encodeURIComponent(item.dno), {}, {
        preserveScroll: true,
        onError: function (errors) {
            error.value = errors.message;
        }
    });
}

// ---------- 送簽 ----------

async function sendRow(item) {
    if (!rights.value.canEdit || !canChange(item)) {
        return;
    }
    const ok = await confirmBox(item.className + '單 ' + item.dno + '，總計 ' + item.amount.toLocaleString() + ' 元。\n送簽後不能修改、刪除或抽回。',
        '確認送簽');
    if (!ok) {
        return;
    }

    error.value = '';
    router.post('/MASSale/Send?dno=' + encodeURIComponent(item.dno), {}, {
        preserveScroll: true,
        onError: function (errors) {
            error.value = errors.message;
        }
    });
}
</script>

<template>

    <Head v-bind:title="title" />

    <div class="card data-panel">
        <div class="card-header data-panel-header">{{ title }}</div>

        <div class="card-body p-2">
            <!-- buttons + rows per page -->
            <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                <button type="button" class="btn btn-sm" v-on:click="openCreate"
                    v-bind:class="rights.canAdd ? 'btn-primary' : 'btn-noright'" v-bind:disabled="!rights.canAdd"
                    v-bind:title="rights.canAdd ? '' : '無新增權限'">
                    <i class="bi" v-bind:class="rights.canAdd ? 'bi-plus-lg' : 'bi-lock-fill'"></i> 新增
                </button>
                <button type="button" class="btn btn-primary btn-sm" v-on:click="openSearch">
                    <i class="bi bi-search"></i> 查詢
                </button>

                <span v-if="props.keyword" class="badge text-bg-light border ms-1">
                    查詢條件：{{ props.keyword }}
                    <a href="#" class="text-danger ms-1" title="清除查詢條件" v-on:click.prevent="clearSearch">
                        <i class="bi bi-x-lg"></i>
                    </a>
                </span>

                <div class="ms-auto d-flex align-items-center">
                    <label class="me-2 text-nowrap small">每頁筆數</label>
                    <select class="form-select form-select-sm" style="width:80px;" v-model.number="pageSize"
                        v-on:change="changePageSize">
                        <option v-for="size in pageSizeOptions" v-bind:key="size" v-bind:value="size">{{ size }}</option>
                    </select>
                </div>
            </div>

            <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

            <div class="table-responsive">
                <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                    <thead class="table-light">
                        <tr>
                            <th class="col-actions" style="width:110px;"></th>
                            <th class="text-nowrap">單號</th>
                            <th class="text-nowrap">日期</th>
                            <th class="text-nowrap text-center">類別</th>
                            <th class="text-nowrap">客戶</th>
                            <th class="d-none d-lg-table-cell">聯絡人</th>
                            <th class="d-none d-md-table-cell">業務人員</th>
                            <th class="text-nowrap text-end">總計</th>
                            <th class="text-nowrap">簽核狀態</th>
                            <th class="d-none d-xl-table-cell">備註</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-if="props.rows.length === 0">
                            <td colspan="10" class="text-muted">沒有資料。</td>
                        </tr>
                        <tr v-for="item in pagedRows" v-bind:key="item.dno">
                            <td class="col-actions">
                                <button type="button" class="btn-icon text-primary" title="檢視"
                                    v-on:click="openView(item)">
                                    <i class="bi bi-eye-fill"></i>
                                </button>
                                <!-- 修改: needs the right + not sent -->
                                <button type="button" class="btn-icon"
                                    v-bind:class="rights.canEdit && canChange(item) ? 'text-primary' : 'icon-noright'"
                                    v-bind:disabled="!rights.canEdit || !canChange(item)"
                                    v-bind:title="!rights.canEdit ? '無修改權限' : (canChange(item) ? '修改' : '已送簽，不能修改')"
                                    v-on:click="openEdit(item)">
                                    <i class="bi" v-bind:class="rights.canEdit ? 'bi-pencil-fill' : 'bi-lock-fill'"></i>
                                </button>
                                <button type="button" class="btn-icon"
                                    v-bind:class="rights.canDelete && canChange(item) ? 'text-primary' : 'icon-noright'"
                                    v-bind:disabled="!rights.canDelete || !canChange(item)"
                                    v-bind:title="!rights.canDelete ? '無刪除權限' : (canChange(item) ? '刪除' : '已送簽，不能刪除')"
                                    v-on:click="deleteRow(item)">
                                    <i class="bi" v-bind:class="rights.canDelete ? 'bi-x-lg' : 'bi-lock-fill'"></i>
                                </button>
                                <button type="button" class="btn-icon"
                                    v-bind:class="rights.canEdit && canChange(item) ? 'text-success' : 'icon-noright'"
                                    v-bind:disabled="!rights.canEdit || !canChange(item)"
                                    v-bind:title="!rights.canEdit ? '無修改權限' : (canChange(item) ? '送簽' : '已送簽')"
                                    v-on:click="sendRow(item)">
                                    <i class="bi bi-send-fill"></i>
                                </button>
                            </td>
                            <td>{{ item.dno }}</td>
                            <td class="text-nowrap">{{ item.dnoDate }}</td>
                            <!-- 出貨 = blue, 退貨 = red -->
                            <td class="text-center">
                                <span class="badge" v-bind:class="item.class === 0 ? 'text-bg-danger' : 'text-bg-info'">
                                    {{ item.className }}
                                </span>
                            </td>
                            <td class="text-nowrap">{{ item.debitNick || item.debitId }}</td>
                            <td class="d-none d-lg-table-cell">{{ item.contact }}</td>
                            <td class="d-none d-md-table-cell">{{ item.staffName || item.staffId }}</td>
                            <!-- signAmount from V_B_SALE_HEAD: 退貨 = negative (red) -->
                            <td class="text-end" v-bind:class="{ 'text-danger': item.signAmount < 0 }">
                                {{ item.signAmount.toLocaleString() }}
                            </td>
                            <td class="text-nowrap"><FlowBadge v-bind:row="item" /></td>
                            <td class="d-none d-xl-table-cell">{{ item.remark }}</td>
                        </tr>
                    </tbody>
                </table>
            </div>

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
                        <h5 class="modal-title">出貨申請查詢</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 align-items-center">
                            <label class="col-12 col-sm-3 col-form-label text-sm-end fw-bold">關鍵字</label>
                            <div class="col-12 col-sm-9">
                                <input type="text" class="form-control form-control-sm" v-model="keyword"
                                    placeholder="單號 / 客戶 / 聯絡人" />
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
</template>
