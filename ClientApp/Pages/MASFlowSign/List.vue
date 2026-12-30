<!-- 2026-12-18 16:45 added: 待我簽核 (FLOW001) - style from BASCustomer/List.vue -->
<!-- Data: rows from MASFlowSignController.List (FlowRepository.PendingList) -->
<!--   = documents whose current level is one of the login user's roles -->
<!-- Click 簽核 (pen icon) -> /MASFlowSign/Sign?ident=xx&dno=xx -->
<script setup>
import { computed } from 'vue';
import { Head, router, usePage } from '@inertiajs/vue3';

const props = defineProps({
    rows: Array
});

const page = usePage();
const title = computed(() => page.props.pageTitle || '待我簽核');

function openSign(item) {
    router.get('/MASFlowSign/Sign', { ident: item.ident, dno: item.dno });
}
</script>

<template>

    <Head v-bind:title="title" />

    <div class="card data-panel">
        <div class="card-header data-panel-header">{{ title }}</div>

        <div class="card-body p-2">
            <div class="small mb-2">共 {{ props.rows.length }} 筆待簽核</div>

            <div class="table-responsive">
                <table class="table table-sm table-bordered table-hover table-striped align-middle mb-0 data-table">
                    <thead class="table-light">
                        <tr>
                            <th class="col-actions"></th>
                            <th class="text-nowrap">類別</th>
                            <th class="text-nowrap">單號</th>
                            <th class="text-nowrap d-none d-md-table-cell">日期</th>
                            <th class="text-nowrap">往來對象</th> <!-- 2026-12-22 17:00 modified: 供應商 / 客戶 -->

                            <th class="text-nowrap d-none d-md-table-cell">申請人</th>
                            <th class="text-nowrap text-end">總計</th>
                            <th class="text-nowrap">目前關卡</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-if="props.rows.length === 0">
                            <td colspan="8" class="text-muted">目前沒有待簽核的單據。</td>
                        </tr>
                        <tr v-for="item in props.rows" v-bind:key="item.ident + item.dno">
                            <td class="col-actions">
                                <button type="button" class="btn-icon text-primary" title="簽核"
                                    v-on:click="openSign(item)">
                                    <i class="bi bi-pen-fill"></i>
                                </button>
                            </td>
                            <!-- 2026-12-22 17:00 modified: + 出貨 / 退貨 badge (only programs with a class) -->
                            <td class="text-nowrap">
                                {{ item.formCaption || item.ident }}
                                <span v-if="item.className" class="badge ms-1"
                                    v-bind:class="item.className === '退貨' ? 'text-bg-danger' : 'text-bg-info'">{{ item.className }}</span>
                            </td>
                            <td>{{ item.dno }}</td>
                            <td class="text-nowrap d-none d-md-table-cell">{{ item.dnoDate }}</td>
                            <!-- 2026-12-22 17:00 modified: + 供應商 / 客戶 label -->
                            <td class="text-nowrap">
                                <span class="text-muted small">{{ item.debitLabel }}</span> {{ item.debitNick }}
                            </td>
                            <td class="text-nowrap d-none d-md-table-cell">{{ item.staffName }}</td>
                            <td class="text-end">{{ (item.amount || 0).toLocaleString() }}</td>
                            <td class="text-nowrap">
                                第 {{ item.level }}/{{ item.numberFlow }} 關
                                <span class="text-muted">({{ item.roleId }} {{ item.roleDesc }})</span>
                            </td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </div>
    </div>
</template>
