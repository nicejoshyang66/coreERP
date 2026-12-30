<!-- 2026-12-04 16:40 added: 系統程式資料維護 - detail page of one master (from jsERP ZSYSProgram/ListDet.cshtml + zsysprogram-det.js) -->
<!-- Data: props.parentId, props.master (null = not found), props.detailList from ZSYSProgramController.ListDet -->
<script setup>
import { ref, computed } from 'vue';
import { Head, Link, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';
import { confirmBox } from '../../confirm.js';   // 2026-12-14 14:00 added: yellow confirm box

const props = defineProps({
    parentId: String,
    master: Object,
    detailList: Array
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '系統程式資料維護');

const error = ref('');

// create / edit form
const formModal = ref(null);     // the modal <div>
const isNew = ref(true);         // true = create, false = edit
const formTitle = ref('');
const form = ref({});
const formError = ref('');
const busy = ref(false);

// Open an empty form. Parent = master FORM_ID (filled in automatically)
function openCreate() {
    isNew.value = true;
    formTitle.value = '子選單 - 新增';   // 2026-12-14 11:30 modified
    formError.value = '';

    form.value = {
        rowId: 0,
        formId: '',
        formCaption: '',
        parentId: props.master.formId,
        sortNo: '',
        controllerName: '',
        actionName: '',
        routeName: '',
        isEnabled: 1,
        remark: ''
    };
    showModal(formModal.value);
}

// Open the form with one row
function openEdit(item) {
    isNew.value = false;
    formTitle.value = '子選單 - 修改';   // 2026-12-14 11:30 modified
    formError.value = '';

    // Copy the row, so the table does not change before saving
    form.value = {
        rowId: item.rowId,
        formId: item.formId,
        formCaption: item.formCaption,
        parentId: props.master.formId,
        sortNo: item.sortNo,
        controllerName: item.controllerName,
        actionName: item.actionName,
        routeName: item.routeName,
        isEnabled: item.isEnabled,
        remark: item.remark
    };
    showModal(formModal.value);
}

// Save (create or edit). The server goes back to this page with the new detailList.
function saveForm() {
    if (busy.value) {
        return;
    }
    busy.value = true;
    formError.value = '';

    let url = '/ZSYSProgram/Update';
    if (isNew.value) {
        url = '/ZSYSProgram/Create';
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

// Delete one detail row
// 2026-12-14 14:00 modified: async + confirmBox (yellow box) instead of confirm()
async function deleteRow(item) {
    const ok = await confirmBox('確定要刪除 ' + item.formId + ' ' + item.formCaption + ' ？');
    if (!ok) {
        return;
    }

    error.value = '';
    router.post('/ZSYSProgram/Delete?rowId=' + item.rowId, {}, {
        preserveScroll: true,
        onError: function (errors) {
            error.value = errors.message;
        }
    });
}
</script>

<template>
    <Head v-bind:title="title" />

    <!-- 2026-12-14 11:30 modified: new layout, same as BASComPay -->
    <!--   blue panel: master data (read only) on top, detail table below -->
    <div class="card data-panel">
        <div class="card-header data-panel-header">
            {{ title }}<span v-if="props.master"> - 子選單：{{ props.master.formId }} {{ props.master.formCaption }}</span>
        </div>

        <div class="card-body p-2">
            <div v-if="!props.master" class="alert alert-danger py-2">找不到主選單 {{ props.parentId }}。</div>
            <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

            <!-- Master data (read only) -->
            <div class="table-responsive mb-2" v-if="props.master">
                <table class="table table-sm table-bordered mb-0 data-table">
                    <tbody>
                        <tr>
                            <th class="text-nowrap table-light">代號</th>
                            <td>{{ props.master.formId }}</td>
                            <th class="text-nowrap table-light">名稱</th>
                            <td>{{ props.master.formCaption }}</td>
                            <th class="text-nowrap table-light">排序</th>
                            <td>{{ props.master.sortNo }}</td>
                            <th class="text-nowrap table-light">啟用</th>
                            <td>
                                <input type="checkbox" class="form-check-input"
                                    v-bind:checked="props.master.isEnabled === 1" disabled />
                            </td>
                        </tr>
                        <tr>
                            <th class="text-nowrap table-light">備註</th>
                            <td colspan="7">{{ props.master.remark }}</td>
                        </tr>
                    </tbody>
                </table>
            </div>

            <!-- buttons -->
            <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                <button type="button" class="btn btn-primary btn-sm" v-if="props.master" v-on:click="openCreate">
                    <i class="bi bi-plus-lg"></i> 新增
                </button>
                <Link href="/ZSYSProgram/List" class="btn btn-light border btn-sm">
                    <i class="bi bi-arrow-left"></i> 回主選單
                </Link>
            </div>

            <div class="table-responsive">
                <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                    <thead class="table-light">
                        <tr>
                            <th class="col-actions"></th>
                            <th class="text-center">啟用</th>
                            <th>代號</th>
                            <th>名稱</th>
                            <th>排序</th>
                            <th>Controller</th>
                            <th>Action</th>
                            <th>Route</th>
                            <th>備註</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-if="props.detailList.length === 0">
                            <td colspan="9" class="text-muted">沒有資料。</td>
                        </tr>
                        <tr v-for="item in props.detailList" v-bind:key="item.rowId">
                            <td class="col-actions">
                                <button type="button" class="btn-icon text-primary" title="修改"
                                    v-on:click="openEdit(item)">
                                    <i class="bi bi-pencil-fill"></i>
                                </button>
                                <button type="button" class="btn-icon text-primary" title="刪除"
                                    v-on:click="deleteRow(item)">
                                    <i class="bi bi-x-lg"></i>
                                </button>
                            </td>
                            <td class="text-center">
                                <input type="checkbox" class="form-check-input" v-bind:checked="item.isEnabled === 1"
                                    disabled />
                            </td>
                            <td>{{ item.formId }}</td>
                            <td>{{ item.formCaption }}</td>
                            <td>{{ item.sortNo }}</td>
                            <td>{{ item.controllerName }}</td>
                            <td>{{ item.actionName }}</td>
                            <td>{{ item.routeName }}</td>
                            <td>{{ item.remark }}</td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </div>
    </div>

    <!-- Create / edit detail form (Bootstrap modal) -->
    <!-- 2026-12-14 11:30 modified: blue title, labels on the left, 確定 / 取消 -->
    <div class="modal fade" ref="formModal" tabindex="-1">
        <div class="modal-dialog modal-lg modal-dialog-scrollable">
            <div class="modal-content">
                <form v-on:submit.prevent="saveForm" class="d-flex flex-column overflow-hidden">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">{{ formTitle }}</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>

                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <!-- Parent = master FORM_ID, filled in automatically -->
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">主選單</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" readonly
                                        v-bind:value="form.parentId + ' ' + (props.master ? props.master.formCaption : '')" />
                                </div>
                            </div>
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">排序</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="form.sortNo"
                                        maxlength="10" />
                                </div>
                            </div>
                            <!-- FORM_ID can not change after create (SYS_PROGRAM_D uses it) -->
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*代號</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="form.formId"
                                        maxlength="30" v-bind:readonly="!isNew" required />
                                </div>
                            </div>
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*名稱</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="form.formCaption"
                                        maxlength="100" required />
                                </div>
                            </div>
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">Controller</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm"
                                        v-model="form.controllerName" maxlength="100" />
                                </div>
                            </div>
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">Action</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="form.actionName"
                                        maxlength="100" />
                                </div>
                            </div>
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">Route</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-model="form.routeName"
                                        maxlength="120" />
                                </div>
                            </div>
                            <div class="col-12 col-md-6 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">啟用</label>
                                <div class="col-12 col-sm-8">
                                    <input type="checkbox" class="form-check-input" v-model="form.isEnabled"
                                        v-bind:true-value="1" v-bind:false-value="0" />
                                </div>
                            </div>
                            <div class="col-12 d-flex flex-wrap">
                                <label class="col-12 col-sm-4 col-md-2 col-form-label text-sm-end pe-sm-3">備註</label>
                                <div class="col-12 col-sm-8 col-md-10">
                                    <textarea class="form-control form-control-sm" rows="2" v-model="form.remark"
                                        maxlength="500"></textarea>
                                </div>
                            </div>
                        </div>

                        <div v-if="formError" class="alert alert-danger mt-3 mb-0 py-2">{{ formError }}</div>
                    </div>

                    <div class="modal-footer py-2">
                        <button type="submit" class="btn btn-primary btn-sm" v-bind:disabled="busy">
                            <span v-if="busy" class="spinner-border spinner-border-sm me-1"></span>
                            確定
                        </button>
                        <button type="button" class="btn btn-light border btn-sm" data-bs-dismiss="modal">取消</button>
                    </div>
                </form>
            </div>
        </div>
    </div>
</template>
