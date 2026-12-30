<!-- 2026-12-18 16:30 added: 簽核紀錄 of one document (F_FLOW_OPINION), used by MASPurchase/Edit + MASFlowSign/Sign -->
<!-- opinions = FlowRepository.Opinions(), currentLevel = NUMBER_AGREE + 1 (only while 簽核中, else 0) -->
<script setup>
const props = defineProps({
    opinions: Array,
    currentLevel: Number
});

// text + color of one level
function result(item) {
    if (item.isAgree) {
        return { text: '同意', css: 'text-success fw-bold' };
    }
    if (item.noAgree) {
        return { text: '不同意', css: 'text-danger fw-bold' };
    }
    if (item.item === props.currentLevel) {
        return { text: '待簽核', css: 'text-warning fw-bold' };
    }
    return { text: '-', css: 'text-muted' };
}
</script>

<template>
    <div class="table-responsive">
        <table class="table table-sm table-bordered align-middle mb-0 data-table">
            <thead class="table-light">
                <tr>
                    <th class="text-nowrap">層級</th>
                    <th class="text-nowrap">簽核角色</th>
                    <th class="text-nowrap">結果</th>
                    <th class="text-nowrap">簽核人</th>
                    <th class="text-nowrap d-none d-md-table-cell">簽核時間</th>
                    <th>意見</th>
                </tr>
            </thead>
            <tbody>
                <tr v-for="item in props.opinions" v-bind:key="item.item">
                    <td>{{ item.item }}</td>
                    <td class="text-nowrap">{{ item.roleId }} {{ item.roleDesc }}</td>
                    <td v-bind:class="result(item).css">{{ result(item).text }}</td>
                    <td class="text-nowrap">{{ item.signUserName || item.signUserId }}</td>
                    <td class="text-nowrap d-none d-md-table-cell">{{ item.signDate }}</td>
                    <td>{{ item.instructions }}</td>
                </tr>
            </tbody>
        </table>
    </div>
</template>
