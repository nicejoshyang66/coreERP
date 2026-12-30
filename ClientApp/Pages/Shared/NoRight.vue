<!-- 2026-12-04 16:30 added: shown by InertiaShareFilter when the user has no 檢視 right (IS_VIEW = 0) -->
<script setup>
import { Head, Link } from '@inertiajs/vue3';
</script>

<template>
    <Head v-bind:title="$page.props.pageTitle || '沒有權限'" />

    <h1 class="page-title">{{ $page.props.pageTitle }}</h1>

    <div class="alert alert-warning">
        <i class="bi bi-lock-fill"></i> 您沒有使用此程式的權限，請洽系統管理員設定群組權限。
    </div>

    <Link class="btn btn-primary" href="/Home/Index">
        <i class="bi bi-house"></i> 回首頁
    </Link>
</template>
