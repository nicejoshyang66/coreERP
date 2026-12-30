<!-- 2026-12-14 14:00 added: yellow confirm box (style from the Infolight sample) -->
<!-- Shown by confirmBox() in confirm.js. Put it once in AppLayout.vue. -->
<script setup>
import { ref, watch, nextTick } from 'vue';
import { confirmState, closeConfirm } from '../confirm.js';

const okButton = ref(null);

// When the box opens, focus 確定, so Enter = 確定
watch(() => confirmState.show, function (show) {
    if (show) {
        nextTick(function () {
            if (okButton.value) {
                okButton.value.focus();
            }
        });
    }
});
</script>

<template>
    <!-- gray background + yellow box near the top -->
    <div v-if="confirmState.show" class="confirm-backdrop" v-on:keydown.esc="closeConfirm(false)">
        <div class="confirm-box">
            <div class="confirm-title">{{ confirmState.title }}</div>
            <!-- pre-line: \n in the message starts a new line -->
            <div v-if="confirmState.message" class="confirm-message">{{ confirmState.message }}</div>
            <div class="text-end">
                <button type="button" ref="okButton" class="btn confirm-ok me-1"
                    v-on:click="closeConfirm(true)">確定</button>
                <button type="button" class="btn btn-light border" v-on:click="closeConfirm(false)">取消</button>
            </div>
        </div>
    </div>
</template>
