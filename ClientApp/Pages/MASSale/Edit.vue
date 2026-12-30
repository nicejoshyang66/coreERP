<!-- 2026-12-22 17:00 added: 出貨申請 one document (master / detail) - same as MASPurchase/Edit.vue -->
<!-- Data from MASSaleController.Edit: viewOnly, head, items, opinions, customers, objects -->
<!--   head.dno = ''  -> new document (POST /MASSale/Create) -->
<!--   head.dno <> '' -> change      (POST /MASSale/Update) -->
<!--   head.class: 1 = 出貨, 0 = 退貨 (money is always positive, also for 退貨) -->
<!-- Read only when: view=1, already sent (head.isFlow), or no 新增 / 修改 right -->
<!-- Money: 小計 = sum of (數量 x 單價), 稅額 = 5% of (小計 - 折扣), 總計 = 小計 - 折扣 + 稅額 -->
<!--   (the server calculates it again when saving) -->
<!-- 單位 comes from _O_OBJECT (only shown, not saved) -->
<!-- 2026-12-24 18:30 modified: 物件分類 on the head (classes from 表單物件分類設定), items use only its objects -->
<!--   (head.class = 出貨 / 退貨, head.classId = 物件分類: two different fields) -->
<script setup>
import { ref, computed, watch } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { confirmBox } from '../../confirm.js';
import FlowBadge from '../../Components/FlowBadge.vue';
import FlowOpinions from '../../Components/FlowOpinions.vue';

const props = defineProps({
    viewOnly: Boolean,
    head: Object,
    items: Array,
    opinions: Array,
    customers: Array,
    classes: Array,   // 2026-12-24 18:30 added: [{ classId, className, isStop }], classes set for MASP002 (表單物件分類設定)
    objects: Array    // 2026-12-24 18:30 modified: [{ classId, objectId, objectName, unit, unitName }], one row per object + class
});

const page = usePage();
const rights = computed(() => page.props.rights);

const formError = ref('');
const busy = ref(false);

// the form = a copy of head + items (the props do not change before saving)
const form = ref({ head: {}, items: [] });

function loadForm() {
    form.value = {
        head: Object.assign({}, props.head),
        items: props.items.map(function (item) {
            return Object.assign({}, item);
        })
    };
    // 2026-12-24 18:30 added: null -> '' so the dropdown shows -- 請選擇 --
    form.value.head.classId = form.value.head.classId || '';
    oldClassId.value = form.value.head.classId;

    // new document: start with one empty row
    if (form.value.items.length === 0 && !readOnly.value) {
        addItem();
    }
}

// 2026-12-24 18:30 added: 物件分類 before the change (to go back when the user says 取消)
const oldClassId = ref('');

const isNew = computed(() => !props.head.dno);

// can not change: view mode, sent, or no right
const readOnly = computed(() => {
    if (props.viewOnly || props.head.isFlow) {
        return true;
    }
    if (isNew.value) {
        return !rights.value.canAdd;
    }
    return !rights.value.canEdit;
});

// 出貨 / 退貨 of the form
const className = computed(() => form.value.head.class === 0 ? '退貨' : '出貨');

// e.g. 出貨申請 - 修改 2026120001
const title = computed(() => {
    const name = page.props.pageTitle || '出貨申請';
    if (isNew.value) {
        return name + ' - 新增';
    }
    let mode = readOnly.value ? '檢視' : '修改';
    return name + ' - ' + mode + ' ' + props.head.dno;
});

// after a save Inertia sends new props -> load the form again
watch(() => [props.head, props.items], loadForm);
loadForm();

// ---------- items ----------

function addItem() {
    form.value.items.push({ objectId: '', objectName: '', unit: '', unitName: '', num: 1, price: 0, remark: '' });
}

// 2026-12-24 18:30 added: objects of the 物件分類 of the head (for the 物件 dropdown), same as 採購申請
const classObjects = computed(() => {
    return props.objects.filter(o => o.classId === form.value.head.classId);
});

// is this object in the class
function inClass(classId, objectId) {
    const found = props.objects.find(o => o.classId === classId && o.objectId === objectId);
    return found !== undefined;
}

// 2026-12-24 18:30 added: the 物件分類 of the head changed
//   items whose object is not in the new class are cleared (ask first)
async function changeHeadClass() {
    const newClassId = form.value.head.classId;

    const lostItems = form.value.items.filter(item => item.objectId && !inClass(newClassId, item.objectId));
    if (lostItems.length > 0) {
        const ok = await confirmBox('更換物件分類後，有 ' + lostItems.length + ' 筆明細的物件不屬於新分類，會被清除。\n'
            + '確定要更換嗎？', '確認更換分類');
        if (!ok) {
            form.value.head.classId = oldClassId.value;   // back to the old class
            return;
        }
        for (const item of lostItems) {
            item.objectId = '';
            item.objectName = '';
            item.unit = '';
            item.unitName = '';
        }
    }
    oldClassId.value = newClassId;
}

