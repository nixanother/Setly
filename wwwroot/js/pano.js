// Kişisel pano: bugünün antrenmanını işaretle, ilerleme halkası güncellensin
(function () {
    "use strict";
    var liste = document.querySelector(".antrenman-liste");
    if (!liste) return;

    var anahtar = liste.getAttribute("data-anahtar");
    var satirlar = Array.prototype.slice.call(liste.querySelectorAll(".antrenman-satir"));
    var halka = document.getElementById("antrenmanHalka");
    var yuzdeYazi = document.getElementById("antrenmanYuzde");
    var tebrik = document.getElementById("antrenmanTebrik");

    // İşaretlenenler sadece bu tarayıcıda, bugün için hatırlanır
    var yapilanlar = [];
    try { yapilanlar = JSON.parse(localStorage.getItem(anahtar) || "[]"); } catch (e) { yapilanlar = []; }

    function kaydet() {
        try { localStorage.setItem(anahtar, JSON.stringify(yapilanlar)); } catch (e) { }
    }

    function guncelle(animasyonlu) {
        var bitti = 0;
        satirlar.forEach(function (s) {
            var tamam = yapilanlar.indexOf(s.dataset.id) !== -1;
            s.classList.toggle("bitti", tamam);
            s.setAttribute("aria-pressed", tamam ? "true" : "false");
            if (tamam) bitti++;
        });
        var yuzde = satirlar.length ? Math.round(bitti * 100 / satirlar.length) : 0;
        if (halka) halka.style.setProperty("--yuzde", yuzde);
        if (yuzdeYazi) yuzdeYazi.textContent = yuzde + "%";
        // "Antrenmanı Bitir" formuna seçilen hareketleri ekle
        var secilenKutu = document.getElementById("bitirSecilenler");
        var bitirButon = document.getElementById("bitirButon");
        if (secilenKutu) {
            secilenKutu.innerHTML = "";
            yapilanlar.forEach(function (id) {
                var girdi = document.createElement("input");
                girdi.type = "hidden"; girdi.name = "yapilanlar"; girdi.value = id;
                secilenKutu.appendChild(girdi);
            });
        }
        if (bitirButon) {
            bitirButon.disabled = bitti === 0;
            bitirButon.textContent = bitti === 0 ? "Antrenmanı Bitir" : "Antrenmanı Bitir (" + bitti + "/" + satirlar.length + ")";
        }
        if (tebrik) {
            var gizliydi = tebrik.classList.contains("d-none");
            tebrik.classList.toggle("d-none", yuzde !== 100);
            if (animasyonlu && gizliydi && yuzde === 100) {
                tebrik.classList.remove("pop-gir"); void tebrik.offsetWidth; tebrik.classList.add("pop-gir");
            }
        }
    }

    satirlar.forEach(function (s) {
        s.addEventListener("click", function () {
            var id = s.dataset.id, i = yapilanlar.indexOf(id);
            if (i === -1) yapilanlar.push(id); else yapilanlar.splice(i, 1);
            kaydet();
            guncelle(true);
        });
    });

    // Kaydedilince bugünkü işaretleri temizle
    var form = document.getElementById("bitirForm");
    if (form) form.addEventListener("submit", function () {
        try { localStorage.removeItem(anahtar); } catch (e) { }
    });

    // Sadece bu programdaki hareketler hatırlansın
    var gecerli = satirlar.map(function (s) { return s.dataset.id; });
    yapilanlar = yapilanlar.filter(function (id) { return gecerli.indexOf(id) !== -1; });

    guncelle(false);
})();
