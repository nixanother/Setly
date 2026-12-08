// Mesajlar sayfası: sayfa yenilenmeden mesaj gönderme ve 3 saniyede bir yeni mesajları çekme
(function () {
    const akis = document.getElementById("sohbetAkis");
    if (!akis) return;

    const kisiId = akis.dataset.kisi;
    let sonId = parseInt(akis.dataset.son || "0", 10);
    const form = document.getElementById("sohbetForm");
    const kutu = form ? form.querySelector("textarea") : null;

    const asagiKaydir = () => { akis.scrollTop = akis.scrollHeight; };
    asagiKaydir();

    const bugun = () => {
        const t = new Date();
        return String(t.getDate()).padStart(2, "0") + "." + String(t.getMonth() + 1).padStart(2, "0") + "." + t.getFullYear();
    };

    function balonEkle(m) {
        if (akis.querySelector('.balon[data-id="' + m.id + '"]')) return; // zaten var
        document.getElementById("sohbetIlk")?.remove();

        // Gün ayracı
        const gunler = akis.querySelectorAll(".sohbet-gun");
        const sonGun = gunler.length ? gunler[gunler.length - 1].dataset.gun : null;
        if (sonGun !== m.gun) {
            const ayrac = document.createElement("div");
            ayrac.className = "sohbet-gun";
            ayrac.dataset.gun = m.gun;
            ayrac.textContent = m.gun === bugun() ? "Bugün" : m.gun;
            akis.appendChild(ayrac);
        }

        const balon = document.createElement("div");
        balon.className = "balon yeni-balon " + (m.benim ? "benim" : "onun");
        balon.dataset.id = m.id;
        const metin = document.createElement("span");
        metin.className = "balon-metin";
        metin.textContent = m.metin; // textContent: HTML olarak yorumlanmaz, güvenli
        const saat = document.createElement("span");
        saat.className = "balon-saat";
        saat.textContent = m.saat;
        if (m.benim) {
            const tik = document.createElement("i");
            tik.className = "mesaj-tik" + (m.okundu ? " okundu" : "");
            tik.textContent = "✓✓";
            saat.appendChild(tik);
        }
        balon.append(metin, saat);
        akis.appendChild(balon);
        sonId = Math.max(sonId, m.id);
    }

    // Enter: gönder, Shift+Enter: yeni satır; kutu yazdıkça büyür
    if (kutu) {
        kutu.addEventListener("keydown", e => {
            if (e.key === "Enter" && !e.shiftKey) {
                e.preventDefault();
                form.requestSubmit();
            }
        });
        kutu.addEventListener("input", () => {
            kutu.style.height = "auto";
            kutu.style.height = Math.min(kutu.scrollHeight, 140) + "px";
        });
        kutu.focus({ preventScroll: true });
    }

    if (form) {
        form.addEventListener("submit", async e => {
            e.preventDefault();
            const metin = kutu.value.trim();
            if (!metin) return;
            const buton = form.querySelector("button");
            buton.disabled = true;
            try {
                const yanit = await fetch(form.action, {
                    method: "POST",
                    body: new FormData(form),
                    headers: { "X-Requested-With": "fetch" }
                });
                const veri = await yanit.json();
                if (!yanit.ok) { alert(veri.hata || "Mesaj gönderilemedi."); return; }
                balonEkle(veri);
                kutu.value = "";
                kutu.style.height = "auto";
                asagiKaydir();
            } catch {
                form.submit(); // fetch çalışmazsa normal gönderim
            } finally {
                buton.disabled = false;
                kutu.focus({ preventScroll: true });
            }
        });
    }

    // Yeni mesajları ve "okundu" bilgisini çek
    async function yenile() {
        if (document.hidden) return;
        try {
            const yanit = await fetch(`/Mesaj/Yeni/${kisiId}?sonId=${sonId}`, { headers: { "X-Requested-With": "fetch" } });
            if (!yanit.ok) return;
            const veri = await yanit.json();
            const enAltta = akis.scrollHeight - akis.scrollTop - akis.clientHeight < 80;
            veri.mesajlar.forEach(balonEkle);
            akis.querySelectorAll(".balon.benim").forEach(b => {
                if (parseInt(b.dataset.id, 10) <= veri.okunanSon) b.querySelector(".mesaj-tik")?.classList.add("okundu");
            });
            if (veri.mesajlar.length && enAltta) asagiKaydir();
        } catch { /* bağlantı yoksa bir sonraki denemede */ }
    }
    setInterval(yenile, 3000);
})();
