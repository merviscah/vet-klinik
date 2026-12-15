// data-onay taşıyan formlar (silme, iptal) gönderilmeden önce onay ister.
$(document).on('submit', 'form[data-onay]', function (e) {
  if (!confirm($(this).data('onay'))) e.preventDefault();
});
