<!-- 2026-12-18 16:45 added: 簽核 one document -->
<!-- 2026-12-22 17:00 modified: any program (head.formCaption = 採購申請 / 出貨申請 ...), -->
<!--   head.debitLabel = 供應商 / 客戶, head.className = 出貨 / 退貨 (null = no class) -->
<!-- Data from MASFlowSignController.Sign: ident, head, items, opinions, canSign -->
<!-- canSign = the current level is one of the login user's roles -> show 同意 / 不同意 -->
<!--   不同意 = the document ends and is 作廢 (the applicant makes a new one) -->
<script setup>
import { ref, computed } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';
import { confirmBox } from '../../confirm.js';
import FlowBadge from '../../Components/FlowBadge.vue';
import FlowOpinions from '../../Components/FlowOpinions.vue';

const props = defineProps({
    ident: String,
    head: Object,
    items: Array,
    opinions: Array,
    canSign: Boolean
});

const page = usePage();
const rights = computed(() => page.props.rights);   // canSign = 簽核 right of FLOW001
const title = computed(() => '簽核 - ' + (props.head.formCaption || props.ident) + ' ' + props.head.dno);   // 2026-12-22 17:00 modified

const instructions = ref('');   // 簽核意見
const error = ref('');
const busy = ref(false);

const currentLevel = computed(() => {
    if (props.head.isFlow && !props.head.flowEnd) {
        return props.head.numberAgree + 1;
    }
    return 0;
});

