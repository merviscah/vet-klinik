// Hizmet ve tarih seçilince boş saatleri REST API'den getirir.
$.validator.setDefaults({ ignore: [] }); // gizli "Saat" alanı da doğrulansın

$(function () {
  const form = $('#randevuFormu');
  if (!form.length) return;
  const kutu = $('#saatler');
  let sonIstek = 0;

  function mesaj(metin) { kutu.empty().append($('<p class="bos">').text(metin)); }

  function sec(hekim, saat) {
    $('#VeterinerId').val(hekim.veterinerId);
    $('#Saat').val(saat).valid();
    $('#secim').text(`Seçiminiz: ${hekim.adSoyad}, saat ${saat}`);
    kutu.find('button').attr('aria-pressed', 'false')
      .filter(`[data-hekim="${hekim.veterinerId}"][data-saat="${saat}"]`).attr('aria-pressed', 'true');
  }

  function listele(hekimler) {
    const eskiHekim = Number($('#VeterinerId').val());
    const eskiSaat = $('#Saat').val();
    $('#VeterinerId, #Saat').val('');
    $('#secim').text('');
    if (!hekimler.length) return mesaj('Bu gün için boş saat yok. Başka bir tarih deneyin.');

    kutu.empty();
    hekimler.forEach(h => {
      const saatler = $('<div class="saat-listesi">');
      h.saatler.forEach(s => $('<button type="button" class="btn btn-sm btn-outline-primary" aria-pressed="false">')
        .attr({ 'data-hekim': h.veterinerId, 'data-saat': s, 'aria-label': `${h.adSoyad}, ${s}` })
        .text(s).on('click', () => sec(h, s)).appendTo(saatler));
      $('<div class="hekim">').append(
        $('<strong>').text(h.adSoyad),
        $('<span class="text-secondary ms-2">').text(h.uzmanliklar.join(', ')),
        saatler).appendTo(kutu);
    });
    // Önceki seçim hâlâ boşsa koru (ör. randevu değiştirme sayfası ilk açıldığında).
    const ayni = hekimler.find(h => h.veterinerId === eskiHekim && h.saatler.includes(eskiSaat));
    if (ayni) sec(ayni, eskiSaat);
  }

  function getir() {
    const hizmetId = $('#HizmetId').val(), tarih = $('#Tarih').val();
    if (!hizmetId || !tarih) return;
    const istek = ++sonIstek; // hızlı değişiklikte geç gelen eski cevap yok sayılır
    $.getJSON('/api/veterinerler/uygun', { hizmetId, tarih, haricRandevuId: form.data('haric') || undefined })
      .done(cevap => { if (istek === sonIstek) listele(cevap); })
      .fail(x => {
        if (istek !== sonIstek) return;
        $('#VeterinerId, #Saat').val('');
        $('#secim').text('');
        mesaj(x.responseJSON?.detail ?? 'Saatler alınamadı. Sayfayı yenileyip tekrar deneyin.');
      });
  }

  $('#HizmetId, #Tarih').on('change', getir);
  getir();
});
