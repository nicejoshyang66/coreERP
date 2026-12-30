// 2026-12-04 16:15 added: start of the Vue app (Inertia)
//   Server: return Inertia.Render("ZSYSRole/List", props)
//   Here  : "ZSYSRole/List" -> ClientApp/Pages/ZSYSRole/List.vue
import { createApp, h } from 'vue';
import { createInertiaApp } from '@inertiajs/vue3';

// Bootstrap 5 + Bootstrap Icons (from npm, no CDN)
import 'bootstrap/dist/css/bootstrap.min.css';
import 'bootstrap-icons/font/bootstrap-icons.min.css';
import 'bootstrap'; // dropdown / modal JavaScript
import './css/app.css';

import AppLayout from './Layouts/AppLayout.vue';

// All pages in ClientApp/Pages (Vite finds them when building)

const pages = import.meta.glob('./Pages/**/*.vue');

createInertiaApp({
    title: function (title) {
        if (title) {
            return title + '-coreERP';
        }
        return 'coreERP';
    },
    resolve: function (name) {
        const page = pages['./Pages/' + name + '.vue'];
        if (!page) {
            throw new Error('Page not found:' + name);
        }
        return page();
    },
    // every page uses applayout(top bar + left menu), except the login page
    layout: function (name) {
        if (name == 'Login/Index') {
            return null;
        }
        return AppLayout;
    },

    setup: function ({ el, App, props, plugin }) {
        createApp({ render: () => h(App, props) })
            .use(plugin)
            .mount(el);
    },
    //thin bar on top while loading
    progress: {
        color: '#ffc107'
    }

});