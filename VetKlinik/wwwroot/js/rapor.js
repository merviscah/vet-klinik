// Rapor tablosu, Admin'e açık /api/raporlar/hizmetler ucundan doldurulur.
$(function () {
  const para = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' });
  const satir = hucreler => $('<tr>').append(hucreler.map((h, i) => $('<td>').toggleClass('text-end', i > 1).text(h)));

  function getir() {
    $('#raporHata').addClass('d-none');
    const veri = {};
    if ($('#ilk').val()) veri.ilk = $('#ilk').val();
    if ($('#son').val()) veri.son = $('#son').val();
    $.getJSON('/api/raporlar/hizmetler', veri)
      .done(r => {
        $('#raporSatirlari').empty().append(r.length
          ? r.map(x => satir([x.hizmet, x.tur, x.randevuSayisi, x.tamamlananSayisi, para.format(x.ciro)]))
          : $('<tr><td colspan="5">Bu aralıkta randevu yok.</td></tr>'));
        const topla = alan => r.reduce((t, x) => t + x[alan], 0);
        $('#raporToplam').empty().append(satir(['Toplam', '', topla('randevuSayisi'), topla('tamamlananSayisi'), para.format(topla('ciro'))]).addClass('fw-semibold'));
      })
      .fail(x => {
        $('#raporSatirlari, #raporToplam').empty();
        $('#raporHata').removeClass('d-none').text(x.responseJSON?.detail ?? 'Rapor alınamadı. Tekrar deneyin.');
      });
  }

  $('#raporFormu').on('submit', e => { e.preventDefault(); getir(); });
  getir();
});