function removeItem(index) {
    form.value.items.splice(index, 1);
}

// choose an object -> show its unit (unit is not saved in B_SALE_ITEM)
function changeObject(item) {
    const found = classObjects.value.find(o => o.objectId === item.objectId);   // 2026-12-24 18:30 modified: objects of the head class
    if (found) {
        item.unit = found.unit;
        item.unitName = found.unitName;
        item.objectName = found.objectName;
    }
}

// 數量 x 單價 (round to integer)
function rowSubtotal(item) {
    return Math.round((Number(item.num) || 0) * (Number(item.price) || 0));
}

// ---------- head ----------

// choose a customer -> take its contact
function changeCustomer() {
    const found = props.customers.find(c => c.debitId === form.value.head.debitId);
    if (found) {
        form.value.head.contact = found.contact;
    }
}

const total = computed(() => {
    let sum = 0;
    for (const item of form.value.items) {
        sum += rowSubtotal(item);
    }
    return sum;
});

const tax = computed(() => Math.round((total.value - (Number(form.value.head.discount) || 0)) * 0.05));

const amount = computed(() => total.value - (Number(form.value.head.discount) || 0) + tax.value);

// current level of the flow (only while 簽核中)
const currentLevel = computed(() => {
    if (props.head.isFlow && !props.head.flowEnd) {
        return props.head.numberAgree + 1;
    }
    return 0;
});

// ---------- save ----------

function saveForm() {
    if (readOnly.value || busy.value) {
        return;
    }
    busy.value = true;
    formError.value = '';

    let url = '/MASSale/Update';
    if (isNew.value) {
        url = '/MASSale/Create';
    }

    router.post(url, form.value, {
        preserveState: true,
        preserveScroll: true,
        onError: function (errors) {
            formError.value = errors.message;
        },
        onFinish: function () {
            busy.value = false;
        }
    });
}

// ---------- 送簽 ----------

async function sendForm() {
    const ok = await confirmBox(className.value + '單 ' + props.head.dno + '，總計 ' + props.head.amount.toLocaleString() + ' 元。\n'
        + '送簽後不能修改、刪除或抽回。\n(畫面上未儲存的修改不會送出)', '確認送簽');
    if (!ok) {
        return;
    }
    formError.value = '';
    router.post('/MASSale/Send?dno=' + encodeURIComponent(props.head.dno), {}, {
        preserveState: true,
        preserveScroll: true,
        onError: function (errors) {
            formError.value = errors.message;
        }
    });
}

function backToList() {
    router.get('/MASSale/List');
}
</script>

