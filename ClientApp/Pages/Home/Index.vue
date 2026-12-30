<!-- 2026-12-04 16:30 added: home page after login (from jsERP Views/Home/Index.cshtml) -->
<!-- 2026-12-18 16:45 modified: + 待我簽核 list (pendingRows from HomeController.Index) -->
<script setup>
import { Head, router } from '@inertiajs/vue3';

// 2026-12-18 16:45 added
const props = defineProps({
    pendingRows: Array
});

// 2026-12-18 16:45 added: open the sign page
function openSign(item) {
    router.get('/MASFlowSign/Sign', { ident: item.ident, dno: item.dno });
}
</script>

<template>

    <Head title="首頁" />

    <div class="card shadow-sm">
        <div class="card-body">
            <!-- <h3 style="color:red">hello, updated date is 2026/12/14</h3> -->
            <h4 class="card-title"><i class="bi bi-house"></i>歡迎使用 coreERP</h4>
            <p class="card-text mb-0" style="color: brown;">請從左側選單選擇功能</p>
        </div>
    </div>

    <!-- 2026-12-18 16:45 added: 待我簽核 -->
    <div class="card data-panel mt-3">
        <div class="card-header data-panel-header">
            <i class="bi bi-pen"></i> 待我簽核
            <span class="badge text-bg-light ms-1">{{ props.pendingRows.length }}</span>
        </div>
        <div class="card-body p-2">
            <div v-if="props.pendingRows.length === 0" class="text-muted small">目前沒有待簽核的單據。</div>

            <div v-else class="table-responsive">
                <table class="table table-sm table-bordered table-hover align-middle mb-0 data-table">
                    <thead class="table-light">
                        <tr>
                            <th class="col-actions"></th>
                            <th class="text-nowrap">類別</th>
                            <th class="text-nowrap">單號</th>
                            <th class="text-nowrap">供應商</th>
                            <th class="text-nowrap text-end">總計</th>
                            <th class="text-nowrap d-none d-md-table-cell">目前關卡</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-for="item in props.pendingRows" v-bind:key="item.ident + item.dno">
                            <td class="col-actions">
                                <button type="button" class="btn-icon text-primary" title="簽核"
                                    v-on:click="openSign(item)">
                                    <i class="bi bi-pen-fill"></i>
                                </button>
                            </td>
                            <td class="text-nowrap">{{ item.formCaption || item.ident }}</td>
                            <td>{{ item.dno }}</td>
                            <td class="text-nowrap">{{ item.debitNick }}</td>
                            <td class="text-end">{{ (item.amount || 0).toLocaleString() }}</td>
                            <td class="text-nowrap d-none d-md-table-cell">第 {{ item.level }}/{{ item.numberFlow }} 關
                            </td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </div>
    </div>
</template>
