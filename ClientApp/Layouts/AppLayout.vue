<!-- 2026-12-04 16:25 added: top bar + left menu (from jsERP _Layout.cshtml + layout.js) -->
<!-- The layout stays on screen when the page changes (Inertia), so the menu does not load again. -->
<!-- Data comes from the shared props (Filters/InertiaShareFilter.cs): auth, menu, menuError, successMessage -->
<!-- The browser tab title is set by each page with <Head> -->
<script setup>
import { ref, computed, watch } from 'vue';
import { Link, router, usePage } from '@inertiajs/vue3';
import ConfirmBox from '../Components/ConfirmBox.vue';   // 2026-12-14 14:00 added: yellow confirm box

const page = usePage();

const userId = computed(() => page.props.auth ? page.props.auth.userId : '');
const userName = computed(() => page.props.auth ? page.props.auth.userName : '');
const menu = computed(() => page.props.menu || []);
const menuError = computed(() => page.props.menuError);

const opened = ref([]);     // ids of opened top menus
const busy = ref(false);

// Show / hide the left menu.
// Desktop: menu is shown by default, click to hide.
// Phone:   menu is hidden by default, click to show.
function toggleSidebar() {
    document.body.classList.toggle('sidebar-toggled');
}

// Phone: close the menu after a link is clicked (the page does not reload any more)
function closeSidebarOnPhone() {
    if (window.innerWidth < 992) {
        document.body.classList.remove('sidebar-toggled');
    }
}

function isOpen(id) {
    return opened.value.includes(id);
}

function toggleMenu(id) {
    const index = opened.value.indexOf(id);
    if (index === -1) {
        opened.value.push(id);        // open
    } else {
        opened.value.splice(index, 1); // close
    }
}

// Is this link the current page? (page.url = path + query string of the current page)
// 2026-12-04 18:00 modified: same path, and every query item of the menu link is in the current URL
//   menu /BASComPay/List?CLASSID=A  is active for  /BASComPay/List?classId=A&keyword=xx
//   menu /ZSYSRoleGroup/List        is active for  /ZSYSRoleGroup/List?groupId=ACC
function isActive(url) {
    if (!url || url === '#') {
        return false;
    }
    const target = new URL(url, window.location.origin);
    const current = new URL(page.url, window.location.origin);

    if (target.pathname.toLowerCase() !== current.pathname.toLowerCase()) {
        return false;
    }

    // query keys of the current page in lower case: { classid: 'a', keyword: 'xx' }
    const currentQuery = {};
    current.searchParams.forEach(function (value, key) {
        currentQuery[key.toLowerCase()] = value.toLowerCase();
    });

    let allFound = true;
    target.searchParams.forEach(function (value, key) {
        if (currentQuery[key.toLowerCase()] !== value.toLowerCase()) {
            allFound = false;
        }
    });
    return allFound;
}

// Open the top menu that contains the current page
function openCurrentMenu() {
    for (const parent of menu.value) {
        for (const child of parent.children) {
            if (isActive(child.url) && !isOpen(parent.id)) {
                opened.value.push(parent.id);
            }
        }
    }
}

// First time, and every time the page or the menu changes
watch([() => page.url, menu], openCurrentMenu, { immediate: true });

// 2026-12-15 16:00 added: icon + color of each top menu (key = SYS_PROGRAM.FORM_ID of the module)
// Icons: https://icons.getbootstrap.com/   Add a new line here when a new module is added.
const moduleIcons = {
    BAS: { icon: 'bi-box-seam', color: '#60a5fa' },         // 基本資料
    MAS: { icon: 'bi-clipboard-check', color: '#fbbf24' },  // 日常作業
    STK: { icon: 'bi-boxes', color: '#f87171' },            // 庫存查詢統計
    STA: { icon: 'bi-bar-chart-line', color: '#2dd4bf' },   // 統計報表
    BSS: { icon: 'bi-sliders', color: '#fb923c' },          // 基礎設定
    MIS: { icon: 'bi-gear', color: '#34d399' },             // 系統管理
    DEV: { icon: 'bi-code-slash', color: '#c084fc' },        // 系統開發
    AA: { icon: 'bi-code-slash', color: '#c084fc' }        // 系統開發
};

// 2026-12-15 16:00 added: module not in the list above -> gray folder
function moduleIcon(code) {
    if (moduleIcons[code]) {
        return moduleIcons[code];
    }
    return { icon: 'bi-folder', color: '#94a3b8' };
}

// 2026-12-15 16:30 removed: breadcrumb (not needed)

// Reload the menu (when it failed)
function reloadMenu() {
    router.reload();
}

function logout() {
    if (busy.value) {
        return;
    }
    busy.value = true;
    router.post('/Login/Logout', {}, {
        onFinish: function () {
            busy.value = false;
        }
    });
}