<template>

    <Head v-bind:title="title" />

    <div class="card data-panel">
        <div class="card-header data-panel-header d-flex align-items-center">
            <span>{{ title }}</span>
            <span v-if="!isNew" class="ms-2"><FlowBadge v-bind:row="props.head" /></span>
        </div>

        <div class="card-body p-2">
            <form v-on:submit.prevent="saveForm">
                <!-- buttons -->
                <div class="d-flex flex-wrap align-items-center gap-1 mb-2">
                    <button v-if="!readOnly" type="submit" class="btn btn-primary btn-sm" v-bind:disabled="busy">
                        <i class="bi bi-floppy"></i> 儲存
                    </button>
                    <!-- 送簽: saved, not sent, 修改 right -->
                    <button v-if="!isNew && !props.head.isFlow && !props.viewOnly" type="button" class="btn btn-sm"
                        v-bind:class="rights.canEdit ? 'btn-success' : 'btn-noright'" v-bind:disabled="!rights.canEdit"
                        v-bind:title="rights.canEdit ? '' : '無修改權限'" v-on:click="sendForm">
                        <i class="bi" v-bind:class="rights.canEdit ? 'bi-send-fill' : 'bi-lock-fill'"></i> 送簽
                    </button>
                    <button type="button" class="btn btn-light border btn-sm" v-on:click="backToList">
                        <i class="bi bi-arrow-left"></i> 回列表
                    </button>
                    <span v-if="props.head.isFlow" class="small text-muted ms-2">已送簽的單據不能修改。</span>
                </div>

                <div v-if="formError" class="alert alert-danger py-2">{{ formError }}</div>

                <!-- ==================== 單頭 ==================== -->
                <fieldset v-bind:disabled="readOnly">
                    <div class="row g-2 data-form mb-2">
                        <!-- 單號 (auto) -->
                        <div class="col-12 col-md-6 col-xl-4 d-flex flex-wrap align-items-center">
                            <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">單號</label>
                            <div class="col-12 col-sm-8">
                                <input type="text" class="form-control form-control-sm" readonly
                                    v-bind:value="form.head.dno || '(存檔後自動編號)'" />
                            </div>
                        </div>
                        <!-- 單據日期 -->
                        <div class="col-12 col-md-6 col-xl-4 d-flex flex-wrap align-items-center">
                            <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*單據日期</label>
                            <div class="col-12 col-sm-8">
                                <input type="date" class="form-control form-control-sm" v-model="form.head.dnoDate"
                                    required />
                            </div>
                        </div>
                        <!-- 類別: 1 = 出貨, 0 = 退貨 -->
                        <div class="col-12 col-md-6 col-xl-4 d-flex flex-wrap align-items-center">
                            <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*類別</label>
                            <div class="col-12 col-sm-8">
                                <div class="form-check form-check-inline">
                                    <input type="radio" class="form-check-input" id="rdoShip"
                                        v-model.number="form.head.class" v-bind:value="1" />
                                    <label class="form-check-label" for="rdoShip">出貨</label>
                                </div>
                                <div class="form-check form-check-inline">
                                    <input type="radio" class="form-check-input" id="rdoReturn"
                                        v-model.number="form.head.class" v-bind:value="0" />
                                    <label class="form-check-label text-danger fw-bold" for="rdoReturn">退貨</label>
                                </div>
                            </div>
                        </div>
                        <!-- 2026-12-24 18:30 added: 物件分類 (one document = one class, the items use only its objects) -->
                        <div class="col-12 col-md-6 col-xl-4 d-flex flex-wrap align-items-center">
                            <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*物件分類</label>
                            <div class="col-12 col-sm-8">
                                <select class="form-select form-select-sm" v-model="form.head.classId"
                                    v-on:change="changeHeadClass" required>
                                    <option value="">-- 請選擇 --</option>
                                    <option v-for="c in props.classes" v-bind:key="c.classId" v-bind:value="c.classId">
                                        {{ c.classId }} {{ c.className }}
                                        <!-- an old document may keep a stopped class -->
                                        <template v-if="c.isStop">(停用)</template>
                                    </option>
                                </select>
                            </div>
                        </div>
                        <!-- 客戶 -->
                        <div class="col-12 col-md-6 col-xl-4 d-flex flex-wrap align-items-center">
                            <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3 text-danger">*客戶</label>
                            <div class="col-12 col-sm-8">
                                <select class="form-select form-select-sm" v-model="form.head.debitId"
                                    v-on:change="changeCustomer" required>
                                    <option value="">-- 請選擇 --</option>
                                    <option v-for="c in props.customers" v-bind:key="c.debitId" v-bind:value="c.debitId">
                                        {{ c.debitId }} {{ c.debitNick }}
                                    </option>
                                </select>
                            </div>
                        </div>
                        <!-- 聯絡人 -->
                        <div class="col-12 col-md-6 col-xl-4 d-flex flex-wrap align-items-center">
                            <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">聯絡人</label>
                            <div class="col-12 col-sm-8">
                                <input type="text" class="form-control form-control-sm" v-model="form.head.contact"
                                    maxlength="20" />
                            </div>
                        </div>
                        <!-- 業務人員 (login user, read only) -->
                        <div class="col-12 col-md-6 col-xl-4 d-flex flex-wrap align-items-center">
                            <label class="col-12 col-sm-4 col-form-label text-sm-end pe-sm-3">業務人員</label>
                            <div class="col-12 col-sm-8">
                                <input type="text" class="form-control form-control-sm" readonly
                                    v-bind:value="form.head.staffName || form.head.staffId" />
                            </div>
                        </div>
                        <!-- 備註 -->
                        <div class="col-12 d-flex flex-wrap align-items-center">
                            <label class="col-12 col-sm-4 col-md-2 col-xl-1 col-form-label text-sm-end pe-sm-3">備註</label>
                            <div class="col-12 col-sm-8 col-md-10 col-xl-11">
                                <input type="text" class="form-control form-control-sm" v-model="form.head.remark" />
                            </div>
                        </div>
                    </div>

                    <!-- ==================== 單身 ==================== -->
                    <div class="table-responsive">
                        <table class="table table-sm table-bordered align-middle mb-1 data-table">
                            <thead class="table-light">
                                <tr>
                                    <th class="text-center" style="width:40px;">#</th>
                                    <th style="min-width:220px;">物件</th>
                                    <th class="text-nowrap" style="width:90px;">單位</th>
                                    <th class="text-nowrap" style="width:100px;">數量</th>
                                    <th class="text-nowrap" style="width:120px;">單價</th>
                                    <th class="text-nowrap text-end" style="width:110px;">小計</th>
                                    <th class="d-none d-lg-table-cell">備註</th>
                                    <th v-if="!readOnly" style="width:40px;"></th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr v-if="form.items.length === 0">
                                    <td colspan="8" class="text-muted">沒有明細。</td>
                                </tr>
                                <tr v-for="(item, index) in form.items" v-bind:key="index">
                                    <td class="text-center">{{ index + 1 }}</td>
                                    <td>
                                        <!-- 2026-12-24 18:30 modified: only objects of the head 物件分類 -->
                                        <select class="form-select form-select-sm" v-model="item.objectId"
                                            v-on:change="changeObject(item)" v-bind:disabled="!form.head.classId" required>
                                            <option value="">{{ form.head.classId ? '-- 請選擇 --' : '-- 請先選物件分類 --' }}</option>
                                            <option v-for="o in classObjects" v-bind:key="o.objectId"
                                                v-bind:value="o.objectId">
                                                {{ o.objectId }} {{ o.objectName }}
                                            </option>
                                        </select>
                                    </td>
                                    <!-- from _O_OBJECT (not saved) -->
                                    <td class="text-nowrap">{{ item.unit }} {{ item.unitName }}</td>
                                    <td>
                                        <input type="number" class="form-control form-control-sm text-end"
                                            v-model.number="item.num" min="0.01" step="any" required />
                                    </td>
                                    <td>
                                        <input type="number" class="form-control form-control-sm text-end"
                                            v-model.number="item.price" min="0" step="any" required />
                                    </td>
                                    <td class="text-end">{{ rowSubtotal(item).toLocaleString() }}</td>
                                    <td class="d-none d-lg-table-cell">
                                        <input type="text" class="form-control form-control-sm" v-model="item.remark" />
                                    </td>
                                    <td v-if="!readOnly" class="text-center">
                                        <button type="button" class="btn-icon text-danger" title="刪除此列"
                                            v-on:click="removeItem(index)">
                                            <i class="bi bi-x-lg"></i>
                                        </button>
                                    </td>
                                </tr>
                            </tbody>
                        </table>
                    </div>
                    <button v-if="!readOnly" type="button" class="btn btn-outline-primary btn-sm mb-2"
                        v-on:click="addItem">
                        <i class="bi bi-plus-lg"></i> 新增明細
                    </button>

                    <!-- ==================== money (always positive, 退貨 too) ==================== -->
                    <div class="row g-2 data-form justify-content-end">
                        <div class="col-12 col-sm-6 col-lg-3 d-flex align-items-center">
                            <label class="col-4 col-form-label text-end pe-2">小計</label>
                            <div class="col-8">
                                <input type="text" class="form-control form-control-sm text-end" readonly
                                    v-bind:value="total.toLocaleString()" />
                            </div>
                        </div>
                        <div class="col-12 col-sm-6 col-lg-3 d-flex align-items-center">
                            <label class="col-4 col-form-label text-end pe-2">折扣</label>
                            <div class="col-8">
                                <input type="number" class="form-control form-control-sm text-end"
                                    v-model.number="form.head.discount" min="0" />
                            </div>
                        </div>
                        <div class="col-12 col-sm-6 col-lg-3 d-flex align-items-center">
                            <label class="col-4 col-form-label text-end pe-2">稅額 5%</label>
                            <div class="col-8">
                                <input type="text" class="form-control form-control-sm text-end" readonly
                                    v-bind:value="tax.toLocaleString()" />
                            </div>
                        </div>
                        <div class="col-12 col-sm-6 col-lg-3 d-flex align-items-center">
                            <label class="col-4 col-form-label text-end pe-2"
                                v-bind:class="form.head.class === 0 ? 'text-danger' : 'text-primary'">{{ className }}總計</label>
                            <div class="col-8">
                                <input type="text" class="form-control form-control-sm text-end fw-bold" readonly
                                    v-bind:value="amount.toLocaleString()" />
                            </div>
                        </div>
                    </div>
                </fieldset>
            </form>
        </div>
    </div>

    <!-- ==================== 簽核紀錄 (only after 送簽) ==================== -->
    <div v-if="props.opinions.length > 0" class="card data-panel mt-3">
        <div class="card-header data-panel-header">簽核紀錄</div>
        <div class="card-body p-2">
            <FlowOpinions v-bind:opinions="props.opinions" v-bind:current-level="currentLevel" />
        </div>
    </div>
</template>
