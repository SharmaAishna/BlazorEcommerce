window.ShowToastr = (type, message) => {
    if (type === "success") {
        toastr.success(message, '', { timeOut: 5000 });
    }
    if (type === "error") {
        toastr.error(message, 'Sorry', { timeOut: 8000 });
    }


}
window.ShowSwal = (type, message) => {
    if (type === "success") {
        Swal.fire('Success Notification!', message, 'success');
    }
    if (type === "error") {
        Swal.fire('Error Notification', message, 'error');
    }


}
function ShowDeleteConfirmationModal() {
    $('#deleteConfirmationModal').modal('show');
}
function HideDeleteConfirmationModal() {
    $('#deleteConfirmationModal').modal('hide');
}
// Preferred languages, such as ["nl-NL", "en"], used to pick the visitor's currency
window.getTimeZone = () => Intl.DateTimeFormat().resolvedOptions().timeZone || "";

window.getBrowserLanguages = () =>
    (navigator.languages && navigator.languages.length) ? navigator.languages : [navigator.language];
