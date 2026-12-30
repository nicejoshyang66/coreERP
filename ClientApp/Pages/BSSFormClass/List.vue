<!-- 2026-12-24 18:00 added: 表單物件分類設定 (BSSP005, table _P_FORMCLS) -->
<!-- Same layout as BASBank/List.vue -->
<!-- Data: props.keyword, rows, classOptions from BSSFormClassController.List -->
<!-- One row = one program (SYS_PROGRAM). No class ticked = the form can use ALL classes. -->
<!-- 2026-12-29 10:10 modified: every ticked class + 傳票類型 (FUN_ID = 出貨/進貨, FUN_ID_BACK = 退貨) -->
<!-- Rights: 修改 (pencil) = choose classes, 刪除 (x) = clear the setting (back to all classes) -->
<script setup>
import { ref, computed, watch } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';
import { confirmBox } from '../../confirm.js';

const props = defineProps({
    keyword: String,
    rows: Array,          // [{ formId, formCaption, parentId, classIds, classes }]
    classOptions: Array,  // [{ classId, className, isStop }] of _P_OBJCLS
    funOptions: Array     // 2026-12-29 10:10 added: [{ funId, funName, isEnable }] of A_FUNCTION_IDEN
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '表單物件分類設定');
const rights = computed(() => page.props.rights);   // { canAdd, canEdit, canDelete ... }

const keyword = ref(props.keyword);
const onlySet = ref(false);   // tick = show only the forms that have a setting
const error = ref('');

// class id -> class name (just '' when it is not in the list)
function className(id) {
    const found = props.classOptions.find(c => c.classId === id);
    if (found) {
        return found.className;
    }
    return '';
}

// 2026-12-29 10:10 added: text of the 2 voucher types, e.g. '(A11 / B11)', '' when nothing is set
function funText(c) {
    if (!c.funId && !c.funIdBack) {
        return '';
    }
    return '(' + (c.funId || '-') + ' / ' + (c.funIdBack || '-') + ')';
}

// 2026-12-29 10:10 added: options of one 傳票類型 dropdown = enabled ones + the one used now
function funList(usedId) {
    return props.funOptions.filter(f => f.isEnable || f.funId === usedId);
}

// rows after the 只顯示已設定 filter
const shownRows = computed(() => {
    if (!onlySet.value) {
        return props.rows;
    }
    return props.rows.filter(r => r.classIds.length > 0);
});

// ---------- paging (front-end) ----------
const pageNo = ref(1);
const pageSize = ref(10);
const pageSizeOptions = [5, 10, 20, 50];

const totalCount = computed(() => shownRows.value.length);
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
    return shownRows.value.slice(start, start + pageSize.value);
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

// the rows changed (search / filter) -> keep the page number inside the pages
watch(shownRows, function () {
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

// /BSSFormClass/List?keyword=xxx
function searchRows() {
    error.value = '';
    pageNo.value = 1;
    router.get('/BSSFormClass/List', { keyword: keyword.value }, {
        preserveState: true,
        preserveScroll: true
    });
}

function clearSearch() {
    keyword.value = '';
    searchRows();
}

// ---------- class picker (view / edit) ----------

const classModal = ref(null);
const current = ref({});      // the form row being set
const pickIds = ref([]);      // ticked class ids
const pickFun = ref({});      // 2026-12-29 10:10 added: class id -> 傳票類型 (出貨/進貨), e.g. { M6: 'A11' }
const pickFunBack = ref({});  // 2026-12-29 10:10 added: class id -> 傳票類型 (退貨), e.g. { M6: 'B11' }
const isView = ref(false);
const formError = ref('');
const busy = ref(false);

// 2026-12-29 10:10 added: copy the voucher types of the form to the dropdowns ('' = not set)
function loadFuns(item) {
    const fun = {};
    const funBack = {};
    for (const c of props.classOptions) {
        fun[c.classId] = '';
        funBack[c.classId] = '';
    }
    for (const c of item.classes) {
        fun[c.classId] = c.funId;
        funBack[c.classId] = c.funIdBack;
    }
    pickFun.value = fun;
    pickFunBack.value = funBack;
}

function openView(item) {
    isView.value = true;
    formError.value = '';
    current.value = item;
    pickIds.value = item.classIds.slice();
    loadFuns(item);   // 2026-12-29 10:10 added
    showModal(classModal.value);
}

function openEdit(item) {
    // no 修改 right
    if (!rights.value.canEdit) {
        return;
    }
    isView.value = false;
    formError.value = '';
    current.value = item;
    pickIds.value = item.classIds.slice();   // copy, so 取消 does not change the table
    loadFuns(item);   // 2026-12-29 10:10 added
    showModal(classModal.value);
}

// click on a row: ticked -> untick, not ticked -> tick
function togglePick(id) {
    if (isView.value) {
        return;
    }
    const index = pickIds.value.indexOf(id);
    if (index >= 0) {
        pickIds.value.splice(index, 1);
    } else {
        pickIds.value.push(id);
    }
}

function pickAll() {
    pickIds.value = props.classOptions.map(c => c.classId);
}

function pickNone() {
    pickIds.value = [];
}

function saveClasses() {
    // in view mode the 確定 button only closes the modal
    if (isView.value) {
        hideModal(classModal.value);
        return;
    }
    if (busy.value) {
        return;
    }
    busy.value = true;
    formError.value = '';

    // keep the same order as the class list (C1, G1, M1 ...)
    const list = [];
    for (const c of props.classOptions) {
        if (pickIds.value.includes(c.classId)) {
            // 2026-12-29 10:10 modified: + 傳票類型
            list.push({
                classId: c.classId,
                funId: pickFun.value[c.classId],
                funIdBack: pickFunBack.value[c.classId]
            });
        }
    }

    router.post('/BSSFormClass/Save', { formId: current.value.formId, classes: list }, {
        preserveScroll: true,
        onSuccess: function () {
            hideModal(classModal.value);
        },
        onError: function (errors) {
            formError.value = errors.message;
        },
        onFinish: function () {
            busy.value = false;
        }
    });
}

// ---------- clear (= all classes) ----------

async function clearRow(item) {
    if (!rights.value.canDelete || item.classIds.length === 0) {
        return;
    }
    const text = '確定要清除 ' + item.formId + ' ' + (item.formCaption || '') + ' 的物件分類設定？\n清除後可以使用全部分類。';
    const ok = await confirmBox(text);
    if (!ok) {
        return;
    }

    error.value = '';
    router.post('/BSSFormClass/Save', { formId: item.formId, classes: [] }, {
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
            <!-- keyword + 只顯示已設定 + rows per page -->
            <div class="d-flex flex-wrap align-items-center gap-2 mb-2">
                <form class="d-flex gap-1" v-on:submit.prevent="searchRows">
                    <input type="text" class="form-control form-control-sm" style="width:200px;" v-model="keyword"
                        placeholder="表單代號 / 表單名稱" />
                    <button type="submit" class="btn btn-primary btn-sm text-nowrap">
                        <i class="bi bi-search"></i> 查詢
                    </button>
                </form>

                <!-- the keyword used now, click x to show all rows -->
                <span v-if="props.keyword" class="badge text-bg-light border">
                    查詢條件：{{ props.keyword }}
                    <a href="#" class="text-danger ms-1" title="清除查詢條件" v-on:click.prevent="clearSearch">
                        <i class="bi bi-x-lg"></i>
                    </a>
                </span>

                <div class="form-check mb-0">
                    <input type="checkbox" class="form-check-input" id="chkOnlySet" v-model="onlySet" />
                    <label class="form-check-label small" for="chkOnlySet">只顯示已設定</label>
                </div>

                <!-- rows per page (pushed to the right) -->
                <div class="ms-auto d-flex align-items-center">
                    <label class="me-2 text-nowrap small">每頁筆數</label>
                    <select class="form-select form-select-sm" style="width:80px;" v-model.number="pageSize"
                        v-on:change="changePageSize">
                        <option v-for="size in pageSizeOptions" v-bind:key="size" v-bind:value="size">{{ size }}</option>
                    </select>
                </div>
            </div>

            <div class="small text-muted mb-2">
                <i class="bi bi-info-circle"></i> 沒有設定的表單，物件分類下拉會顯示全部分類。
                <!-- 2026-12-29 10:10 added -->
                出貨申請必須設定分類和傳票類型才能存檔。
            </div>

            <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

            <!-- form table. 上層 is hidden on small screens -->
            <div class="table-responsive">
                <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                    <thead class="table-light">
                        <tr>
                            <th class="col-actions"></th>
                            <th class="text-nowrap">表單代號</th>
                            <th class="text-nowrap">表單名稱</th>
                            <th class="text-nowrap d-none d-md-table-cell">上層</th>
                            <!-- 2026-12-29 10:10 modified: + 傳票類型 -->
                            <th>可用物件分類 (傳票類型 / 退貨)</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-if="shownRows.length === 0">
                            <td colspan="5" class="text-muted">沒有資料。</td>
                        </tr>
                        <tr v-for="item in pagedRows" v-bind:key="item.formId">
                            <!-- eye = 檢視, pencil = 選擇分類, x = 清除設定 -->
                            <td class="col-actions">
                                <button type="button" class="btn-icon text-primary" title="檢視"
                                    v-on:click="openView(item)">
                                    <i class="bi bi-eye-fill"></i>
                                </button>
                                <button type="button" class="btn-icon"
                                    v-bind:class="rights.canEdit ? 'text-primary' : 'icon-noright'"
                                    v-bind:disabled="!rights.canEdit" v-bind:title="rights.canEdit ? '選擇分類' : '無修改權限'"
                                    v-on:click="openEdit(item)">
                                    <i class="bi" v-bind:class="rights.canEdit ? 'bi-pencil-fill' : 'bi-lock-fill'"></i>
                                </button>
                                <button type="button" class="btn-icon"
                                    v-bind:class="rights.canDelete ? 'text-primary' : 'icon-noright'"
                                    v-bind:disabled="!rights.canDelete || item.classIds.length === 0"
                                    v-bind:title="rights.canDelete ? '清除設定' : '無刪除權限'" v-on:click="clearRow(item)">
                                    <i class="bi" v-bind:class="rights.canDelete ? 'bi-x-lg' : 'bi-lock-fill'"></i>
                                </button>
                            </td>
                            <td class="text-nowrap">{{ item.formId }}</td>
                            <td>{{ item.formCaption }}</td>
                            <td class="text-nowrap d-none d-md-table-cell">{{ item.parentId }}</td>
                            <td>
                                <span v-if="item.classIds.length === 0" class="text-muted small">（全部）</span>
                                <!-- 2026-12-29 10:10 modified: classIds -> classes, e.g. M6 買賣.成品 (A11 / B11) -->
                                <span v-for="c in item.classes" v-bind:key="c.classId"
                                    class="badge text-bg-light border me-1" v-bind:title="className(c.classId)">
                                    {{ c.classId }} {{ className(c.classId) }} {{ funText(c) }}
                                </span>
                            </td>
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

    <!-- ==================== Modal: class picker ==================== -->
    <!-- same look as the 所屬分類 picker of BASObject/List.vue -->
    <div class="modal fade" ref="classModal" tabindex="-1">
        <!-- 2026-12-29 10:10 modified: + modal-lg (2 more columns) -->
        <div class="modal-dialog modal-lg modal-dialog-scrollable">
            <div class="modal-content">
                <div class="modal-header data-panel-header">
                    <h5 class="modal-title">
                        {{ current.formId }} {{ current.formCaption }} - {{ isView ? '檢視' : '選擇物件分類' }}
                    </h5>
                    <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                </div>
                <div class="modal-body p-2">
                    <div v-if="!isView" class="d-flex gap-1 mb-2">
                        <button type="button" class="btn btn-light border btn-sm" v-on:click="pickAll">全選</button>
                        <button type="button" class="btn btn-light border btn-sm" v-on:click="pickNone">全不選</button>
                    </div>
                    <!-- 2026-12-29 10:10 added: table-responsive (small screens can scroll) -->
                    <div class="table-responsive">
                    <table class="table table-sm table-bordered table-hover align-middle mb-0 data-table">
                        <thead class="table-light">
                            <tr>
                                <th class="text-center" style="width:50px;">選取</th>
                                <th class="text-nowrap">分類代號</th>
                                <th class="text-nowrap">分類名稱</th>
                                <!-- 2026-12-29 10:10 added: 傳票類型 -->
                                <th class="text-nowrap">傳票類型 (出貨/進貨)</th>
                                <th class="text-nowrap">傳票類型 (退貨)</th>
                            </tr>
                        </thead>
                        <tbody>
                            <tr v-if="props.classOptions.length === 0">
                                <td colspan="5" class="text-muted">沒有分類資料。</td>
                            </tr>
                            <!-- click anywhere on the row = tick / untick -->
                            <tr v-for="c in props.classOptions" v-bind:key="c.classId"
                                v-bind:style="isView ? '' : 'cursor:pointer;'"
                                v-bind:class="{ 'table-primary': pickIds.includes(c.classId) }"
                                v-on:click="togglePick(c.classId)">
                                <td class="text-center">
                                    <!-- .stop: the row click already does the tick -->
                                    <input type="checkbox" class="form-check-input" v-bind:value="c.classId"
                                        v-model="pickIds" v-bind:disabled="isView" v-on:click.stop />
                                </td>
                                <td class="text-nowrap">{{ c.classId }}</td>
                                <td>
                                    {{ c.className }}
                                    <span v-if="c.isStop" class="text-muted small">(停用)</span>
                                </td>
                                <!-- 2026-12-29 10:10 added: 傳票類型, only for a ticked class -->
                                <!-- .stop: a click on the dropdown must not tick / untick the row -->
                                <td v-on:click.stop>
                                    <select class="form-select form-select-sm" style="min-width:170px;"
                                        v-model="pickFun[c.classId]"
                                        v-bind:disabled="isView || !pickIds.includes(c.classId)">
                                        <option value="">（不設定）</option>
                                        <option v-for="f in funList(pickFun[c.classId])" v-bind:key="f.funId"
                                            v-bind:value="f.funId">
                                            {{ f.funId }} {{ f.funName }}{{ f.isEnable ? '' : ' (停用)' }}
                                        </option>
                                    </select>
                                </td>
                                <td v-on:click.stop>
                                    <select class="form-select form-select-sm" style="min-width:170px;"
                                        v-model="pickFunBack[c.classId]"
                                        v-bind:disabled="isView || !pickIds.includes(c.classId)">
                                        <option value="">（不設定）</option>
                                        <option v-for="f in funList(pickFunBack[c.classId])" v-bind:key="f.funId"
                                            v-bind:value="f.funId">
                                            {{ f.funId }} {{ f.funName }}{{ f.isEnable ? '' : ' (停用)' }}
                                        </option>
                                    </select>
                                </td>
                            </tr>
                        </tbody>
                    </table>
                    </div>
                    <div v-if="formError" class="alert alert-danger mt-2 mb-0 py-2">{{ formError }}</div>
                </div>
                <div class="modal-footer py-2">
                    <span class="small me-auto">
                        <template v-if="pickIds.length === 0">未勾選 = 可用全部分類</template>
                        <template v-else>已選 {{ pickIds.length }} 個</template>
                    </span>
                    <button type="button" class="btn btn-primary btn-sm" v-bind:disabled="busy"
                        v-on:click="saveClasses">確定</button>
                    <button type="button" class="btn btn-light border btn-sm" data-bs-dismiss="modal"
                        v-if="!isView">取消</button>
                </div>
            </div>
        </div>
    </div>
</template>
<!-- the page styles are in css/app.css (shared by all list pages) -->
