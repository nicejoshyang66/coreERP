<!-- 2026-12-04 16:30 added: error page (from the template Views/Shared/Error.cshtml) -->
<script setup>
import { Head } from '@inertiajs/vue3';

defineProps({
    requestId: String
});
</script>

<template>
    <Head title="Error" />

    <h1 class="text-danger">Error.</h1>
    <h2 class="text-danger">An error occurred while processing your request.</h2>

    <p v-if="requestId">
        <strong>Request ID:</strong> <code>{{ requestId }}</code>
    </p>
</template>