// One-time success message after a save (TempData["SuccessMessage"]); click x to close
// (watch page.props: Inertia gives a new props object after every request, so the same message shows again)
const successMessage = ref('');
watch(() => page.props, function (props) {
    successMessage.value = props.successMessage || '';
}, { immediate: true });
</script>

<template>
    <!-- Top bar -->
    <nav class="navbar navbar-dark bg-primary fixed-top app-topbar nav">
        <div class="container-fluid">
            <div class="d-flex align-items-center">
                <button type="button" class="btn btn-link text-white fs-4 p-0 me-3" v-on:click="toggleSidebar">
                    <i class="bi bi-list"></i>
                </button>
                <Link class="navbar-brand" href="/Home/Index">coreERP</Link>
            </div>

            <!-- User dropdown -->
            <div class="dropdown">
                <button type="button" class="btn btn-link text-white text-decoration-none dropdown-toggle"
                    data-bs-toggle="dropdown">
                    <i class="bi bi-person-circle"></i>
                    <span class="d-none d-sm-inline">{{ userId }} {{ userName }}</span>
                </button>
                <ul class="dropdown-menu dropdown-menu-end">
                    <li><span class="dropdown-item-text small text-muted">{{ userId }} - {{ userName }}</span></li>
                    <li>
                        <hr class="dropdown-divider" />
                    </li>
                    <li>
                        <button type="button" class="dropdown-item" v-on:click="logout" v-bind:disabled="busy">
                            <i class="bi bi-box-arrow-right me-2"></i>登出
                        </button>
                    </li>
                </ul>
            </div>
        </div>
    </nav>

    <!-- Left menu -->
    <!-- 2026-12-15 16:00 modified: dark blue-gray style (colors in css/app.css), user row removed (already in the top bar) -->
    <aside class="app-sidebar text-white">
        <div v-if="menuError" class="p-3 small text-warning">
            {{ menuError }}
            <button type="button" class="btn btn-sm btn-light mt-2" v-on:click="reloadMenu">重試</button>
        </div>

        <!-- No menu: user role is not in any role group -->
        <div v-if="!menuError && menu.length === 0" class="p-3 small text-white-50">
            此帳號尚無選單權限，請將角色加入權限群組（SYS_ROLEGROUPS_D）。
        </div>

        <ul class="nav flex-column app-menu">
            <li v-for="parent in menu" v-bind:key="parent.id" class="nav-item">

                <!-- Top menu with children: click to open / close -->
                <!-- 2026-12-15 16:00 modified: each module has its own icon + color (moduleIcon), open = white bold text -->
                <a v-if="parent.children.length > 0" href="#" class="nav-link app-menu-parent"
                    v-bind:class="{ opened: isOpen(parent.id) }" v-on:click.prevent="toggleMenu(parent.id)">
                    <i class="bi me-2" v-bind:class="moduleIcon(parent.code).icon"
                        v-bind:style="{ color: moduleIcon(parent.code).color }"></i>{{ parent.name }}
                    <i class="bi float-end small"
                        v-bind:class="isOpen(parent.id) ? 'bi-chevron-down' : 'bi-chevron-right'"></i>
                </a>

                <!-- Top menu without children: normal link -->
                <Link v-else v-bind:href="parent.url" class="nav-link app-menu-parent"
                    v-bind:class="{ active: isActive(parent.url) }" v-on:click="closeSidebarOnPhone">
                    <i class="bi me-2" v-bind:class="moduleIcon(parent.code).icon"
                        v-bind:style="{ color: moduleIcon(parent.code).color }"></i>{{ parent.name }}
                </Link>

                <!-- Children -->
                <!-- 2026-12-15 16:00 modified: thin guide line on the left (app-submenu), dot icon removed -->
                <ul v-if="isOpen(parent.id)" class="nav flex-column app-submenu">
                    <li v-for="child in parent.children" v-bind:key="child.id" class="nav-item">
                        <Link v-bind:href="child.url" class="nav-link" v-bind:class="{ active: isActive(child.url) }"
                            v-bind:title="child.code" v-on:click="closeSidebarOnPhone">
                            {{ child.name }}
                        </Link>
                    </li>
                </ul>
            </li>
        </ul>
    </aside>

    <!-- Dark background behind the menu (phone only, see app.css) -->
    <div class="sidebar-backdrop" v-on:click="toggleSidebar"></div>

    <!-- Page content -->
    <main class="app-main">
        <div class="container-fluid py-3">
            <!-- 2026-12-15 16:30 removed: breadcrumb (not needed) -->

            <!-- One-time success message (e.g. 密碼已變更。) -->
            <div v-if="successMessage" class="alert alert-success alert-dismissible py-2">
                {{ successMessage }}
                <button type="button" class="btn-close py-2" v-on:click="successMessage = ''"></button>
            </div>

            <!-- The Vue page (ClientApp/Pages/...) is shown here -->
            <slot />
        </div>
    </main>

    <!-- 2026-12-14 14:00 added: yellow confirm box for every page (see confirm.js) -->
    <ConfirmBox />
</template>
