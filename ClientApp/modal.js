// 2026-12-04 16:20 added: show / hide a Bootstrap modal (used by every page)
//   <div class="modal fade" ref="userModal"> ... </div>
//   showModal(userModal.value)  /  hideModal(userModal.value)
import { Modal } from 'bootstrap';

export function showModal(element) {
    Modal.getOrCreateInstance(element).show();
}

export function hideModal(element) {
    Modal.getOrCreateInstance(element).hide();
}
