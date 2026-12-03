// ===== Hộp thoại xác nhận dùng chung =====
// Form có thuộc tính data-confirm="..." sẽ hiện modal Bootstrap trước khi gửi (không dùng confirm()).
(function () {
    let formChoXacNhan = null;
    const modalEl = document.getElementById('modalXacNhan');
    if (!modalEl) return;
    const modal = new bootstrap.Modal(modalEl);

    document.addEventListener('submit', function (e) {
        const f = e.target;
        if (!(f instanceof HTMLFormElement) || !f.dataset.confirm) return;
        if (f.dataset.daXacNhan === '1') return;
        e.preventDefault();
        formChoXacNhan = f;
        document.getElementById('modalXacNhanTieuDe').textContent = f.dataset.confirmTitle || 'Xác nhận';
        document.getElementById('modalXacNhanNoiDung').textContent = f.dataset.confirm;
        document.getElementById('modalXacNhanDongY').textContent = f.dataset.confirmButton || 'Đồng ý';
        modal.show();
    }, true);

    document.getElementById('modalXacNhanDongY').addEventListener('click', function () {
        if (!formChoXacNhan) return;
        formChoXacNhan.dataset.daXacNhan = '1';
        modal.hide();
        formChoXacNhan.submit();
    });
})();

// ===== Định dạng tiền vi-VN phía client =====
window.dinhDangTien = function (so) {
    return new Intl.NumberFormat('vi-VN').format(Math.round(so || 0)) + ' ₫';
};

// ===== Thông báo jQuery Validation bằng tiếng Việt =====
if (window.jQuery && jQuery.validator) {
    jQuery.extend(jQuery.validator.messages, {
        required: 'Vui lòng nhập thông tin này.',
        email: 'Email không đúng định dạng.',
        number: 'Vui lòng nhập số hợp lệ.',
        digits: 'Chỉ được nhập chữ số.',
        date: 'Ngày không hợp lệ.',
        min: jQuery.validator.format('Giá trị phải lớn hơn hoặc bằng {0}.'),
        max: jQuery.validator.format('Giá trị phải nhỏ hơn hoặc bằng {0}.'),
        range: jQuery.validator.format('Giá trị phải từ {0} đến {1}.'),
        minlength: jQuery.validator.format('Nhập ít nhất {0} ký tự.'),
        maxlength: jQuery.validator.format('Nhập tối đa {0} ký tự.'),
        equalTo: 'Giá trị nhập lại không khớp.'
    });
}

// Tự ẩn thông báo thành công sau 6 giây
setTimeout(function () {
    document.querySelectorAll('.alert-success.alert-dismissible').forEach(function (a) {
        bootstrap.Alert.getOrCreateInstance(a).close();
    });
}, 6000);