// agree = true 同意 / false 不同意
async function sign(agree) {
    if (busy.value) {
        return;
    }
    error.value = '';

    if (!agree && instructions.value.trim() === '') {
        error.value = '不同意時請輸入簽核意見。';
        return;
    }

    // 2026-12-22 17:00 modified: 採購單 -> the program name
    const docName = (props.head.formCaption || props.ident) + ' ' + props.head.dno;
    let text = '確定「同意」' + docName + ' ？';
    if (!agree) {
        text = '確定「不同意」' + docName + ' ？\n不同意後此單據直接結案作廢。';
    }
    const ok = await confirmBox(text, '確認簽核');
    if (!ok) {
        return;
    }

    busy.value = true;
    router.post('/MASFlowSign/Sign', {
        ident: props.ident,
        dno: props.head.dno,
        agree: agree,
        instructions: instructions.value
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

function backToList() {
    router.get('/MASFlowSign/List');
}
</script>

<template>

    <Head v-bind:title="title" />

    <div class="card data-panel">
        <div class="card-header data-panel-header d-flex align-items-center">
            <span>{{ title }}</span>
            <span class="ms-2"><FlowBadge v-bind:row="props.head" /></span>
        </div>

        <div class="card-body p-2">
            <div class="mb-2">
                <button type="button" class="btn btn-light border btn-sm" v-on:click="backToList">
                    <i class="bi bi-arrow-left"></i> 回待簽清單
                </button>
            </div>

            <!-- ==================== 單頭 (read only) ==================== -->
            <div class="row g-2 small mb-2">
                <div class="col-6 col-md-4 col-xl-2"><span class="fw-bold">單號：</span>{{ props.head.dno }}</div>
                <div class="col-6 col-md-4 col-xl-2"><span class="fw-bold">日期：</span>{{ props.head.dnoDate }}</div>
                <div class="col-6 col-md-4 col-xl-2"><span class="fw-bold">申請人：</span>{{ props.head.staffName || props.head.staffId }}</div>
                <!-- 2026-12-22 17:00 modified: 類別 (only when the program has one), 供應商 -> debitLabel -->
                <div class="col-6 col-md-4 col-xl-2" v-if="props.head.className">
                    <span class="fw-bold">類別：</span>
                    <span v-bind:class="props.head.className === '退貨' ? 'text-danger fw-bold' : ''">{{ props.head.className }}</span>
                </div>
                <div class="col-6 col-md-4 col-xl-3"><span class="fw-bold">{{ props.head.debitLabel || '對象' }}：</span>{{ props.head.debitId }} {{ props.head.debitNick }}</div>
                <div class="col-6 col-md-4 col-xl-3"><span class="fw-bold">聯絡人：</span>{{ props.head.contact }}</div>
                <div class="col-12" v-if="props.head.remark"><span class="fw-bold">備註：</span>{{ props.head.remark }}</div>
            </div>

            <!-- ==================== 單身 ==================== -->
            <div class="table-responsive">
                <table class="table table-sm table-bordered align-middle mb-1 data-table">
                    <thead class="table-light">
                        <tr>
                            <th class="text-center" style="width:40px;">#</th>
                            <th>物件</th>
                            <th class="text-nowrap">單位</th>
                            <th class="text-nowrap text-end">數量</th>
                            <th class="text-nowrap text-end">單價</th>
                            <th class="text-nowrap text-end">小計</th>
                            <th class="d-none d-lg-table-cell">備註</th>
                        </tr>
                    </thead>
                    <tbody>
                        <!-- 2026-12-22 09:36 modified: item.item -> item.seq -->
                        <tr v-for="item in props.items" v-bind:key="item.seq">
                            <td class="text-center">{{ item.seq }}</td>
                            <td>{{ item.objectId }} {{ item.objectName }}</td>
                            <td class="text-nowrap">{{ item.unit }} {{ item.unitName }}</td> <!-- 2026-12-22 16:10 modified: from _O_OBJECT -->

                            <td class="text-end">{{ item.num.toLocaleString() }}</td>
                            <td class="text-end">{{ item.price.toLocaleString() }}</td>
                            <td class="text-end">{{ item.subtotal.toLocaleString() }}</td>
                            <td class="d-none d-lg-table-cell">{{ item.remark }}</td>
                        </tr>
                    </tbody>
                </table>
            </div>

            <!-- money -->
            <div class="text-end small">
                小計 {{ props.head.total.toLocaleString() }}
                <span class="mx-2">折扣 {{ props.head.discount.toLocaleString() }}</span>
                稅額 {{ props.head.tax.toLocaleString() }}
                <span class="ms-2 fs-6 fw-bold text-primary">總計 {{ props.head.amount.toLocaleString() }}</span>
            </div>
        </div>
    </div>

    <!-- ==================== 簽核紀錄 ==================== -->
    <div class="card data-panel mt-3">
        <div class="card-header data-panel-header">簽核紀錄</div>
        <div class="card-body p-2">
            <FlowOpinions v-bind:opinions="props.opinions" v-bind:current-level="currentLevel" />
        </div>
    </div>

    <!-- ==================== 簽核 (only when it is my turn) ==================== -->
    <div v-if="props.canSign" class="card data-panel mt-3">
        <div class="card-header data-panel-header">我的簽核 - 第 {{ currentLevel }} 關</div>
        <div class="card-body p-2">
            <label class="form-label fw-bold small">簽核意見 <span class="text-muted fw-normal">(不同意時必填)</span></label>
            <textarea class="form-control form-control-sm mb-2" rows="3" v-model="instructions"
                maxlength="500"></textarea>

            <div v-if="error" class="alert alert-danger py-2">{{ error }}</div>

            <!-- no 簽核 right -> gray + lock -->
            <div class="d-flex gap-1">
                <button type="button" class="btn btn-sm" v-bind:disabled="busy || !rights.canSign"
                    v-bind:class="rights.canSign ? 'btn-success' : 'btn-noright'"
                    v-bind:title="rights.canSign ? '' : '無簽核權限'" v-on:click="sign(true)">
                    <i class="bi" v-bind:class="rights.canSign ? 'bi-check-lg' : 'bi-lock-fill'"></i> 同意
                </button>
                <button type="button" class="btn btn-sm" v-bind:disabled="busy || !rights.canSign"
                    v-bind:class="rights.canSign ? 'btn-danger' : 'btn-noright'"
                    v-bind:title="rights.canSign ? '' : '無簽核權限'" v-on:click="sign(false)">
                    <i class="bi" v-bind:class="rights.canSign ? 'bi-x-lg' : 'bi-lock-fill'"></i> 不同意
                </button>
            </div>
        </div>
    </div>
    <div v-else-if="currentLevel > 0" class="alert alert-secondary mt-3 py-2 small">
        目前這一關不是由您簽核。
    </div>
</template>
