// 2026-12-04 16:15 added: Vite settings for the Vue + Inertia front end
//   npm run dev   : Vite dev server (http://localhost:5173), writes wwwroot/build/hot so ASP.NET loads files from it
//   npm run build : builds into wwwroot/build (+ manifest.json, read by @Vite.Input in Views/App.cshtml)

import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue'
import laravel from 'laravel-vite-plugin';

export default defineConfig({
    plugins: [
        //laravel-vite-plugin only managers wwwroot/hot and the manifest;it works with back end
        laravel({
            input: ['ClientApp/app.js'],
            publicDirectory: 'wwwroot',
            buildDirectory: 'build',
            hotFile: 'wwwroot/build/hot', // inertiacore(@vite.input) looks for the hot file here
            refresh: ['Views/**/*.cshtml'] //reload the browser when app.cshtml changes
        }),
        vue({
            template: {
                transformAssetUrls: {
                    base: null,
                    includeAbsolute: false
                }
            }
        })
    ],
    server: {
        host: 'localhost',
        port: 5173,
        strictPort: true
    }


});

