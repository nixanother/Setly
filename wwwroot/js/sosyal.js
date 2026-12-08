// PT-App sosyal kısım: sayfa yenilenmeden beğeni/takip, çift tıkla beğen, fotoğraf önizleme
(function () {
    "use strict";

    function gonder(form) {
        return fetch(form.action, {
            method: "POST",
            body: new FormData(form),
            headers: { "X-Requested-With": "fetch" }
        }).then(function (r) {
            // Oturum düşmüşse giriş sayfasına yönlendirilir; JSON değilse normal gönder
            var tur = r.headers.get("content-type") || "";
            if (!r.ok || tur.indexOf("application/json") === -1) throw new Error("json degil");
            return r.json();
        });
    }

    // ---- Beğeni ----
    function begenFormu(form) {
        var buton = form.querySelector(".begen");
        var sayi = form.querySelector(".sayi");
        // Tepki hemen görünsün, sunucu cevabıyla düzeltilsin
        var aktif = !buton.classList.contains("aktif");
        buton.classList.toggle("aktif", aktif);
        buton.setAttribute("aria-pressed", aktif ? "true" : "false");
        sayi.textContent = Math.max(0, parseInt(sayi.textContent || "0", 10) + (aktif ? 1 : -1));
        if (aktif) { buton.classList.remove("pop"); void buton.offsetWidth; buton.classList.add("pop"); }

        return gonder(form).then(function (d) {
            buton.classList.toggle("aktif", d.begendim);
            buton.setAttribute("aria-pressed", d.begendim ? "true" : "false");
            sayi.textContent = d.sayi;
        }).catch(function () { form.submit(); });
    }

    document.addEventListener("submit", function (e) {
        var form = e.target;
        if (form.classList.contains("begen-form")) {
            e.preventDefault();
            begenFormu(form);
        } else if (form.classList.contains("takip-form")) {
            e.preventDefault();
            var buton = form.querySelector("button");
            buton.disabled = true;
            gonder(form).then(function (d) {
                buton.classList.toggle("takipte", d.takipEdiyorum);
                buton.textContent = d.takipEdiyorum ? "Takip Ediliyor" : "Takip Et";
                var sayac = document.querySelector("[data-takipci]");
                if (sayac) sayac.textContent = d.takipci;
            }).catch(function () { form.submit(); })
              .finally(function () { buton.disabled = false; });
        }
    });

    // "Takip Ediliyor" üstüne gelince "Takipten Çık" yazsın (Twitter gibi)
    document.addEventListener("mouseover", function (e) {
        var b = e.target.closest && e.target.closest(".btn-takip.takipte");
        if (b) b.textContent = "Takipten Çık";
    });
    document.addEventListener("mouseout", function (e) {
        var b = e.target.closest && e.target.closest(".btn-takip.takipte");
        if (b) b.textContent = "Takip Ediliyor";
    });

    // ---- Fotoğrafa çift tıkla beğen (Instagram gibi) ----
    document.addEventListener("dblclick", function (e) {
        var alan = e.target.closest && e.target.closest('.gonderi-gorsel[data-cift-tik="begen"]');
        if (!alan) return;
        var kalp = alan.querySelector(".buyuk-kalp");
        kalp.classList.remove("goster"); void kalp.offsetWidth; kalp.classList.add("goster");
        var form = alan.closest(".gonderi").querySelector(".begen-form");
        if (form && !form.querySelector(".begen").classList.contains("aktif")) begenFormu(form);
    });

    // ---- Yorumları aç / tümünü göster ----
    document.addEventListener("click", function (e) {
        // Gönderiyi düzenle / vazgeç
        var duzenle = e.target.closest && e.target.closest(".btn-duzenle, .duzenle-iptal");
        if (duzenle) {
            var form = document.getElementById(duzenle.dataset.hedef);
            if (!form) return;
            var acilacak = form.classList.contains("d-none");
            form.classList.toggle("d-none", !acilacak);
            var metinP = form.parentElement.querySelector(".gonderi-metin");
            if (metinP) metinP.classList.toggle("d-none", acilacak);
            if (acilacak) {
                var alan = form.querySelector("textarea");
                alan.focus();
                alan.setSelectionRange(alan.value.length, alan.value.length);
            }
            return;
        }

        var ac = e.target.closest && e.target.closest(".yorum-ac");
        if (ac) {
            var kutu = document.getElementById(ac.dataset.hedef);
            var girdi = kutu && kutu.querySelector("input[name=metin]");
            if (girdi) girdi.focus();
            return;
        }
        var tum = e.target.closest && e.target.closest(".tum-yorumlar");
        if (tum) {
            document.querySelectorAll("#" + tum.dataset.hedef + " .yorum-gizli").forEach(function (y) {
                y.classList.remove("yorum-gizli");
            });
            tum.remove();
        }
    });

    // ---- Paylaşım kutusu: karakter sayacı ve fotoğraf önizleme ----
    var metin = document.getElementById("paylasMetin");
    var sayac = document.getElementById("paylasSayac");
    if (metin && sayac) {
        metin.addEventListener("input", function () {
            sayac.textContent = metin.value.length + "/1000";
            metin.style.height = "auto";
            metin.style.height = metin.scrollHeight + "px";
        });
    }

    // Alt menüdeki ➕ butonu: /Sosyal#paylas -> yazma kutusuna odaklan
    if (metin && location.hash === "#paylas") {
        setTimeout(function () { metin.focus(); metin.scrollIntoView({ behavior: "smooth", block: "center" }); }, 150);
    }

    var dosya = document.getElementById("paylasGorsel");
    var onizleme = document.getElementById("paylasOnizleme");
    if (dosya && onizleme) {
        var img = onizleme.querySelector("img");
        dosya.addEventListener("change", function () {
            if (dosya.files && dosya.files[0]) {
                img.src = URL.createObjectURL(dosya.files[0]);
                onizleme.classList.remove("d-none");
            }
        });
        onizleme.querySelector(".onizleme-kaldir").addEventListener("click", function () {
            dosya.value = "";
            img.removeAttribute("src");
            onizleme.classList.add("d-none");
        });
    }
})();
