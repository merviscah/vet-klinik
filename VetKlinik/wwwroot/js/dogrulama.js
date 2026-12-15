// Dogrulama/TarihKurallari.cs içindeki sunucu kurallarının tarayıcı karşılığı.
// Tarihler YYYY-AA-GG biçiminde olduğu için metin olarak karşılaştırılabilir.
function bugun() {
  const t = new Date();
  return `${t.getFullYear()}-${String(t.getMonth() + 1).padStart(2, '0')}-${String(t.getDate()).padStart(2, '0')}`;
}

$.validator.addMethod('gelecekolamaz', function (deger, alan) {
  return this.optional(alan) || deger <= bugun();
});
$.validator.unobtrusive.adapters.addBool('gelecekolamaz');

$.validator.addMethod('sonraolmali', function (deger, alan, digerAlan) {
  const diger = $(alan.form).find(`[name="${digerAlan}"]`).val();
  return this.optional(alan) || !diger || deger > diger;
});
$.validator.unobtrusive.adapters.addSingleVal('sonraolmali', 'diger');
