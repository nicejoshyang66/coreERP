<!-- 2026-12-18 16:30 added: flow status of one document (used by MASPurchase/List, Edit, MASFlowSign/Sign) -->
<!-- row = { isFlow, flowEnd, numberFlow, numberAgree, numberNoAgree } (PurchaseHeadRow) -->
<!--   未送簽 (gray) / 簽核中 1/2 (yellow) / 已核准 (green) / 不同意-作廢 (red) -->
<script setup>
import { computed } from 'vue';

const props = defineProps({
    row: Object
});

const status = computed(() => {
    const row = props.row;
    if (!row.isFlow) {
        return { text: '未送簽', css: 'text-bg-secondary' };
    }
    if (!row.flowEnd) {
        return { text: '簽核中 ' + row.numberAgree + '/' + row.numberFlow, css: 'text-bg-warning' };
    }
    if (row.numberNoAgree > 0) {
        return { text: '不同意-作廢', css: 'text-bg-danger' };
    }
    return { text: '已核准', css: 'text-bg-success' };
});
</script>

<template>
    <span class="badge" v-bind:class="status.css">{{ status.text }}</span>
</template>
