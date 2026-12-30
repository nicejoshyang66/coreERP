// 2026-12-14 14:00 added: yellow confirm box (used instead of the browser confirm())
//   The box itself is Components/ConfirmBox.vue (put once in AppLayout.vue).
//   Use it in a page:
//     import { confirmBox } from '../../confirm.js';
//     async function deleteRow(item) {
//         const ok = await confirmBox('確定要刪除 ' + item.id + ' ？');
//         if (!ok) {
//             return;
//         }
//         ...
//     }
import { reactive } from "vue";

// what the box shows (ConfirmBox.vue reads this)
export const confirmState = reactive({
    show: false,
    title: '',
    message: '',
    resolve: null
});

// Show the box. Returns a Promise: true = 確定, false = 取消
export function confirmBox(message, title) {
    confirmState.title = title || '確認刪除';
    confirmState.message = message || '';   // 2026-12-18 15:00 modified: the message was never shown
    confirmState.show = true;
    return new Promise(function (resolve) {
        confirmState.resolve = resolve;
    });
}
// Close the box and send back the answer (called by ConfirmBox.vue)
export function closeConfirm(answer) {
    confirmState.show = false;
    if (confirmState.resolve) {
        confirmState.resolve(answer);
        confirmState.resolve = null;
    }
}
