<!-- 2026-12-04 16:55 added: 群組權限資料維護 - role group on top, rights of the programs below (SYS_PROGRAM_D) -->
<!-- (from jsERP ZSYSGroupSecurity/List.cshtml + zsysgroupsecurity.js) -->
<!-- Data: props.groupList, groupId, programList from ZSYSGroupSecurityController.List -->
<script setup>
import { ref, computed, watch } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { showModal, hideModal } from '../../modal.js';

const props = defineProps({
    groupList: Array,     // options of the 群組代號 select
    groupId: String,      // the selected group
    programList: Array    // rights of the selected group (from the database)
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '群組權限資料維護');

const selectedGroupId = ref(props.groupId);
const rows = ref([]);       // copy of programList: the checkboxes change this copy, not the props
const error = ref('');
const busy = ref(false);

// Copy modal
const copyModal = ref(null);
const sourceId = ref('');
const formError = ref('');

// Copy the rows from the server (first time, and after every save / group change)
function copyRows() {
    rows.value = props.programList.map(function (row) {
        return Object.assign({}, row);
    });
}
watch(() => props.programList, copyRows, { immediate: true });
watch(() => props.groupId, function (value) {
    selectedGroupId.value = value;
});

// Name of the selected group
function groupDesc() {
    const group = props.groupList.find(function (g) {
        return g.groupId === selectedGroupId.value;
    });
    return group ? group.groupDesc : '';
}

// Groups of the 來源群組 select (all groups except the selected one)
function sourceGroups() {
    return props.groupList.filter(function (g) {
        return g.groupId !== selectedGroupId.value;
    });
}

// The select changed -> load the rights of that group (/ZSYSGroupSecurity/List?groupId=ACC)
function changeGroup() {
    error.value = '';
    router.get('/ZSYSGroupSecurity/List', { groupId: selectedGroupId.value }, {
        preserveState: true,
        preserveScroll: true
    });
}

// ---------- Buttons ----------

// 存檔 (the server shows "權限資料已存檔。" with successMessage)
function save() {
    if (busy.value) {
        return;
    }
    busy.value = true;
    error.value = '';

    router.post('/ZSYSGroupSecurity/Save', {
        groupId: selectedGroupId.value,
        rows: rows.value
    }, {
        preserveScroll: true,
        onError: function (errors) {
            error.value = errors.message;
        },
        onFinish: function () {
            busy.value = false;
        }
    });
}

// 取消 = show the data from the database again (changes are not saved)
function cancel() {
    error.value = '';
    copyRows();
}

function openCopy() {
    sourceId.value = '';
    formError.value = '';
    showModal(copyModal.value);
}

function copy() {
    if (busy.value) {
        return;
    }
    busy.value = true;
    formError.value = '';

    router.post('/ZSYSGroupSecurity/Copy', {
        targetId: selectedGroupId.value,
        sourceId: sourceId.value
    }, {
        preserveScroll: true,
        onSuccess: function () {
            hideModal(copyModal.value);
        },
        onError: function (errors) {
            formError.value = errors.message;
        },
        onFinish: function () {
            busy.value = false;
        }
    });
}
</script>

<template>
    <Head v-bind:title="title" />

    <!-- 2026-12-14 11:30 modified: new layout, same as BASComPay -->
    <!--   blue panel, group select + small buttons on one line, table below -->
    <div class="card data-panel">
        <div class="card-header data-panel-header">{{ title }}</div>

        <div class="card-body p-2">
            <!-- Top: group select + buttons -->
            <div class="d-flex flex-wrap align-items-center gap-2 mb-2">
                <label class="fw-bold small text-nowrap">群組代號</label>
                <select class="form-select form-select-sm" style="width:140px;" v-model="selectedGroupId"
                    v-on:change="changeGroup">
                    <option v-for="g in props.groupList" v-bind:key="g.groupId" v-bind:value="g.groupId">
                        {{ g.groupId }}
                    </option>
                </select>
                <label class="fw-bold small text-nowrap ms-sm-2">群組名稱</label>
                <input type="text" class="form-control form-control-sm bg-body-secondary" style="width:180px;"
                    v-bind:value="groupDesc()" readonly />

                <div class="d-flex flex-wrap gap-1 ms-md-auto">
                    <button type="button" class="btn btn-primary btn-sm" v-on:click="save"
                        v-bind:disabled="busy || !selectedGroupId">
                        <i class="bi bi-save"></i> 存檔
                    </button>
                    <button type="button" class="btn btn-light border btn-sm" v-on:click="cancel"
                        v-bind:disabled="busy || !selectedGroupId">
                        <i class="bi bi-arrow-counterclockwise"></i> 取消
                    </button>
                    <button type="button" class="btn btn-primary btn-sm" v-on:click="openCopy"
                        v-bind:disabled="busy || !selectedGroupId">
                        <i class="bi bi-files"></i> 複製群組程式
                    </button>
                </div>
            </div>

            <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

            <!-- Rights of the programs -->
            <div class="table-responsive">
                <table class="table table-sm table-bordered table-hover align-middle mb-0 data-table">
                    <thead class="table-light text-center">
                        <tr>
                            <th class="text-nowrap">程式代號</th>
                            <th class="text-nowrap">程式名稱</th>
                            <th class="text-nowrap">檢視</th>
                            <th class="text-nowrap">新增</th>
                            <th class="text-nowrap">修改</th>
                            <th class="text-nowrap">刪除</th>
                            <th class="text-nowrap">列印</th>
                            <th class="text-nowrap">簽核</th>
                            <th class="text-nowrap" style="min-width: 180px;">備註</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-if="rows.length === 0">
                            <td colspan="9" class="text-center text-muted">此群組目前沒有權限資料。</td>
                        </tr>
                        <!-- grey bold row = master menu (檢視 off hides all its programs in the menu) -->
                        <tr v-for="item in rows" v-bind:key="item.rowId"
                            v-bind:class="{ 'table-secondary fw-bold': item.isMaster === 1 }">
                            <td class="text-nowrap">{{ item.formId }}</td>
                            <td class="text-nowrap">
                                <span v-bind:class="{ 'ps-3': item.isMaster === 0 }">{{ item.formCaption }}</span>
                            </td>
                            <!-- checkbox: checked = 1, not checked = 0 -->
                            <!-- master row: only 檢視 and 備註 can be edited -->
                            <td class="text-center">
                                <input type="checkbox" class="form-check-input" v-model="item.isView" v-bind:true-value="1" v-bind:false-value="0" />
                            </td>
                            <td class="text-center">
                                <input type="checkbox" class="form-check-input" v-model="item.isAdd" v-bind:true-value="1" v-bind:false-value="0"
                                       v-bind:disabled="item.isMaster === 1" />
                            </td>
                            <td class="text-center">
                                <input type="checkbox" class="form-check-input" v-model="item.isEdit" v-bind:true-value="1" v-bind:false-value="0"
                                       v-bind:disabled="item.isMaster === 1" />
                            </td>
                            <td class="text-center">
                                <input type="checkbox" class="form-check-input" v-model="item.isDelete" v-bind:true-value="1" v-bind:false-value="0"
                                       v-bind:disabled="item.isMaster === 1" />
                            </td>
                            <td class="text-center">
                                <input type="checkbox" class="form-check-input" v-model="item.isPrint" v-bind:true-value="1" v-bind:false-value="0"
                                       v-bind:disabled="item.isMaster === 1" />
                            </td>
                            <td class="text-center">
                                <input type="checkbox" class="form-check-input" v-model="item.isSign" v-bind:true-value="1" v-bind:false-value="0"
                                       v-bind:disabled="item.isMaster === 1" />
                            </td>
                            <td>
                                <input type="text" class="form-control form-control-sm" v-model="item.remark" maxlength="30" />
                            </td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </div>
    </div>
    <!-- 2026-12-14 11:30 end of the blue panel -->

    <!-- ==================== Modal: copy the rights of another group ==================== -->
    <!-- 2026-12-14 11:30 modified: blue title, labels on the left, 確定 / 取消 -->
    <div class="modal fade" ref="copyModal" tabindex="-1">
        <div class="modal-dialog">
            <div class="modal-content">
                <form v-on:submit.prevent="copy">
                    <div class="modal-header data-panel-header">
                        <h5 class="modal-title">複製群組程式</h5>
                        <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body">
                        <div class="row g-2 data-form">
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">群組代號</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm"
                                        v-bind:value="selectedGroupId" readonly />
                                </div>
                            </div>
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">群組名稱</label>
                                <div class="col-12 col-sm-8">
                                    <input type="text" class="form-control form-control-sm" v-bind:value="groupDesc()"
                                        readonly />
                                </div>
                            </div>
                            <div class="col-12 d-flex flex-wrap align-items-center">
                                <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*來源群組</label>
                                <!-- all groups except the current one -->
                                <div class="col-12 col-sm-8">
                                    <select class="form-select form-select-sm" v-model="sourceId" required>
                                        <option value="">請選擇來源群組</option>
                                        <option v-for="g in sourceGroups()" v-bind:key="g.groupId"
                                            v-bind:value="g.groupId">
                                            {{ g.groupId }} - {{ g.groupDesc }}
                                        </option>
                                    </select>
                                </div>
                            </div>
                        </div>
                        <div class="alert alert-warning mt-3 mb-0 py-2 small">
                            確認複製後，目前群組的權限會被來源群組的權限覆蓋（尚未存檔的修改也會消失）。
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
