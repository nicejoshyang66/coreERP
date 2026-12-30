<!-- 2026-12-04 16:30 added: login page (from jsERP Views/Login/Index.cshtml + login.js), no layout -->
<script setup>
import { ref } from 'vue';
import { Head, router } from '@inertiajs/vue3';

const userId = ref('');
const password = ref('');
const rememberMe = ref(false);
const busy = ref(false);
const error = ref('');

function submitLogin() {
    // Do not send twice
    if (busy.value) {
        return;
    }
    busy.value = true;
    error.value = '';

    // POST /Login -> OK: server redirects to the home page; error: errors.message
    router.post('/Login', {
        userId: userId.value,
        password: password.value,
        rememberMe: rememberMe.value
    }, {
        onError: function (errors) {
            error.value = errors.message || '登入失敗，請重新整理頁面再試。';
        },
        onFinish: function () {
            busy.value = false;
        }
    });
}
</script>

<template>
    <Head title="登入" />

    <!-- Login card: full width on phone, fixed width on bigger screens -->
    <div class="login-page">
        <div class="container">
            <div class="row justify-content-center align-items-center min-vh-100">
                <div class="col-12 col-sm-8 col-md-6 col-lg-4">

                    <div class="card shadow">
                        <div class="card-header login-header text-white text-center py-3">
                            <i class="bi bi-box-seam fs-2"></i>
                            <h4 class="mb-0">coreERP</h4>
                        </div>

                        <div class="card-body p-4">
                            <form v-on:submit.prevent="submitLogin">

                                <!-- User ID (name="username" so Chrome can save the account) -->
                                <div class="mb-3">
                                    <label for="userId" class="form-label">帳號</label>
                                    <div class="input-group">
                                        <span class="input-group-text"><i class="bi bi-person"></i></span>
                                        <input type="text" id="userId" name="username" class="form-control" v-model="userId"
                                               autocomplete="username" required autofocus />
                                    </div>
                                </div>

                                <!-- Password (name="password" so Chrome can save the password) -->
                                <div class="mb-3">
                                    <label for="password" class="form-label">密碼</label>
                                    <div class="input-group">
                                        <span class="input-group-text"><i class="bi bi-lock"></i></span>
                                        <input type="password" id="password" name="password" class="form-control" v-model="password"
                                               autocomplete="current-password" required />
                                    </div>
                                </div>

                                <!-- Remember me -->
                                <div class="form-check mb-3">
                                    <input type="checkbox" id="rememberMe" class="form-check-input" v-model="rememberMe" />
                                    <label for="rememberMe" class="form-check-label">記住登入</label>
                                </div>

                                <!-- Submit -->
                                <div class="d-grid">
                                    <button type="submit" class="btn btn-primary" v-bind:disabled="busy">
                                        <span v-if="busy" class="spinner-border spinner-border-sm me-1"></span>
                                        登入
                                    </button>
                                </div>

                                <!-- Error message -->
                                <div v-if="error" class="alert alert-danger mt-3 mb-0 py-2">{{ error }}</div>
                            </form>
                        </div>
                    </div>

                </div>
            </div>
        </div>
    </div>
</template>
